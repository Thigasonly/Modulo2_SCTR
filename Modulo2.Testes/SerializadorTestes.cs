using System.Text;
using Modulo2.Core.Pacotes;

namespace Modulo2.Testes
{
    // Confere se os pacotes leem e geram exatamente o JSON combinado com M1, M3 e M6.
    public class SerializadorTestes
    {
        // --- MODELO DE LEITURA (pacote que chega) ---
        [Fact]
        public void Le_99_1_do_exemplo_do_M1()
        {
            // Arrange: o JSON exato do exemplo combinado com o M1, como bytes UDP
            byte[] dados = Encoding.UTF8.GetBytes(
                """{"URI":"99/1","idMU":1,"seq":1532,"timestamp":18274635,"rms_fase_a":12.04,"rms_fase_b":12.04,"rms_fase_c":12.04,"pickup_ativo":false}""");

            // Act
            PacoteMedicao? p = Serializador.DeBytes<PacoteMedicao>(dados);

            // Assert: cada campo chegou com o nome certo
            Assert.NotNull(p);
            Assert.Equal("99/1", p.URI);
            Assert.Equal(1, p.IdMU);
            Assert.Equal(1532, p.Seq);
            Assert.Equal(18274635, p.Timestamp);
            Assert.Equal(12.04, p.RmsFaseA);
            Assert.Equal(12.04, p.RmsFaseB);
            Assert.Equal(12.04, p.RmsFaseC);
            Assert.False(p.PickupAtivo);
        }

        // --- MODELO DE ESCRITA (pacote que sai) ---
        [Fact]
        public void Gera_200_1_igual_ao_exemplo()
        {
            // Arrange: URI e comando vêm do construtor; o resto a FSM preencheria
            var trip = new PacoteTrip
            {
                IdMU = 3,
                IdAtivo = Constantes.IdAtivo(3),
                TimeStamping = "2026-12-05T14:03:22.123Z", // fixo, para o texto ser previsível
                FuncaoAtuada = Constantes.FuncaoF51,
                CorrenteTrip = 240.50
            };

            // Act: a variável é PacoteBase, como será na thread de envio
            PacoteBase pacote = trip;
            string json = Encoding.UTF8.GetString(Serializador.ParaBytes(pacote));

            // Assert: texto idêntico (240.50 sai como 240.5, mesmo número)
            Assert.Equal(
                """{"URI":"200/1","idMU":3,"idAtivo":"DJ-03","timeStamping":"2026-12-05T14:03:22.123Z","funcaoAtuada":"F51","correnteTrip":240.5,"comando":1}""",
                json);
        }

        // --- Pacote ruim: devolve null em vez de lançar exceção ---
        // [Theory] roda o mesmo teste uma vez para cada [InlineData].
        [Theory]
        [InlineData("""{"URI":"99/1","idMU":1""")]                    // JSON cortado
        [InlineData("""{"URI":"100/11","idMU":3,"valor":"15"}""")]    // texto no lugar de número
        [InlineData("")]                                              // datagrama vazio
        public void Pacote_invalido_devolve_null(string texto)
        {
            byte[] dados = Encoding.UTF8.GetBytes(texto);

            Assert.Null(Serializador.DeBytes<PacoteParametrizacao>(dados));
        }

        [Fact]
        public void Bytes_que_nao_sao_UTF8_devolvem_null()
        {
            // 0xC3 sozinho é um caractere UTF-8 incompleto; não dá para escrever isso numa string
            byte[] dados = { (byte)'{', (byte)'"', (byte)'U', (byte)'R', (byte)'I', (byte)'"', (byte)':', (byte)'"', 0xC3, (byte)'"', (byte)'}' };

            Assert.Null(Serializador.DeBytes<PacoteMedicao>(dados));
        }

        [Fact]
        public void Agora_segue_o_formato_ISO_8601()
        {
            string agora = Serializador.Agora();

            // ParseExact lança exceção se o texto não seguir o formato
            DateTime.ParseExact(agora, Constantes.FormatoData, System.Globalization.CultureInfo.InvariantCulture);
            Assert.EndsWith("Z", agora);
        }

        [Fact]
        public void Le_100_11_do_exemplo_do_M3()
        {
            // Arrange: o JSON exato do exemplo do M3 (15.0 cabe no double Valor)
            byte[] dados = Encoding.UTF8.GetBytes(
                """{"URI":"100/11","idMU":3,"parametro":"pickup_F51","valor":15.0,"reconhecimento":false}""");

            // Act
            PacoteParametrizacao? p = Serializador.DeBytes<PacoteParametrizacao>(dados);

            // Assert: cada campo chegou com o nome certo
            Assert.NotNull(p);
            Assert.Equal("100/11", p.URI);
            Assert.Equal(3, p.IdMU);
            Assert.Equal("pickup_F51", p.Parametro);
            Assert.Equal(15.0, p.Valor);
            Assert.False(p.Reconhecimento);
        }

        [Fact]
        public void Gera_200_4_igual_ao_exemplo()
        {
            // Arrange: a URI vem do construtor; o resto a FSM preencheria no E5
            var alarme = new PacoteAlarme
            {
                IdMU = 3,
                TimeStamping = "2026-12-05T14:03:22.123Z", // fixo, para o texto ser previsível
                CodigoErro = Constantes.ErroTimeoutRede,
                Descricao = "MU 3 sem pacotes há 300 ms",
                EstadoSistema = Constantes.EstadoErroRede
            };

            // Act: a variável é PacoteBase, como será na thread de envio
            PacoteBase pacote = alarme;
            string json = Encoding.UTF8.GetString(Serializador.ParaBytes(pacote));

            // Assert: texto idêntico, sem espaços; o "há" confere que o acento não vira á
            Assert.Equal(
                """{"URI":"200/4","idMU":3,"timeStamping":"2026-12-05T14:03:22.123Z","codigoErro":"TIMEOUT_REDE_WDT","descricao":"MU 3 sem pacotes há 300 ms","estadoSistema":"E5 - Erro de rede"}""",
                json);
        }
    }
}
