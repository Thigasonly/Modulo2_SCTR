using System.Text.Json.Serialization;

namespace Modulo2.Core.Pacotes
{
    // 200/1, M2 → M6 simulado (IP do M3, porta 53006): abre o disjuntor da MU no trip (E3)
    public class PacoteTrip : PacoteBase
    {
        public PacoteTrip()
        {
            URI = Constantes.UriTrip;
            Comando = Constantes.ComandoAbrir; // sempre 1 = abrir
        }

        [JsonPropertyName("idAtivo")]
        public string IdAtivo { get; set; } = ""; // disjuntor da MU: Constantes.IdAtivo(3) → "DJ-03"

        [JsonPropertyName("timeStamping")]
        public string TimeStamping { get; set; } = ""; // data/hora UTC em ISO 8601 (Constantes.FormatoData)

        [JsonPropertyName("funcaoAtuada")]
        public string FuncaoAtuada { get; set; } = ""; // "F50" ou "F51"

        [JsonPropertyName("correnteTrip")]
        public double CorrenteTrip { get; set; } // em A; a maior das 3 fases (D1)

        [JsonPropertyName("comando")]
        public int Comando { get; set; }
    }
}
