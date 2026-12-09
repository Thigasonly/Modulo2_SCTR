using System.Text.Json.Serialization;

namespace Modulo2.Core.Pacotes
{
    // 200/2, M2 → M6 simulado (porta 53006): trip de retaguarda quando o disjuntor não abriu em 100 ms (E6, 50BF)
    public class PacoteTripRetaguarda : PacoteBase
    {
        public PacoteTripRetaguarda()
        {
            URI = Constantes.UriTripRetaguarda;
            Comando = Constantes.ComandoAbrir; // sempre 1 = abrir
        }

        [JsonPropertyName("idAtivo")]
        public string IdAtivo { get; set; } = ""; // sempre "DJ-MONTANTE" (Constantes.IdAtivoRetaguarda)

        [JsonPropertyName("timeStamping")]
        public string TimeStamping { get; set; } = ""; // data/hora UTC em ISO 8601

        [JsonPropertyName("motivoFalha")]
        public string MotivoFalha { get; set; } = ""; // texto livre, ex. "Disjuntor DJ-03 não abriu em 100 ms"

        [JsonPropertyName("comando")]
        public int Comando { get; set; }
    }
}
