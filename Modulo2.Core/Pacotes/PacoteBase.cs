using System.Text.Json.Serialization;

namespace Modulo2.Core.Pacotes
{
    // Campos comuns a todos os pacotes. Os outros pacotes herdam desta classe.
    // Atenção: serializar uma variável do tipo PacoteBase gera só URI e idMU (ver parte 1.6).
    public class PacoteBase
    {
        // JsonPropertyName: nome exato no JSON (diferencia maiúsculas).
        // JsonPropertyOrder: coloca URI e idMU no início do JSON.
        [JsonPropertyName("URI")]
        [JsonPropertyOrder(-2)]
        public string URI { get; set; } = ""; // = "" evita o aviso de null (Nullable)

        [JsonPropertyName("idMU")]
        [JsonPropertyOrder(-1)]
        public int IdMU { get; set; } // 1 a 10
    }
}
