using System.Text.Json.Serialization;

namespace Modulo2.Core.Pacotes
{
    // 100/10, M2 → M1 (porta 5002): confirmação de "curto identificado", enviada no trip (E3). Ajuste A8.
    public class PacoteConfirmacaoCurto : PacoteBase
    {
        // Construtor: roda sozinho no "new" e preenche o que é sempre igual
        public PacoteConfirmacaoCurto()
        {
            URI = Constantes.UriConfirmacaoCurto;
        }

        [JsonPropertyName("comando")]
        public int Comando { get; set; } // fica 0 (padrão do int), como no exemplo do planejamento
    }
}
