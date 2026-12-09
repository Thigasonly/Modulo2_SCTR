using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Modulo2.Core.Pacotes;
using Modulo2.Core.Protecao;

namespace Modulo2.Core.Rede
{
    // Thread receptora do M1 (D5): escuta 99/1 e 99/2 e entrega cada pacote à fila da sua MU.
    public class ReceptorM1
    {
        private readonly UdpClient socket;
        private readonly Gerenciador gerenciador;
        private volatile bool ativo = true; // volatile: o Fechar() roda em outra thread

        public ReceptorM1(int porta, Gerenciador gerenciador)
        {
            this.gerenciador = gerenciador;
            // Escuta em todas as placas de rede e recebe o broadcast do M1. A porta é compartilhável (ReuseAddress)
            // porque o M3 também pode escutar a 5000 no mesmo PC (guia do M3, seção 6); os dois recebem o broadcast.
            socket = new UdpClient();
            socket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            socket.Client.Bind(new IPEndPoint(IPAddress.Any, porta));
        }

        // Rotina da thread: fica parada no Receive até chegar um datagrama.
        public void Escutar()
        {
            IPEndPoint origem = new IPEndPoint(IPAddress.Any, 0);
            while (true)
            {
                byte[] dados;
                try
                {
                    dados = socket.Receive(ref origem); // origem recebe o IP e a porta de quem mandou
                }
                catch (Exception)
                {
                    if (!ativo)
                        break; // Fechar() foi chamado: fim normal da thread
                    continue;  // erro passageiro da rede: segue escutando
                }

                long chegada = Stopwatch.GetTimestamp(); // req. 3.1: marca o instante logo na chegada
                TabelaStatus.ContarRecebido();

                // Descarta JSON inválido, URI que não é medição e idMU inválido (req. 1.2, D4)
                PacoteMedicao? pacote = Serializador.DeBytes<PacoteMedicao>(dados);
                if (pacote == null
                    || (pacote.URI != Constantes.UriMedicao && pacote.URI != Constantes.UriMedicaoCurto)
                    || pacote.IdMU <= 0)
                {
                    TabelaStatus.ContarDescartado();
                    continue;
                }

                gerenciador.EntregarMedicao(new MensagemRecebida(pacote, chegada, origem));
            }
        }

        // Chamado pelo Parar: fechar o socket destrava o Receive com uma exceção.
        public void Fechar()
        {
            ativo = false;
            socket.Close();
        }
    }
}
