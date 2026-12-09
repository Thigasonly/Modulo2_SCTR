namespace Modulo2.Core.Pacotes
{
    // Textos fixos dos pacotes, combinados com o M1 e o M3 (guia do M3, seção 6). Se algo mudar, muda só a linha.
    public static class Constantes
    {
        // --- URIs (o M2 classifica os pacotes só pela URI, D4) ---
        public const string UriMedicao = "99/1";            // M1 → M2: medição normal
        public const string UriMedicaoCurto = "99/2";       // M1 → M2: provável curto (> 50 A)
        public const string UriParametrizacao = "100/11";   // M3 → M2: parâmetro; M2 → M3: ACK
        public const string UriConfirmacaoCurto = "100/10"; // M2 → M1: curto identificado
        public const string UriTrip = "200/1";              // M2 → M6: trip (E3)
        public const string UriTripRetaguarda = "200/2";    // M2 → M6: trip de retaguarda (E6)
        public const string UriEvento = "200/3";            // M2 → M3: início/fim de evento
        public const string UriAlarme = "200/4";            // M2 → M3: alarme (E5 ou E6)

        // --- Campo "parametro" do 100/11 ---
        public const string ParamPickupF50 = "pickup_F50";
        public const string ParamPickupF51 = "pickup_F51";
        public const string ParamDialF51 = "dial_F51";
        public const string ParamTipoCurva = "tipo_curva";  // 0 a 3 (A11)

        // --- Campo "funcaoAtuada" do 200/1 ---
        public const string FuncaoF50 = "F50";
        public const string FuncaoF51 = "F51";

        // --- Campo "tipoEvento" do 200/3 (combinado com o M3: guia do M3, decisões 1, 2 e 13) ---
        public const string EventoInicioCurto50 = "INICIO_CURTO_50";
        public const string EventoInicioCurto51 = "INICIO_CURTO_51";
        public const string EventoFim = "FIM_EVENTO";
        public const string EventoMuRestabelecida = "MU_RESTABELECIDA"; // E5 → E1: fecha o alarme de rede no M3
        public const string EventoMuRemovida = "MU_REMOVIDA";           // A9: thread removida, fecha o alarme de rede

        // --- Campo "codigoErro" do 200/4 ---
        public const string ErroTimeoutRede = "TIMEOUT_REDE_WDT";       // E5: 300 ms sem pacote
        public const string ErroFalhaDisjuntor = "FALHA_MECANICA_50BF"; // E6: disjuntor não abriu

        // --- Campo "estadoSistema" do 200/4 (o M3 só exibe: decisão do guia do M3, seção 3) ---
        public const string EstadoErroRede = "E5 - Erro de rede";
        public const string EstadoFalhaDisjuntor = "E6 - Falha de disjuntor";

        // --- M6 simulado: 200/1 e 200/2 (combinado: guia do M3, decisão 12) ---
        public const string IdAtivoRetaguarda = "DJ-MONTANTE";
        public const int ComandoAbrir = 1;

        // Disjuntor da MU: IdAtivo(3) → "DJ-03" (D2 = 2 dígitos com zero à esquerda)
        public static string IdAtivo(int idMU) => $"DJ-{idMU:D2}";

        // --- timeStamping: ISO 8601 UTC com ms, ex. 2026-12-05T14:03:22.123Z ---
        // Usar com DateTime.UtcNow ('Z' = UTC). O texto entre apóstrofos sai literal.
        public const string FormatoData = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";
    }
}
