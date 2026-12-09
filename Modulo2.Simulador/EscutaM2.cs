using System.Net;
using System.Net.Sockets;
using System.Text;
using Modulo2.Core.Pacotes;

namespace Modulo2.Simulador
{
    // Thread que escuta uma porta de destino do M2 e mostra o que chega, no lugar do M3, do M6 ou do M1.
    // Na porta do M6, o 200/1 abre o disjuntor da MU e o 200/2 o de montante.
    public class EscutaM2
    {
        public UdpClient Socket { get; }
        private readonly string nome;
        private readonly EnviadorMedicoes? disjuntores; // só na escuta do M6
        private volatile bool ativo = true;

        public EscutaM2(string nome, int porta, EnviadorMedicoes? disjuntores)
        {
            this.nome = nome;
            this.disjuntores = disjuntores;
            Socket = new UdpClient();
            // ReuseAddress: o simulador do M6 (Modulo6.Simulador) também escuta a 5002 neste PC; o broadcast do M2 chega aos dois
            Socket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            Socket.Client.Bind(new IPEndPoint(IPAddress.Any, porta)); // SocketException se outro programa prendeu a porta
        }

        public void Escutar()
        {
            IPEndPoint origem = new IPEndPoint(IPAddress.Any, 0);
            while (ativo)
            {
                byte[] dados;
                try
                {
                    dados = Socket.Receive(ref origem);
                }
                catch (SocketException)
                {
                    continue; // aviso do Windows de porta fechada num envio anterior: segue escutando
                }
                catch (ObjectDisposedException)
                {
                    break;
                }

                Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {nome} ← {Encoding.UTF8.GetString(dados)}");

                if (disjuntores == null)
                    continue;
                PacoteBase? p = Serializador.DeBytes<PacoteBase>(dados); // só URI e idMU
                if (p?.URI == Constantes.UriTrip)
                    disjuntores.AbrirDisjuntor(p.IdMU);
                else if (p?.URI == Constantes.UriTripRetaguarda)
                    disjuntores.AbrirMontante();
            }
        }

        public void Fechar()
        {
            ativo = false;
            Socket.Close();
        }
    }
}
