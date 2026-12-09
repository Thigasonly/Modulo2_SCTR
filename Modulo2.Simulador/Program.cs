using System.Globalization;
using System.Net.Sockets;
using Modulo2.Core.Pacotes;
using Modulo2.Simulador;

// Simulador do M2: imita as MUs do M1 (99/x), os disjuntores (M6) e o M3 (100/11),
// e mostra tudo o que o M2 envia. Serve para testar sem os outros módulos.
// Com o Modulo6.Simulador aberto, o disjuntor de cada MU segue o EST_CHAVE dele (porta 5003).

const string IpM2 = "127.0.0.1"; // o M2 roda no mesmo PC
const int PortaM1 = 5000;
const int PortaM3 = 53002;
const double CorrenteNormal = 10;
const string IpM6 = "127.0.0.1";  // simulador do M6 no mesmo PC
const int PortaComandoM6 = 5006;  // CMD_CHAVE (103/2), como o M3 manda
const int PortaEstadoM6 = 5003;   // EST_CHAVE (103/1) do simulador do M6
long idRequisicao = 0;            // idRequisicao dos CMD_CHAVE ("c")

Console.OutputEncoding = System.Text.Encoding.UTF8;

EnviadorMedicoes enviador = new EnviadorMedicoes(IpM2, PortaM1, quantidadeMUs: 3, CorrenteNormal);
Thread threadEnvio = new Thread(new ThreadStart(enviador.Enviar));
threadEnvio.Name = "Envio 99/x";
threadEnvio.IsBackground = true;
threadEnvio.Priority = ThreadPriority.AboveNormal; // mantém a cadência de 1 ms
threadEnvio.Start();

// Escutas das portas de destino do M2. Se a porta estiver em uso (M3 real no mesmo PC), segue sem ela.
EscutaM2? escutaM3 = IniciarEscuta("M3", 53003, null);
IniciarEscuta("M6", 53006, enviador);
IniciarEscuta("M1", 5002, null);

// O 100/11 sai da porta 53003, como no M3: assim o ACK do M2 volta para a escuta do M3.
UdpClient socketM3 = escutaM3?.Socket ?? new UdpClient();

// EST_CHAVE do simulador do M6: o disjuntor de cada MU segue o relé dele
try
{
    EscutaEstadoM6 escutaEstado = new EscutaEstadoM6(PortaEstadoM6, enviador);
    Thread t = new Thread(new ThreadStart(escutaEstado.Escutar));
    t.Name = "Escuta EST_CHAVE";
    t.IsBackground = true;
    t.Start();
}
catch (SocketException)
{
    Console.WriteLine($"Porta {PortaEstadoM6} (EST_CHAVE do M6) em uso: os disjuntores não vão seguir o simulador do M6.");
}

Console.WriteLine($"Simulador: 3 MUs a {CorrenteNormal} A, 99/1 a cada {EnviadorMedicoes.PeriodoMs} ms para {IpM2}:{PortaM1}");
MostrarAjuda();

while (true)
{
    string? linha = Console.ReadLine();
    if (linha == null)
        break; // fim da entrada
    string[] p = linha.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (p.Length == 0)
        continue;

    try
    {
        switch (p[0].ToLower())
        {
            case "n": // n 11 → passa a ter 11 MUs (a 11ª testa o limite de 10 threads)
                enviador.DefinirQuantidade(int.Parse(p[1]));
                Console.WriteLine(enviador.Resumo());
                break;
            case "i": // i 3 200 → corrente da MU 3 em 200 A (curto); i * 20 → todas as MUs em 20 A
                if (p[1] == "*")
                {
                    enviador.DefinirCorrenteTodas(Numero(p[2]));
                    Console.WriteLine("ok");
                }
                else
                    Console.WriteLine(enviador.DefinirCorrente(int.Parse(p[1]), Numero(p[2])) ? "ok" : "MU não existe");
                break;
            case "x": // x 2 → desliga (ou religa) a MU 2
                Console.WriteLine(enviador.DesligarLigar(int.Parse(p[1])) ? "ok" : "MU não existe");
                break;
            case "f": // f 3 → disjuntor da MU 3 travado (ou destravado): testa o 50BF
                Console.WriteLine(enviador.TravarDestravar(int.Parse(p[1])) ? "ok" : "MU não existe");
                break;
            case "r": // r → fecha todos os disjuntores
                enviador.Religar();
                Console.WriteLine("ok");
                break;
            case "p": // p 3 pickup_F51 20 → manda um 100/11 como o M3
                PacoteParametrizacao param = new PacoteParametrizacao
                {
                    URI = Constantes.UriParametrizacao,
                    IdMU = int.Parse(p[1]),
                    Parametro = p[2],
                    Valor = Numero(p[3]),
                    Reconhecimento = false
                };
                byte[] dados = Serializador.ParaBytes(param);
                socketM3.Send(dados, dados.Length, IpM2, PortaM3);
                Console.WriteLine($"enviado: {System.Text.Encoding.UTF8.GetString(dados)}");
                break;
            case "c": // c 3 fechar → CMD_CHAVE para CH-03, como o M3; c * fechar → todas as MUs
                string acao = p[2].ToUpper();
                if (acao != "ABRIR" && acao != "FECHAR")
                    throw new FormatException();
                List<int> ids = p[1] == "*" ? enviador.Ids() : new List<int> { int.Parse(p[1]) };
                foreach (int id in ids)
                {
                    string cmd = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        tipo = "CMD_CHAVE",
                        origem = "MODULO3",
                        idChave = $"{EscutaEstadoM6.PrefixoIdChave}{id:D2}",
                        acao,
                        idRequisicao = ++idRequisicao,
                        timestampMs = Environment.TickCount64
                    });
                    byte[] bytesCmd = System.Text.Encoding.UTF8.GetBytes(cmd);
                    socketM3.Send(bytesCmd, bytesCmd.Length, IpM6, PortaComandoM6);
                    Console.WriteLine($"enviado: {cmd}");
                }
                break;
            case "s":
                Console.WriteLine(enviador.Resumo());
                break;
            case "q":
                enviador.Parar();
                threadEnvio.Join(); // espera o último envio para o total ficar exato
                Console.WriteLine(enviador.Resumo());
                return;
            default:
                MostrarAjuda();
                break;
        }
    }
    catch (Exception ex) when (ex is FormatException || ex is IndexOutOfRangeException)
    {
        Console.WriteLine("Comando incompleto ou número inválido.");
        MostrarAjuda();
    }
}

// Cria a thread de escuta de uma porta; devolve null se a porta estiver em uso.
static EscutaM2? IniciarEscuta(string nome, int porta, EnviadorMedicoes? disjuntores)
{
    try
    {
        EscutaM2 escuta = new EscutaM2(nome, porta, disjuntores);
        Thread t = new Thread(new ThreadStart(escuta.Escutar));
        t.Name = $"Escuta {nome}";
        t.IsBackground = true;
        t.Start();
        return escuta;
    }
    catch (SocketException)
    {
        Console.WriteLine($"Porta {porta} ({nome}) em uso: o simulador não vai mostrar o que chega nela.");
        return null;
    }
}

// Aceita "25.5" e "25,5"
static double Numero(string texto) => double.Parse(texto.Replace(',', '.'), CultureInfo.InvariantCulture);

static void MostrarAjuda()
{
    Console.WriteLine("Comandos:");
    Console.WriteLine("  n <qtd>                    quantidade de MUs (ex. n 11)");
    Console.WriteLine("  i <idMU> <A>               corrente da MU (ex. i 3 200 para um curto; i * 20 em todas)");
    Console.WriteLine("  x <idMU>                   desliga/religa a MU (ex. x 2)");
    Console.WriteLine("  f <idMU>                   trava/destrava o disjuntor da MU (ex. f 3, para testar o 50BF)");
    Console.WriteLine("  r                          fecha todos os disjuntores");
    Console.WriteLine("  p <idMU> <parametro> <v>   manda 100/11 (ex. p 3 pickup_F51 20)");
    Console.WriteLine("  c <idMU> abrir|fechar      manda CMD_CHAVE ao simulador do M6, como o M3 (ex. c * fechar)");
    Console.WriteLine("  s                          mostra as MUs");
    Console.WriteLine("  q                          sai (mostra o total enviado)");
}
