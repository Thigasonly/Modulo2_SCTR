using Modulo2.Core.Pacotes;

namespace Modulo2.Core.Protecao
{
    // Estados da FSM (E0 a E6), um conjunto por MU.
    public enum EstadoMU { E0, E1, E2, E3, E4, E5, E6 }

    // O que a ProtecaoMU precisa fazer depois de uma chamada da FSM (os envios de cada caso).
    public enum AcaoFSM
    {
        Nenhuma,
        Trip,           // E3: 200/1 ao M6, 100/10 ao M1, 200/3 INICIO_CURTO_5x ao M3
        FimEvento,      // E4 → E1 ou E6 → E1: 200/3 FIM_EVENTO
        ErroRede,       // E5: 200/4 TIMEOUT_REDE_WDT
        FalhaDisjuntor, // E6: 200/2 ao M6 (retaguarda) e 200/4 FALHA_MECANICA_50BF
        Transitorio     // E2 → E1 sem trip (Cenário 2): nenhum envio, só uma linha no log
    }

    // FSM de uma MU, pura: não usa rede, thread nem relógio. O tempo chega como número (segundos),

    public class MaquinaEstados
    {
        public EstadoMU Estado { get; private set; } = EstadoMU.E0;

        // Parâmetros em vigor: começam com os padrões da tela e mudam pelo 100/11 (req. 2.3)
        public double PickupF50 { get; private set; }
        public double PickupF51 { get; private set; }
        public double DialF51 { get; private set; }
        public int TipoCurva { get; private set; }

        public AcumuladorF51 F51 { get; } = new AcumuladorF51();

        // Dados do último trip, para os pacotes e o log
        public string FuncaoTrip { get; private set; } = ""; // "F50" ou "F51"
        public string FaseTrip { get; private set; } = "";   // D1: fase de maior corrente
        public double CorrenteTrip { get; private set; }

        // Dados do último transitório (E2 → E1 sem trip), para o log
        public double DuracaoTransitorioS { get; private set; }    // do pacote que entrou no E2 ao que voltou
        public double PicoTransitorio { get; private set; }        // maior corrente no E2, em A
        public double FracaoCurvaTransitorio { get; private set; } // quanto da curva F51 foi cumprido (0 a 1)

        private readonly double limiarCorrenteNula; // A14
        private double inicioE2S;                   // chegada do pacote que passou do pickup
        private double picoE2;                      // maior corrente desde a entrada no E2
        private readonly double inicioE0S;          // quando a thread nasceu (A12)
        private double ultimaMedicaoS;              // para o Δt da F51 e o watchdog
        private double instanteTripS;               // início do prazo do 50BF
        private int amostrasEstaveis;               // A13: amostras seguidas abaixo do pickup no E4

        // Tempos em segundos, a partir das constantes da Configuracao
        private const double EsperaE0S = Configuracao.EsperaE0Ms / 1000.0;
        private const double WatchdogS = Configuracao.WatchdogMs / 1000.0;
        private const double Tempo50BFS = Configuracao.Tempo50BFMs / 1000.0;

        public MaquinaEstados(Configuracao config, double agoraS)
        {
            PickupF50 = config.PickupF50;
            PickupF51 = config.PickupF51;
            DialF51 = config.DialF51;
            TipoCurva = config.TipoCurva;
            limiarCorrenteNula = config.LimiarCorrenteNula;
            inicioE0S = agoraS;
            ultimaMedicaoS = agoraS;
        }

        // Nome para a tela e o log. E5 e E6 usam o mesmo texto do estadoSistema do 200/4.
        public static string Nome(EstadoMU estado)
        {
            switch (estado)
            {
                case EstadoMU.E0: return "E0 - Inicialização";
                case EstadoMU.E1: return "E1 - Normal";
                case EstadoMU.E2: return "E2 - Pickup F51";
                case EstadoMU.E3: return "E3 - Trip";
                case EstadoMU.E4: return "E4 - Supervisão 50BF";
                case EstadoMU.E5: return Constantes.EstadoErroRede;
                default: return Constantes.EstadoFalhaDisjuntor;
            }
        }

        // Uma medição (99/1 ou 99/2). agoraS = instante de chegada, em segundos.
        // D3: os estados são testados com if em sequência, então E1 → E2 → E3 acontece na mesma amostra.
        public AcaoFSM ProcessarMedicao(double ia, double ib, double ic, double agoraS)
        {
            double dtS = agoraS - ultimaMedicaoS; // Δt real entre chegadas (D2)
            ultimaMedicaoS = agoraS;
            var (corrente, fase) = FuncoesProtecao.MaiorFase(ia, ib, ic); // D1

            if (Estado == EstadoMU.E0)
            {
                if (agoraS - inicioE0S < EsperaE0S)
                    return AcaoFSM.Nenhuma; // ainda esperando o 100/11 (A12)
                Estado = EstadoMU.E1;       // 1 s sem 100/11: fica com os padrões
            }

            if (Estado == EstadoMU.E5)
                Estado = EstadoMU.E1; // qualquer pacote da MU devolve ao E1 (requisitos, E5)

            if (Estado == EstadoMU.E1)
            {
                if (corrente <= PickupF51)
                    return AcaoFSM.Nenhuma;
                Estado = EstadoMU.E2;
                F51.Zerar();
                dtS = 0; // o intervalo até esta amostra foi abaixo do pickup: a curva começa a contar agora
                inicioE2S = agoraS;
                picoE2 = corrente;
            }

            if (Estado == EstadoMU.E2)
            {
                picoE2 = Math.Max(picoE2, corrente);
                if (FuncoesProtecao.AtuaF50(corrente, PickupF50))
                    return Trip(Constantes.FuncaoF50, fase, corrente, agoraS);
                if (corrente < PickupF51)
                {
                    Estado = EstadoMU.E1; // era só um transitório (Cenário 2)
                    DuracaoTransitorioS = agoraS - inicioE2S;
                    PicoTransitorio = picoE2;
                    FracaoCurvaTransitorio = F51.Valor; // lido antes de zerar
                    F51.Zerar();
                    return AcaoFSM.Transitorio;
                }
                double tempoCurva = FuncoesProtecao.TempoCurvaF51(corrente, PickupF51, DialF51, TipoCurva);
                if (F51.Somar(dtS, tempoCurva))
                    return Trip(Constantes.FuncaoF51, fase, corrente, agoraS);
                return AcaoFSM.Nenhuma;
            }

            if (Estado == EstadoMU.E4)
            {
                if (agoraS - instanteTripS > Tempo50BFS)
                    return Falha50BF(); // esta amostra já chegou depois do prazo
                // A13: N amostras seguidas abaixo do pickup; um pico zera a contagem
                amostrasEstaveis = corrente < PickupF51 ? amostrasEstaveis + 1 : 0;
                if (amostrasEstaveis >= Configuracao.AmostrasEstaveis)
                {
                    Estado = EstadoMU.E1; // o disjuntor abriu a tempo
                    F51.Zerar();
                    return AcaoFSM.FimEvento;
                }
                return AcaoFSM.Nenhuma;
            }

            if (Estado == EstadoMU.E6 && corrente < limiarCorrenteNula)
            {
                Estado = EstadoMU.E1; // A14: a retaguarda abriu, corrente nula
                F51.Zerar();
                return AcaoFSM.FimEvento;
            }

            return AcaoFSM.Nenhuma;
        }

        // Chamado quando a fila está vazia (nenhum pacote pendente): confere os prazos sem pacote.
        public AcaoFSM VerificarPrazos(double agoraS)
        {
            if (Estado == EstadoMU.E0 && agoraS - inicioE0S >= EsperaE0S)
            {
                Estado = EstadoMU.E1; // A12: 1 s sem 100/11, usa os padrões
                return AcaoFSM.Nenhuma;
            }

            // Watchdog: só no E1 e no E2. No E4 o prazo do 50BF vence antes; no E6 já houve alarme.
            if ((Estado == EstadoMU.E1 || Estado == EstadoMU.E2) && agoraS - ultimaMedicaoS > WatchdogS)
            {
                Estado = EstadoMU.E5;
                F51.Zerar(); // suspende os cálculos
                return AcaoFSM.ErroRede;
            }

            // 50BF: sem as amostras estáveis em 100 ms, o disjuntor não abriu (ou não há como confirmar)
            if (Estado == EstadoMU.E4 && agoraS - instanteTripS > Tempo50BFS)
                return Falha50BF();

            return AcaoFSM.Nenhuma;
        }

        // E3 → E4: a ProtecaoMU chama logo depois de enviar as 3 mensagens do trip (requisitos, E3).
        public void ConcluirTrip()
        {
            if (Estado == EstadoMU.E3)
                Estado = EstadoMU.E4;
        }

        // 100/11 (D6). Devolve null se aplicou, ou o motivo da recusa (vai para o log, sem ACK).
        public string? AplicarParametro(string parametro, double valor)
        {
            switch (parametro)
            {
                case Constantes.ParamPickupF50:
                    if (valor <= PickupF51)
                        return $"precisa ser maior que o pickup_F51 em vigor ({PickupF51})";
                    PickupF50 = valor;
                    break;
                case Constantes.ParamPickupF51:
                    if (valor <= 0)
                        return "precisa ser maior que 0";
                    if (valor >= PickupF50)
                        return $"precisa ser menor que o pickup_F50 em vigor ({PickupF50})";
                    PickupF51 = valor;
                    break;
                case Constantes.ParamDialF51:
                    if (valor <= 0)
                        return "precisa ser maior que 0";
                    DialF51 = valor;
                    break;
                case Constantes.ParamTipoCurva:
                    int tipo = (int)valor; // A11: chega como número e vira inteiro
                    if (tipo != valor || !FuncoesProtecao.TipoCurvaValido(tipo))
                        return "precisa ser 0, 1, 2 ou 3";
                    TipoCurva = tipo;
                    break;
                default:
                    return "parâmetro desconhecido";
            }

            if (Estado == EstadoMU.E0)
                Estado = EstadoMU.E1; // chegou a parametrização do M3 (requisitos, E0)
            return null;
        }

        private AcaoFSM Trip(string funcao, string fase, double corrente, double agoraS)
        {
            Estado = EstadoMU.E3;
            FuncaoTrip = funcao;
            FaseTrip = fase;
            CorrenteTrip = corrente;
            instanteTripS = agoraS; // o prazo do 50BF conta da chegada do pacote do trip
            amostrasEstaveis = 0;
            return AcaoFSM.Trip;
        }

        private AcaoFSM Falha50BF()
        {
            Estado = EstadoMU.E6;
            return AcaoFSM.FalhaDisjuntor;
        }
    }
}
