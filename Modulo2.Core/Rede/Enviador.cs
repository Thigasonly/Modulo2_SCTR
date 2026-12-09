using System.Net;
using System.Net.Sockets;
using Modulo2.Core.Pacotes;
using Modulo2.Core.Protecao;

namespace Modulo2.Core.Rede
{
    // Envia os pacotes de saída (100/10, 100/11 ACK, 200/1 a 200/4). Cada thread de MU tem o seu Enviador,
    // com socket próprio: nada é compartilhado entre as MUs, então não precisa de mutex.
    public class Enviador
    {
        private readonly UdpClient socket = new UdpClient(); // porta de origem qualquer, escolhida pelo Windows
        private readonly IPEndPoint destinoM3;   // 200/3, 200/4 e ACK do 100/11
        private readonly IPEndPoint destinoM6;   // 200/1, 200/2 (M6 simulado no PC do M3)
        private readonly int portaConfirmacaoM1; // 100/10, no IP de origem da MU

        public Enviador(Configuracao config)
        {
            destinoM3 = new IPEndPoint(IPAddress.Parse(config.IpM3), config.PortaM3);
            destinoM6 = new IPEndPoint(IPAddress.Parse(config.IpM6), config.PortaM6);
            portaConfirmacaoM1 = config.PortaConfirmacaoM1;

            // Permite pôr um IP de broadcast nos destinos da tela (ex. 10.132.160.255, a rede ZeroTier do grupo).
            // A documentação de sockets pede essa opção para broadcast; o Windows deste PC aceitou sem ela,
            // mas assim fica garantido. Não muda nada nos envios para o IP de um PC.
            socket.EnableBroadcast = true;
        }

        // Todos os envios passam aqui. Uma falha de rede vai para o log e não derruba a thread da MU.
        private void Enviar(PacoteBase pacote, IPEndPoint destino)
        {
            try
            {
                byte[] dados = Serializador.ParaBytes(pacote);
                socket.Send(dados, dados.Length, destino);
            }
            catch (SocketException ex)
            {
                TabelaStatus.Log($"MU {pacote.IdMU}: falha ao enviar {pacote.URI} para {destino}: {ex.Message}");
            }
        }

        // --- MODELO: 200/1, trip ao M6 (E3) ---
        public void EnviarTrip(int idMU, string funcao, double corrente)
        {
            PacoteTrip p = new PacoteTrip // URI e comando = 1 vêm do construtor
            {
                IdMU = idMU,
                IdAtivo = Constantes.IdAtivo(idMU),
                TimeStamping = Serializador.Agora(),
                FuncaoAtuada = funcao,
                CorrenteTrip = Math.Round(corrente, 2)
            };
            Enviar(p, destinoM6);
        }

        // Os 4 abaixo seguem o EnviarTrip: a URI (e o comando = 1 do 200/2) vem do construtor de cada pacote.

        // 200/2, trip de retaguarda ao M6 (E6): abre o disjuntor de montante, que corta todas as MUs
        public void EnviarRetaguarda(int idMU, string motivo)
        {
            PacoteTripRetaguarda p = new PacoteTripRetaguarda
            {
                IdMU = idMU,                                // MU cujo disjuntor falhou
                IdAtivo = Constantes.IdAtivoRetaguarda,     // "DJ-MONTANTE": sem ele o M6 não sabe qual abrir
                TimeStamping = Serializador.Agora(),
                MotivoFalha = motivo                        // ex. "Disjuntor DJ-03 não abriu em 100 ms"
            };
            Enviar(p, destinoM6);
        }

        // 200/3, início (E3) ou fim de evento (E4 → E1, E6 → E1) ao M3
        public void EnviarEvento(int idMU, string tipoEvento, string descricao)
        {
            PacoteEvento p = new PacoteEvento // tipoEvento: INICIO_CURTO_50/51 ou FIM_EVENTO
            {
                IdMU = idMU,
                TimeStamping = Serializador.Agora(),
                TipoEvento = tipoEvento,
                Descricao = descricao
            };
            Enviar(p, destinoM3);
        }

        // 200/4, alarme ao M3 (E5 ou E6)
        public void EnviarAlarme(int idMU, string codigoErro, string descricao, string estadoSistema)
        {
            PacoteAlarme p = new PacoteAlarme // codigoErro: TIMEOUT_REDE_WDT (E5) ou FALHA_MECANICA_50BF (E6)
            {
                IdMU = idMU,
                TimeStamping = Serializador.Agora(),
                CodigoErro = codigoErro,
                Descricao = descricao,
                EstadoSistema = estadoSistema
            };
            Enviar(p, destinoM3);
        }

        // 100/10, confirmação de curto ao M1 (E3). Só tem IdMU: o comando fica 0 e não há timeStamping.
        public void EnviarConfirmacaoCurto(int idMU, IPAddress ipMU)
        {
            PacoteConfirmacaoCurto p = new PacoteConfirmacaoCurto
            {
                IdMU = idMU
            };
            Enviar(p, new IPEndPoint(ipMU, portaConfirmacaoM1)); // IP de onde vieram as medições, porta da tela
        }

        // ACK do 100/11: o mesmo pedido com reconhecimento = true, para o Destino M3 da tela (IP do PC do M3
        // ou broadcast). Não volta para a porta de origem do pedido: o M3 pode enviar de uma porta qualquer.
        public void EnviarAck(PacoteParametrizacao pedido)
        {
            PacoteParametrizacao ack = new PacoteParametrizacao
            {
                URI = Constantes.UriParametrizacao,
                IdMU = pedido.IdMU,
                Parametro = pedido.Parametro,
                Valor = pedido.Valor, // o valor aplicado
                Reconhecimento = true
            };
            Enviar(ack, destinoM3);
        }

        public void Fechar()
        {
            socket.Close();
        }
    }
}
