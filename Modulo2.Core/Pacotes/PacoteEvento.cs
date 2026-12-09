using System.Text.Json.Serialization;

namespace Modulo2.Core.Pacotes
{
    // 200/3, M2 → M3 (porta 53003): início do curto (E3) e fim do evento (E4 → E1 ou E6 → E1)
    public class PacoteEvento : PacoteBase
    {
        public PacoteEvento()
        {
            URI = Constantes.UriEvento;
        }

        [JsonPropertyName("timeStamping")]
        public string TimeStamping { get; set; } = ""; // data/hora UTC em ISO 8601

        [JsonPropertyName("tipoEvento")]
        public string TipoEvento { get; set; } = ""; // INICIO_CURTO_50/51, FIM_EVENTO, MU_RESTABELECIDA ou MU_REMOVIDA

        [JsonPropertyName("descricao")]
        public string Descricao { get; set; } = ""; // texto livre; no início do curto, inclui a fase que causou o trip (D1)
    }
}
