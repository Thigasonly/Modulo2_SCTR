using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace Modulo2.Simulador
{
    // Escuta o EST_CHAVE (103/1) do simulador do M6 (Modulo6.Simulador) e faz o disjuntor de cada MU seguir o relé dele.
    // Fecha o laço no teste local: o M6 abre, a corrente da MU cai, o M2 vê a queda e manda o FIM_EVENTO.
    public class EscutaEstadoM6
    {
        public const string PrefixoIdChave = "CH-"; // igual ao config_m6.json: CH-03 = MU 3

        private readonly UdpClient socket;
        private readonly EnviadorMedicoes disjuntores;

        public EscutaEstadoM6(int porta, EnviadorMedicoes disjuntores)
        {
            this.disjuntores = disjuntores;
            socket = new UdpClient();
            socket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); // o M3 pode escutar junto
            socket.Client.Bind(new IPEndPoint(IPAddress.Any, porta));
        }

        public void Escutar()
        {
            IPEndPoint origem = new IPEndPoint(IPAddress.Any, 0);
            while (true)
            {
                byte[] dados;
                try
                {
                    dados = socket.Receive(ref origem);
                }
                catch (SocketException)
                {
                    continue;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }

                try
                {
                    using JsonDocument doc = JsonDocument.Parse(dados);
                    JsonElement raiz = doc.RootElement;
                    if (raiz.GetProperty("tipo").GetString() != "EST_CHAVE")
                        continue;
                    string idChave = raiz.GetProperty("idChave").GetString() ?? "";
                    if (!idChave.StartsWith(PrefixoIdChave) || !int.TryParse(idChave.AsSpan(PrefixoIdChave.Length), out int idMU))
                        continue;
                    string estado = raiz.GetProperty("estado").GetString() ?? "";
                    bool bloqueada = raiz.TryGetProperty("bloqueadaTrip", out JsonElement b) && b.ValueKind == JsonValueKind.True;

                    // O M6 repete o estado a cada 1 s: só escreve quando o disjuntor muda
                    string? mudanca = disjuntores.AplicarEstadoM6(idMU, estado != "FECHADA");
                    if (mudanca != null)
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] M6: {idChave} {estado}{(bloqueada ? " (bloqueada por trip)" : "")} → {mudanca}");
                }
                catch (Exception ex) when (ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException)
                {
                    // não é um EST_CHAVE válido: ignora
                }
            }
        }
    }
}
