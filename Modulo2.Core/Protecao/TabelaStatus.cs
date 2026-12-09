namespace Modulo2.Core.Protecao
{
    // Dados compartilhados entre as threads e a tela (D5). Todo acesso passa pelo mutex, como na Prática 1.
    // As threads só escrevem aqui; o Timer da tela lê cópias. Nenhuma thread mexe nos controles da tela.
    public static class TabelaStatus
    {
        private static Mutex nossoMutex = new Mutex();

        private static readonly Dictionary<int, StatusMU> mus = new Dictionary<int, StatusMU>(); // idMU → linha
        private static readonly List<string> logs = new List<string>(); // linhas ainda não mostradas
        private static long recebidos;    // req. 1.2: datagramas que chegaram nas duas portas
        private static long processados;  // tratados pelas threads das MUs
        private static long descartados;  // inválidos, URI errada, 11ª MU, MU desconhecida...

        private const int MaxLogsPendentes = 5000; // se a tela não ler, não cresce sem limite

        // Zera tudo ao clicar em Iniciar.
        public static void Limpar()
        {
            nossoMutex.WaitOne();
            try
            {
                mus.Clear();
                logs.Clear();
                recebidos = 0;
                processados = 0;
                descartados = 0;
            }
            finally
            {
                nossoMutex.ReleaseMutex(); // finally: libera mesmo se der exceção
            }
        }

        // --- Chamados pelo Gerenciador ---

        public static void AdicionarMU(int idMU, string ip, Configuracao config)
        {
            nossoMutex.WaitOne();
            try
            {
                mus[idMU] = new StatusMU
                {
                    IdMU = idMU,
                    Ip = ip,
                    Estado = MaquinaEstados.Nome(EstadoMU.E0),
                    PickupF50 = config.PickupF50,
                    PickupF51 = config.PickupF51,
                    DialF51 = config.DialF51,
                    TipoCurva = config.TipoCurva
                };
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        public static void RemoverMU(int idMU)
        {
            nossoMutex.WaitOne();
            try
            {
                mus.Remove(idMU);
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        public static void ContarRecebidoMU(int idMU)
        {
            nossoMutex.WaitOne();
            try
            {
                if (mus.TryGetValue(idMU, out StatusMU? s))
                    s.Recebidos++;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // --- Chamados pelas threads receptoras ---

        public static void ContarRecebido()
        {
            nossoMutex.WaitOne();
            try
            {
                recebidos++;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        public static void ContarDescartado()
        {
            nossoMutex.WaitOne();
            try
            {
                descartados++;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // --- Chamados pelas threads das MUs ---

        public static void ContarProcessado(int idMU)
        {
            nossoMutex.WaitOne();
            try
            {
                processados++;
                if (mus.TryGetValue(idMU, out StatusMU? s))
                    s.Processados++;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // Uma chamada (um WaitOne) por medição: correntes, ciclo e acumulador juntos.
        public static void AtualizarMedicao(int idMU, string ip, double ia, double ib, double ic, double cicloMs, double acumuladorPct)
        {
            nossoMutex.WaitOne();
            try
            {
                if (mus.TryGetValue(idMU, out StatusMU? s))
                {
                    s.Ip = ip;
                    s.Ia = ia;
                    s.Ib = ib;
                    s.Ic = ic;
                    s.CicloMs = cicloMs;
                    s.AcumuladorPct = acumuladorPct;
                }
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // Parâmetros em vigor, depois de um 100/11 aplicado (req. 2.3)
        public static void AtualizarParametros(int idMU, double pickupF50, double pickupF51, double dial, int tipoCurva)
        {
            nossoMutex.WaitOne();
            try
            {
                if (mus.TryGetValue(idMU, out StatusMU? s))
                {
                    s.PickupF50 = pickupF50;
                    s.PickupF51 = pickupF51;
                    s.DialF51 = dial;
                    s.TipoCurva = tipoCurva;
                }
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        public static void AtualizarTrip(int idMU, string texto)
        {
            nossoMutex.WaitOne();
            try
            {
                if (mus.TryGetValue(idMU, out StatusMU? s))
                    s.UltimoTrip = texto;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        public static void AtualizarEstado(int idMU, string estado)
        {
            nossoMutex.WaitOne();
            try
            {
                if (mus.TryGetValue(idMU, out StatusMU? s))
                    s.Estado = estado;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // Log com horário (req. 2.2 e 2.3). Qualquer thread pode chamar.
        public static void Log(string texto)
        {
            string linha = $"[{DateTime.Now:HH:mm:ss.fff}] {texto}";
            nossoMutex.WaitOne();
            try
            {
                if (logs.Count < MaxLogsPendentes)
                    logs.Add(linha);
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // --- Lidos pelo Timer da tela ---

        // Cópia das linhas, em ordem de idMU.
        public static List<StatusMU> CopiarMUs()
        {
            nossoMutex.WaitOne();
            try
            {
                return mus.Values.OrderBy(s => s.IdMU).Select(s => s.Copiar()).ToList();
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        // Devolve os logs novos e esvazia a lista.
        public static List<string> PegarLogs()
        {
            nossoMutex.WaitOne();
            try
            {
                List<string> novos = new List<string>(logs);
                logs.Clear();
                return novos;
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }

        public static (long Recebidos, long Processados, long Descartados) CopiarContadores()
        {
            nossoMutex.WaitOne();
            try
            {
                return (recebidos, processados, descartados);
            }
            finally
            {
                nossoMutex.ReleaseMutex();
            }
        }
    }
}
