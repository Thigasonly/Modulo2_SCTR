using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace Modulo2.Core.Pacotes
{
    // Ponte entre os pacotes e a rede: objeto ↔ bytes UTF-8 do datagrama UDP.
    public static class Serializador
    {
        // Criadas uma vez só: recriar a cada pacote é lento (req. 3.1, < 32 ms).
        // UnicodeRanges.All: "não" sai como "não", e não como "não".
        private static readonly JsonSerializerOptions Opcoes = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        // Objeto → bytes, para enviar.
        // GetType() pega a classe real (ex. PacoteTrip); com PacoteBase sairiam só URI e idMU.
        public static byte[] ParaBytes(PacoteBase pacote)
        {
            return JsonSerializer.SerializeToUtf8Bytes(pacote, pacote.GetType(), Opcoes);
        }

        // Bytes recebidos → objeto. Uso: Serializador.DeBytes<PacoteMedicao>(dados).
        // Devolve null se o pacote for inválido: o pacote é descartado e contado,
        // sem derrubar a thread receptora (req. 1.2).
        public static T? DeBytes<T>(byte[] dados) where T : PacoteBase
        {
            try
            {
                return JsonSerializer.Deserialize<T>(dados, Opcoes);
            }
            catch (JsonException)
            {
                return null; // JSON quebrado, vazio ou com tipo errado
            }
            catch (InvalidOperationException)
            {
                return null; // bytes que não são UTF-8 válido
            }
        }

        // Usa cada tipo uma vez ao clicar em Iniciar. A 1ª vez de cada tipo é lenta (70 a 110 ms
        // na 1ª leitura, 8 a 11 ms no 1º 200/1); depois cai para 0,2 ms (req. 3.1).
        public static void Aquecer()
        {
            DeBytes<PacoteMedicao>(ParaBytes(new PacoteMedicao { URI = Constantes.UriMedicao }));
            DeBytes<PacoteParametrizacao>(ParaBytes(new PacoteParametrizacao { URI = Constantes.UriParametrizacao }));
            DeBytes<PacoteMedicao>(new byte[] { 0xC3 }); // caminho do catch
            ParaBytes(new PacoteConfirmacaoCurto());
            ParaBytes(new PacoteTrip());
            ParaBytes(new PacoteTripRetaguarda());
            ParaBytes(new PacoteEvento());
            ParaBytes(new PacoteAlarme());
            Agora();
        }

        // Data/hora atual para o timeStamping: "2026-12-05T14:03:22.123Z".
        // UtcNow por causa do 'Z'; InvariantCulture para não depender do idioma do Windows.
        public static string Agora()
        {
            return DateTime.UtcNow.ToString(Constantes.FormatoData, CultureInfo.InvariantCulture);
        }
    }
}
