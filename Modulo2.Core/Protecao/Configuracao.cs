namespace Modulo2.Core.Protecao
{
    // Valores da tela. Preenchidos antes do Iniciar; depois só lidos.
    public class Configuracao
    {
        // --- Rede ---
        // Padrão: valores do switch do grupo (um módulo por PC, rede 192.168.0.x).
        // Para testar com o Modulo2.Simulador no mesmo PC: comente as 7 linhas do switch e
        // descomente as 7 linhas "simulador" logo abaixo de cada uma; depois recompile.
        public int PortaEscutaM1 { get; set; } = 5001;          // 99/1 e 99/2, broadcast do M1
        //public int PortaEscutaM1 { get; set; } = 5000;        // simulador: 99/x do próprio PC
        public int PortaEscutaM3 { get; set; } = 5002;          // 100/11 do M3
        //public int PortaEscutaM3 { get; set; } = 53002;       // simulador: comando p
        public string IpM3 { get; set; } = "192.168.0.255";     // destino de 200/3, 200/4 e ACK (broadcast do switch)
        //public string IpM3 { get; set; } = "127.0.0.1";       // simulador: destino no próprio PC
        public int PortaM3 { get; set; } = 5002;
        //public int PortaM3 { get; set; } = 53003;             // simulador: escuta "M3"
        public string IpM6 { get; set; } = "192.168.0.255";     // M6 simulado, no PC do M3 (broadcast do switch)
        //public string IpM6 { get; set; } = "127.0.0.1";       // simulador: destino no próprio PC
        public int PortaM6 { get; set; } = 5002;                // 200/1 e 200/2
        //public int PortaM6 { get; set; } = 53006;             // simulador: escuta "M6", que abre o disjuntor
        public int PortaConfirmacaoM1 { get; set; } = 5001;     // 100/10, no IP de origem da MU
        //public int PortaConfirmacaoM1 { get; set; } = 5002;   // simulador: escuta "M1"

        // --- Padrões do E0: valem até chegar um 100/11 (A12) ---
        public double PickupF50 { get; set; } = 50;  // A (proposta ao M1)
        public double PickupF51 { get; set; } = 15;  // A (igual ao pickup do M1)
        public double DialF51 { get; set; } = 0.1;
        public int TipoCurva { get; set; } = 0;      // 0 = Normal Inversa (A11)

        // --- Temporizações editáveis ---
        public int TempoRemocaoMs { get; set; } = 10000;      // A9: thread finalizada após 10 s sem pacotes
        public double LimiarCorrenteNula { get; set; } = 1.0; // A14: em A, fim do evento no E6

        // --- Fixas: só exibidas na tela ---
        public const int MaxMUs = 10;            // req. 2.2
        public const int WatchdogMs = 300;       // E5
        public const int Tempo50BFMs = 100;      // E4 → E6
        public const int EsperaE0Ms = 1000;      // A12
        public const int AmostrasEstaveis = 3;   // A13
    }
}
