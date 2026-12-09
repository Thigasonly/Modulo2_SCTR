using System.Text.Json.Serialization;

namespace Modulo2.Core.Pacotes
{
    // 200/4, M2 → M3 (porta 53003): alarme de timeout de rede (E5) ou de falha de disjuntor (E6)
    public class PacoteAlarme : PacoteBase
    {
        public PacoteAlarme()
        {
            URI = Constantes.UriAlarme;
        }

        [JsonPropertyName("timeStamping")]
        public string TimeStamping { get; set; } = ""; // data/hora UTC em ISO 8601

        [JsonPropertyName("codigoErro")]
        public string CodigoErro { get; set; } = ""; // TIMEOUT_REDE_WDT ou FALHA_MECANICA_50BF

        [JsonPropertyName("descricao")]
        public string Descricao { get; set; } = ""; // texto livre, ex. "MU 3 sem pacotes há 300 ms"

        [JsonPropertyName("estadoSistema")]
        public string EstadoSistema { get; set; } = ""; // ex. "E5 - Erro de rede"
    }
}
