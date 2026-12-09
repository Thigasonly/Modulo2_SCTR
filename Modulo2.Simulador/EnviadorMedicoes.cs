using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Modulo2.Core.Pacotes;

namespace Modulo2.Simulador
{
    // Uma MU imitada, com o disjuntor dela.
    public class MUSimulada
    {
        public int IdMU;
        public double Corrente;          // A na rede, igual nas 3 fases (o M1 real tem 1 TC só)
        public bool Ligada = true;       // desligada = para de mandar (testa o watchdog e a remoção)
        public long Seq;

        public bool DisjuntorAberto;     // aberto = a MU mede 0 A
        public bool Travado;             // falha mecânica: o 200/1 não abre (testa o 50BF)
        public bool AvisouTravado;       // já avisou que o M6 mandou abrir e não abriu (o EST_CHAVE se repete a cada 1 s)
        public long AbrirEm;             // instante (ms) em que o disjuntor termina de abrir; 0 = nada pendente

        public long ProximoEnvio;        // ms
        public bool Rapido;              // cadência de 1 ms (acima do pickup do M1)
        public bool Curto;               // manda 99/2 em vez de 99/1
        public long FimRapido;           // fim dos 500 ms a 1 ms depois que a corrente cai; 0 = não começou

        public MUSimulada(int idMU, double corrente)
        {
            IdMU = idMU;
            Corrente = corrente;
        }
    }

    // Thread que imita o M1 e os disjuntores (o M6). A lista de MUs é compartilhada com a thread
    // dos comandos e com a escuta do M6, então usa mutex.
    public class EnviadorMedicoes
    {
        // Cadência combinada com o M1
        public const int PeriodoMs = 100;          // 99/1 normal
        public const double PickupM1 = 15;         // acima disso: 1 ms e pickup_ativo = true
        public const double LimiteCurtoM1 = 50;    // acima disso: 99/2
        public const int CaudaRapidaMs = 500;      // depois que a corrente cai: mais 500 ms a 1 ms (50BF)
        public const int TempoAberturaMs = 30;     // tempo mecânico do disjuntor simulado (< 100 ms do 50BF)

        private static Mutex nossoMutex = new Mutex();
        private readonly List<MUSimulada> mus = new List<MUSimulada>();
        private readonly UdpClient socket = new UdpClient();
        private readonly string ip;
        private readonly int porta;
        private readonly double correnteNormal;
        private readonly Stopwatch relogio = Stopwatch.StartNew(); // timestamp em µs desde a "MU ligar"
        private volatile bool ativo = true;

        private bool montanteAberto;     // DJ-MONTANTE: aberto = todas as MUs medem 0 A
        private long montanteAbrirEm;

        // Sleep(1) no Windows dorme cerca de 15 ms; timeBeginPeriod(1) leva a cerca de 1 ms (para imitar o M1).
        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint ms);

        public EnviadorMedicoes(string ip, int porta, int quantidadeMUs, double correnteNormal)
        {
            this.ip = ip;
            this.porta = porta;
            this.correnteNormal = correnteNormal;
            for (int id = 1; id <= quantidadeMUs; id++)
                mus.Add(new MUSimulada(id, correnteNormal));
        }

        // Rotina da thread: acorda a cada 1 ms e manda o pacote de cada MU que estiver na hora.
        public void Enviar()
        {
            timeBeginPeriod(1);
            try
            {
                while (ativo)
                {
                    long agora;
                    bool algumaRapida = false;
                    nossoMutex.WaitOne();
                    try
                    {
                        agora = relogio.ElapsedMilliseconds;
                        AtualizarDisjuntores(agora);
                        foreach (MUSimulada mu in mus)
                        {
                            if (!mu.Ligada)
                                continue;
                            double medida = Medida(mu);
                            // Como o M1: passou do pickup com cadência de 100 ms → manda na hora
                            if (agora >= mu.ProximoEnvio || (!mu.Rapido && medida > PickupM1))
                                EnviarMedicao(mu, medida, agora);
                            algumaRapida |= mu.Rapido;
                        }
                    }
                    finally
                    {
                        nossoMutex.ReleaseMutex();
                    }

                    if (algumaRapida)
                    {
                        // Cadência de 1 ms: o Sleep(1) dorme 1 a 2 ms, então espera o próximo milissegundo
                        // com Yield (cede o processador sem dormir). Ocupa um núcleo só enquanto há MU rápida.
                        while (relogio.ElapsedMilliseconds <= agora)
                            Thread.Yield();
                    }
                    else
                        Thread.Sleep(1);
                }
            }
            finally
            {
                timeEndPeriod(1);
            }
        }

        // Chamado com o mutex travado.
        private void EnviarMedicao(MUSimulada mu, double medida, long agora)
        {
            // Cadência do M1: 1 ms acima do pickup; ao cair abaixo de 95 %, mais 500 ms a 1 ms
            bool acima = medida > PickupM1;
            if (acima)
            {
                mu.Rapido = true;
                mu.FimRapido = 0;
                if (medida > LimiteCurtoM1)
                    mu.Curto = true;
            }
            else if (mu.Rapido && medida < 0.95 * PickupM1)
            {
                if (mu.FimRapido == 0)
                    mu.FimRapido = agora + CaudaRapidaMs;
                else if (agora >= mu.FimRapido)
                {
                    mu.Rapido = false;
                    mu.Curto = false;
                    mu.FimRapido = 0;
                }
            }

            PacoteMedicao p = new PacoteMedicao
            {
                URI = mu.Curto ? Constantes.UriMedicaoCurto : Constantes.UriMedicao,
                IdMU = mu.IdMU,
                Seq = mu.Seq++,
                Timestamp = relogio.ElapsedTicks * 1_000_000 / Stopwatch.Frequency,
                RmsFaseA = medida,
                RmsFaseB = medida,
                RmsFaseC = medida,
                PickupAtivo = acima
            };
            byte[] dados = Serializador.ParaBytes(p);
            socket.Send(dados, dados.Length, ip, porta);

            // Próximo envio. Na cadência de 100 ms soma o período (sem atraso acumulado).
            if (mu.Rapido)
                mu.ProximoEnvio = agora + 1;
            else
            {
                mu.ProximoEnvio += PeriodoMs;
                if (mu.ProximoEnvio <= agora)
                    mu.ProximoEnvio = agora + PeriodoMs;
            }
        }

        // O que a MU mede: 0 A com o disjuntor dela ou o de montante aberto (2 casas, como o M1)
        private double Medida(MUSimulada mu)
        {
            return mu.DisjuntorAberto || montanteAberto ? 0 : Math.Round(mu.Corrente, 2);
        }

        // Termina as aberturas pendentes. Ao abrir, o defeito é eliminado: ao religar, volta a corrente normal.
        private void AtualizarDisjuntores(long agora)
        {
            foreach (MUSimulada mu in mus)
            {
                if (mu.AbrirEm != 0 && agora >= mu.AbrirEm)
                {
                    mu.AbrirEm = 0;
                    mu.DisjuntorAberto = true;
                    mu.Corrente = correnteNormal;
                    Console.WriteLine($"[M6] {Constantes.IdAtivo(mu.IdMU)} aberto");
                }
            }
            if (montanteAbrirEm != 0 && agora >= montanteAbrirEm)
            {
                montanteAbrirEm = 0;
                montanteAberto = true;
                foreach (MUSimulada mu in mus)
                    mu.Corrente = correnteNormal;
                Console.WriteLine($"[M6] {Constantes.IdAtivoRetaguarda} aberto: todas as MUs sem corrente");
            }
        }

        public void Parar()
        {
            ativo = false;
        }

        // --- Chamados pela escuta do M6 (200/1 e 200/2) ---

        public void AbrirDisjuntor(int idMU)
        {
            nossoMutex.WaitOne();
            try
            {
                MUSimulada? mu = mus.Find(m => m.IdMU == idMU);
                if (mu == null)
                    return;
                if (mu.Travado)
                    Console.WriteLine($"[M6] {Constantes.IdAtivo(idMU)} TRAVADO: não abriu");
                else
                    mu.AbrirEm = relogio.ElapsedMilliseconds + TempoAberturaMs;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        public void AbrirMontante()
        {
            nossoMutex.WaitOne();
            try
            {
                montanteAbrirEm = relogio.ElapsedMilliseconds + TempoAberturaMs;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // --- Chamado pela escuta do EST_CHAVE (simulador do M6 em outro processo) ---

        // O disjuntor da MU segue o relé do M6. Abrir leva o tempo mecânico (30 ms) e respeita o travado (50BF);
        // fechar é na hora. Devolve o que mudou, ou null se nada mudou.
        public string? AplicarEstadoM6(int idMU, bool aberto)
        {
            nossoMutex.WaitOne();
            try
            {
                MUSimulada? mu = mus.Find(m => m.IdMU == idMU);
                if (mu == null)
                    return null;
                if (aberto)
                {
                    if (mu.DisjuntorAberto || mu.AbrirEm != 0 || mu.AvisouTravado)
                        return null; // já aberto, abrindo, ou travado e já avisado
                    if (mu.Travado)
                    {
                        mu.AvisouTravado = true;
                        return $"{Constantes.IdAtivo(idMU)} TRAVADO: não abriu";
                    }
                    mu.AbrirEm = relogio.ElapsedMilliseconds + TempoAberturaMs;
                    return $"{Constantes.IdAtivo(idMU)} abrindo";
                }
                mu.AvisouTravado = false;
                if (!mu.DisjuntorAberto && mu.AbrirEm == 0)
                    return null; // já fechado
                mu.DisjuntorAberto = false;
                mu.AbrirEm = 0;
                return $"{Constantes.IdAtivo(idMU)} fechado";
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // idMU das MUs simuladas (para o "c *")
        public List<int> Ids()
        {
            nossoMutex.WaitOne();
            try
            {
                return mus.Select(m => m.IdMU).ToList();
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // --- Comandos (chamados pela thread principal) ---

        // Cria MUs até chegar em "quantidade" (não remove: para isso, use DesligarLigar).
        public void DefinirQuantidade(int quantidade)
        {
            nossoMutex.WaitOne();
            try
            {
                for (int id = mus.Count + 1; id <= quantidade; id++)
                    mus.Add(new MUSimulada(id, correnteNormal));
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // Altera uma MU dentro do mutex. Devolve false se a MU não existe.
        private bool AlterarMU(int idMU, Action<MUSimulada> alteracao)
        {
            nossoMutex.WaitOne();
            try
            {
                MUSimulada? mu = mus.Find(m => m.IdMU == idMU);
                if (mu == null)
                    return false;
                alteracao(mu);
                return true;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        public bool DefinirCorrente(int idMU, double corrente) => AlterarMU(idMU, mu => mu.Corrente = corrente);

        // Mesma corrente em todas as MUs (teste de carga: "i * 20" põe as 10 a 1 ms sem chegar ao pickup do M2)
        public void DefinirCorrenteTodas(double corrente)
        {
            nossoMutex.WaitOne();
            try
            {
                foreach (MUSimulada mu in mus)
                    mu.Corrente = corrente;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // Desligada, a MU para de mandar: testa o watchdog (E5) e a remoção da thread no M2 (A9).
        public bool DesligarLigar(int idMU) => AlterarMU(idMU, mu => mu.Ligada = !mu.Ligada);

        // Disjuntor travado: o 200/1 não abre e o M2 deve ir para o E6 (50BF).
        // Ao destravar, o próximo EST_CHAVE ABERTA do M6 (até 1 s) abre o disjuntor.
        public bool TravarDestravar(int idMU) => AlterarMU(idMU, mu =>
        {
            mu.Travado = !mu.Travado;
            mu.AvisouTravado = false;
        });

        // Fecha todos os disjuntores, inclusive o de montante.
        public void Religar()
        {
            nossoMutex.WaitOne();
            try
            {
                foreach (MUSimulada mu in mus)
                {
                    mu.DisjuntorAberto = false;
                    mu.AbrirEm = 0;
                }
                montanteAberto = false;
                montanteAbrirEm = 0;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        public string Resumo()
        {
            nossoMutex.WaitOne();
            try
            {
                string linhas = string.Join("\n", mus.Select(m =>
                    $"  MU {m.IdMU}: {m.Corrente} A, medindo {Medida(m)} A, {(m.Ligada ? "ligada" : "DESLIGADA")}, " +
                    $"disjuntor {(m.DisjuntorAberto ? "ABERTO" : "fechado")}{(m.Travado ? " (TRAVADO)" : "")}, " +
                    $"{(m.Rapido ? "1 ms" : "100 ms")}, seq {m.Seq}"));
                return linhas + $"\n  {Constantes.IdAtivoRetaguarda}: {(montanteAberto ? "ABERTO" : "fechado")}" +
                    $"\n  Total enviado: {mus.Sum(m => m.Seq)} pacotes"; // comparar com os recebidos do M2 (req. 1.2)
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }
    }
}
