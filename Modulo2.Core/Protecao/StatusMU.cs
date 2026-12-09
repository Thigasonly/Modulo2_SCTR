namespace Modulo2.Core.Protecao
{
    // Uma linha da tela: o que se sabe de uma MU. Fica guardada na TabelaStatus.
    public class StatusMU
    {
        public int IdMU { get; set; }
        public string Ip { get; set; } = "";
        public string Estado { get; set; } = "";
        public double Ia { get; set; }          // A
        public double Ib { get; set; }
        public double Ic { get; set; }
        public long Recebidos { get; set; }     // req. 1.2: entraram na fila da MU
        public long Processados { get; set; }   // req. 1.2: a thread da MU já tratou
        public double CicloMs { get; set; }     // req. 1.1: intervalo médio entre medições
        public double PickupF50 { get; set; }   // req. 2.3: parâmetros em vigor
        public double PickupF51 { get; set; }
        public double DialF51 { get; set; }
        public int TipoCurva { get; set; }
        public double AcumuladorPct { get; set; } // req. 2.1: quanto da curva da F51 já foi cumprido
        public string UltimoTrip { get; set; } = ""; // req. 3.1: função e latência do último trip

        // Cópia para a tela: ela lê a cópia sem segurar o mutex.
        public StatusMU Copiar()
        {
            return (StatusMU)MemberwiseClone();
        }
    }
}
