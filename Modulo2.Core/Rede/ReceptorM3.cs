using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Modulo2.Core.Pacotes;
using Modulo2.Core.Protecao;

namespace Modulo2.Core.Rede
{
    // Thread receptora do M3 (D5): escuta o 100/11 e entrega à fila da MU indicada no idMU.
    public class ReceptorM3
    {
        private readonly UdpClient socket;
        private readonly Gerenciador gerenciador;
        private volatile bool ativo = true;

        public ReceptorM3(int porta, Gerenciador gerenciador)
        {
            this.gerenciador = gerenciador;
            socket = new UdpClient(porta);
        }

        // Rotina da thread: mesma estrutura do ReceptorM1, trocando o pacote, o filtro e a entrega.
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

                PacoteParametrizacao? pacote = Serializador.DeBytes<PacoteParametrizacao>(dados);
                // Descarta: JSON inválido, URI errada, idMU inválido ou ACK (reconhecimento = true é resposta, não pedido)
                if (pacote == null || pacote.URI != Constantes.UriParametrizacao || pacote.IdMU <= 0 || pacote.Reconhecimento)
                {
                    TabelaStatus.ContarDescartado();
                    continue;
                }

                gerenciador.EntregarParametrizacao(new MensagemRecebida(pacote, chegada, origem));
            }
        }

        public void Fechar()
        {
            ativo = false;
            socket.Close();
        }
    }
}
