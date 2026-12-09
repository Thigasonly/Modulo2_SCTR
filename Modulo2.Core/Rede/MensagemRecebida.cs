using System.Net;
using Modulo2.Core.Pacotes;

namespace Modulo2.Core.Rede
{
    // O que a thread receptora coloca na fila da MU: o pacote e os dados da chegada.
    public class MensagemRecebida
    {
        public PacoteBase Pacote { get; }      // PacoteMedicao ou PacoteParametrizacao
        public long InstanteChegada { get; }   // Stopwatch.GetTimestamp() logo após o Receive (req. 3.1)
        public IPEndPoint Origem { get; }      // IP e porta de quem mandou (o IP é o destino do 100/10)

        public MensagemRecebida(PacoteBase pacote, long instanteChegada, IPEndPoint origem)
        {
            Pacote = pacote;
            InstanteChegada = instanteChegada;
            Origem = origem;
        }
    }
}
