using System.Text.Json.Serialization;

namespace Modulo2.Core.Pacotes
{
    // 99/1 (normal) e 99/2 (provável curto), M1 → M2. Mesma classe: o tipo vem da URI (D4).
    public class PacoteMedicao : PacoteBase
    {
        [JsonPropertyName("seq")]
        public long Seq { get; set; } // contador do M1, só para o Wireshark

        [JsonPropertyName("timestamp")]
        public long Timestamp { get; set; } // µs desde que a MU ligou; long porque int estoura em ~35 min

        [JsonPropertyName("rms_fase_a")]
        public double RmsFaseA { get; set; } // A, True RMS

        [JsonPropertyName("rms_fase_b")]
        public double RmsFaseB { get; set; } // no M1 real, cópia da A (1 TC só)

        [JsonPropertyName("rms_fase_c")]
        public double RmsFaseC { get; set; } // no M1 real, cópia da A (1 TC só)

        [JsonPropertyName("pickup_ativo")]
        public bool PickupAtivo { get; set; } // M1 enviando a 1 ms; lido, mas fora da lógica
    }
}
