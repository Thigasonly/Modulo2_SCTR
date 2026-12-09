using Modulo2.Core.Pacotes;
using Modulo2.Core.Rede;

namespace Modulo2.Core.Protecao
{
    // Liga e desliga o M2: abre as portas, cria a thread de cada MU nova e remove as paradas.
    public class Gerenciador
    {
        // Protege os dicionários abaixo: receptoras, threads das MUs e o Parar mexem neles.
        // Ordem de travamento: este mutex e depois o da TabelaStatus, nunca o contrário (evita deadlock).
        private static Mutex mutexMUs = new Mutex();

        private readonly Dictionary<int, ProtecaoMU> mus = new Dictionary<int, ProtecaoMU>(); // idMU → objeto
        private readonly Dictionary<int, Thread> listaThreads = new Dictionary<int, Thread>(); // idMU → thread
        private readonly HashSet<int> recusadas = new HashSet<int>(); // MUs além da 10ª, para logar uma vez só

        private ReceptorM1? receptorM1;
        private ReceptorM3? receptorM3;
        private Thread? threadM1;
        private Thread? threadM3;

        public Configuracao Config { get; }

        public Gerenciador(Configuracao config)
        {
            Config = config;
        }

        // Botão Iniciar. Lança SocketException se uma porta já estiver em uso.
        public void Iniciar()
        {
            TabelaStatus.Limpar();
            Serializador.Aquecer(); // o primeiro pacote real não paga o custo da 1ª vez (req. 3.1)

            // Abre as duas portas antes de criar as threads; se a 2ª falhar, fecha a 1ª.
            receptorM1 = new ReceptorM1(Config.PortaEscutaM1, this);
            try
            {
                receptorM3 = new ReceptorM3(Config.PortaEscutaM3, this);
            }
            catch
            {
                receptorM1.Fechar();
                throw;
            }

            threadM1 = new Thread(new ThreadStart(receptorM1.Escutar));
            threadM1.Name = "Receptor M1";
            threadM1.IsBackground = true;                  // não segura o programa aberto
            threadM1.Priority = ThreadPriority.AboveNormal; // acima da tela (req. 3.1)
            threadM1.Start();

            threadM3 = new Thread(new ThreadStart(receptorM3.Escutar));
            threadM3.Name = "Receptor M3";
            threadM3.IsBackground = true;
            threadM3.Priority = ThreadPriority.AboveNormal;
            threadM3.Start();

            TabelaStatus.Log($"Iniciado: M1 na porta {Config.PortaEscutaM1}, M3 na porta {Config.PortaEscutaM3}");
        }

        // Botão Parar (e ao fechar a janela).
        public void Parar()
        {
            // 1) Fecha as portas: o Receive das receptoras lança exceção e elas terminam.
            receptorM1?.Fechar();
            receptorM3?.Fechar();
            threadM1?.Join();
            threadM3?.Join();

            // 2) Encerra as filas: cada thread de MU trata o que sobrou e termina.
            List<Thread> paraEsperar;
            mutexMUs.WaitOne();
            try
            {
                foreach (ProtecaoMU mu in mus.Values)
                    mu.Encerrar();
                paraEsperar = listaThreads.Values.ToList();
                mus.Clear();
                listaThreads.Clear();
                recusadas.Clear();
            }
            finally
            {
                mutexMUs.ReleaseMutex();
            }

            // 3) Espera fora do mutex: a thread da MU pode precisar dele para terminar.
            foreach (Thread t in paraEsperar)
                t.Join(1000);

            TabelaStatus.Log("Parado");
        }

        // Chamado pela receptora do M1. Um idMU novo cria a thread da MU (E0).
        public void EntregarMedicao(MensagemRecebida msg)
        {
            int idMU = msg.Pacote.IdMU;
            mutexMUs.WaitOne();
            try
            {
                if (!mus.TryGetValue(idMU, out ProtecaoMU? mu))
                {
                    if (mus.Count >= Configuracao.MaxMUs)
                    {
                        if (recusadas.Add(idMU)) // Add devolve false se já estava: loga uma vez só
                            TabelaStatus.Log($"MU {idMU} recusada: já há {Configuracao.MaxMUs} threads ativas");
                        TabelaStatus.ContarDescartado();
                        return;
                    }
                    mu = CriarMU(idMU, msg.Origem.Address.ToString());
                }
                mu.Enfileirar(msg);
                TabelaStatus.ContarRecebidoMU(idMU);
            }
            finally
            {
                mutexMUs.ReleaseMutex();
            }
        }

        // Chamado pela receptora do M3. Só entrega a uma MU que já existe.
        public void EntregarParametrizacao(MensagemRecebida msg)
        {
            int idMU = msg.Pacote.IdMU;
            mutexMUs.WaitOne();
            try
            {
                if (mus.TryGetValue(idMU, out ProtecaoMU? mu))
                {
                    mu.Enfileirar(msg);
                    TabelaStatus.ContarRecebidoMU(idMU);
                    return;
                }
            }
            finally
            {
                mutexMUs.ReleaseMutex();
            }

            // MU ainda desconhecida: descarta 
            TabelaStatus.Log($"100/11 para a MU {idMU} descartado: MU ainda não conhecida");
            TabelaStatus.ContarDescartado();
        }

        // Chamado pela própria thread da MU depois de TempoRemocaoMs sem medição (A9).
        // Devolve false se chegou pacote no meio-tempo: aí a thread continua.
        public bool TentarRemover(ProtecaoMU mu)
        {
            mutexMUs.WaitOne();
            try
            {
                if (!mu.FilaVazia)
                    return false;

                mus.Remove(mu.IdMU);
                listaThreads.Remove(mu.IdMU);
                recusadas.Clear(); // abriu vaga: uma MU recusada antes pode entrar
                mu.Encerrar();
                TabelaStatus.RemoverMU(mu.IdMU);
                TabelaStatus.Log($"Thread da MU {mu.IdMU} finalizada: {Config.TempoRemocaoMs / 1000.0} s sem pacotes ({mus.Count}/{Configuracao.MaxMUs} ativas)");
                return true;
            }
            finally
            {
                mutexMUs.ReleaseMutex();
            }
        }

        // Cria a thread da MU dinamicamente, como na Prática 1. Chamado com o mutex travado.
        private ProtecaoMU CriarMU(int idMU, string ip)
        {
            ProtecaoMU mu = new ProtecaoMU(idMU, Config, this);
            Thread t = new Thread(new ThreadStart(mu.Executar));
            t.Name = $"MU {idMU}";
            t.IsBackground = true;
            t.Priority = ThreadPriority.AboveNormal;

            mus.Add(idMU, mu);
            listaThreads.Add(idMU, t);
            TabelaStatus.AdicionarMU(idMU, ip, Config);
            t.Start();

            TabelaStatus.Log($"Thread da MU {idMU} criada (IP {ip}, {mus.Count}/{Configuracao.MaxMUs} ativas)");
            return mu;
        }
    }
}
