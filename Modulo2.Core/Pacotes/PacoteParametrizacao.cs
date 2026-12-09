using System.Text.Json.Serialization;

namespace Modulo2.Core.Pacotes
{
    // 100/11, M3 → M2: um parâmetro por pacote. O ACK do M2 é este mesmo pacote com reconhecimento = true.
    // Sem validação aqui: a regra da D6 fica na lógica (Etapa 5).
    public class PacoteParametrizacao : PacoteBase
    {
        [JsonPropertyName("parametro")]
        public string Parametro { get; set; } = ""; // pickup_F50, pickup_F51, dial_F51 ou tipo_curva (string: nome errado não quebra a leitura)

        [JsonPropertyName("valor")]
        public double Valor { get; set; } // número no JSON; o tipo_curva também chega aqui (0 a 3)

        [JsonPropertyName("reconhecimento")]
        public bool Reconhecimento { get; set; } // false = pedido do M3; true = ACK do M2
    }
}
