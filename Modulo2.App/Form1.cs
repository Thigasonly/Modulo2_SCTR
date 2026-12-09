using System.Net;
using System.Net.Sockets;
using Modulo2.Core.Protecao;

namespace Modulo2.App
{
    // Tela do M2: configuração (editável antes do Iniciar, travada enquanto roda)
    // e monitoramento (uma linha por MU com a cor do estado, log e contadores).
    public partial class Form1 : Form
    {
        private Gerenciador? gerenciador;
        private const int MaxLinhasLog = 2000; // o log da tela não cresce sem limite
        private double limiarCorrenteNula;     // A14, lido no Iniciar: abaixo dele nas 3 fases = disjuntor aberto

        // Posição = código do tipo_curva (A11)
        private static readonly string[] NomesCurvas = { "Normal Inversa", "Muito Inversa", "Extremamente Inversa", "Inversa Longa" };

        public Form1()
        {
            InitializeComponent();

            for (int i = 0; i < NomesCurvas.Length; i++)
                comboBoxCurva.Items.Add($"{i} - {NomesCurvas[i]}");

            // Os padrões vêm da classe Configuracao: ficam escritos num lugar só
            MostrarConfiguracao(new Configuracao());

            // Valores fixos pelos requisitos: só exibidos, lidos das constantes
            labelFixos.Text =
                $"Fixos pelos requisitos: watchdog {Configuracao.WatchdogMs} ms (E5), 50BF {Configuracao.Tempo50BFMs} ms (E6),\n" +
                $"espera do 100/11 no E0 {Configuracao.EsperaE0Ms / 1000.0:0.#} s (A12), {Configuracao.AmostrasEstaveis} amostras " +
                $"estáveis no E4 (A13),\nmáximo de {Configuracao.MaxMUs} MUs (req. 2.2)";
        }

        // --- Configuração ---

        // Copia uma Configuracao para os campos da tela
        private void MostrarConfiguracao(Configuracao c)
        {
            numericPortaM1.Value = c.PortaEscutaM1;
            numericPortaEscutaM3.Value = c.PortaEscutaM3;
            textBoxIpM3.Text = c.IpM3;
            numericPortaM3.Value = c.PortaM3;
            textBoxIpM6.Text = c.IpM6;
            numericPortaM6.Value = c.PortaM6;
            numericPortaConfirmacaoM1.Value = c.PortaConfirmacaoM1;

            numericPickupF50.Value = (decimal)c.PickupF50;
            numericPickupF51.Value = (decimal)c.PickupF51;
            numericDial.Value = (decimal)c.DialF51;
            comboBoxCurva.SelectedIndex = c.TipoCurva;

            numericRemocao.Value = c.TempoRemocaoMs / 1000m;
            numericLimiar.Value = (decimal)c.LimiarCorrenteNula;
        }

        // Lê os campos da tela. Se algo estiver errado, mostra o motivo e devolve null (não inicia).
        // Faixas (porta 1–65535, valores > 0) já são garantidas pelo Minimum/Maximum de cada campo.
        private Configuracao? LerConfiguracao()
        {
            string? erro = null;
            if (!IpValido(textBoxIpM3.Text))
                erro = "IP do M3 inválido. Use o formato 192.168.1.20 (ou 127.0.0.1 se o M3 roda neste PC).";
            else if (!IpValido(textBoxIpM6.Text))
                erro = "IP do M6 inválido. Use o formato 192.168.1.20 (o M6 é simulado no PC do M3).";
            else if (numericPortaM1.Value == numericPortaEscutaM3.Value)
                erro = "As portas de escuta do M1 e do M3 precisam ser diferentes.";
            else if (numericPickupF50.Value <= numericPickupF51.Value)
                erro = "O pickup F50 precisa ser maior que o pickup F51 (a mesma regra do 100/11, D6).";

            if (erro != null)
            {
                MessageBox.Show(erro, "Configuração", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }

            return new Configuracao
            {
                PortaEscutaM1 = (int)numericPortaM1.Value,
                PortaEscutaM3 = (int)numericPortaEscutaM3.Value,
                IpM3 = textBoxIpM3.Text.Trim(),
                PortaM3 = (int)numericPortaM3.Value,
                IpM6 = textBoxIpM6.Text.Trim(),
                PortaM6 = (int)numericPortaM6.Value,
                PortaConfirmacaoM1 = (int)numericPortaConfirmacaoM1.Value,

                PickupF50 = (double)numericPickupF50.Value,
                PickupF51 = (double)numericPickupF51.Value,
                DialF51 = (double)numericDial.Value,
                TipoCurva = comboBoxCurva.SelectedIndex, // a posição na lista é o código (A11)

                TempoRemocaoMs = (int)(numericRemocao.Value * 1000),
                LimiarCorrenteNula = (double)numericLimiar.Value
            };
        }

        // IPv4 com 4 números (o TryParse sozinho aceitaria "1" como 0.0.0.1)
        private static bool IpValido(string texto)
        {
            texto = texto.Trim();
            return texto.Split('.').Length == 4
                && IPAddress.TryParse(texto, out IPAddress? ip)
                && ip.AddressFamily == AddressFamily.InterNetwork;
        }

        // --- Iniciar e Parar ---

        private void buttonIniciar_Click(object? sender, EventArgs e)
        {
            Configuracao? config = LerConfiguracao();
            if (config == null)
                return; // campo inválido: o motivo já apareceu

            limiarCorrenteNula = config.LimiarCorrenteNula;
            gerenciador = new Gerenciador(config);
            try
            {
                gerenciador.Iniciar();
            }
            catch (SocketException ex)
            {
                MessageBox.Show($"Não foi possível abrir as portas UDP: {ex.Message}", "Módulo 2",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                gerenciador = null;
                return;
            }

            listBoxLog.Items.Clear();
            panelConfiguracao.Enabled = false; // travada enquanto roda: as threads já leram a configuração
            buttonIniciar.Enabled = false;
            buttonParar.Enabled = true;
            timerTela.Start();
        }

        private void buttonParar_Click(object? sender, EventArgs e)
        {
            gerenciador?.Parar();
            gerenciador = null;
            timerTela.Stop();
            timerTela_Tick(this, EventArgs.Empty); // mostra os últimos logs
            panelConfiguracao.Enabled = true;
            buttonIniciar.Enabled = true;
            buttonParar.Enabled = false;
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            gerenciador?.Parar();
        }

        // --- Monitoramento ---

        // Timer de 200 ms: copia a TabelaStatus para a tela, como na Prática 1.
        // Só esta thread (a da tela) mexe nos controles; as outras só escrevem na TabelaStatus.
        private void timerTela_Tick(object? sender, EventArgs e)
        {
            // Log: acrescenta as linhas novas e rola para o fim
            List<string> novos = TabelaStatus.PegarLogs();
            if (novos.Count > 0)
            {
                listBoxLog.BeginUpdate();
                foreach (string linha in novos)
                    listBoxLog.Items.Add(linha);
                while (listBoxLog.Items.Count > MaxLinhasLog)
                    listBoxLog.Items.RemoveAt(0);
                listBoxLog.EndUpdate();
                listBoxLog.TopIndex = listBoxLog.Items.Count - 1;
            }

            // Uma linha por MU (apaga e redesenha, como na Prática 1)
            List<StatusMU> mus = TabelaStatus.CopiarMUs();
            listViewMUs.BeginUpdate(); // evita piscar enquanto redesenha
            listViewMUs.Items.Clear();
            foreach (StatusMU s in mus)
            {
                ListViewItem linha = new ListViewItem(new string[]
                {
                    s.IdMU.ToString(),
                    s.Ip,
                    s.Estado,
                    s.Ia.ToString("F2"),
                    s.Ib.ToString("F2"),
                    s.Ic.ToString("F2"),
                    s.AcumuladorPct.ToString("F0"),
                    s.UltimoTrip,
                    s.Recebidos.ToString(),
                    s.Processados.ToString(),
                    s.CicloMs.ToString("F1"),
                    s.PickupF51.ToString("0.##"),
                    s.PickupF50.ToString("0.##"),
                    s.DialF51.ToString("0.###"),
                    NomeCurva(s.TipoCurva)
                });
                linha.BackColor = CorDaLinha(s); // a linha inteira fica com a cor
                listViewMUs.Items.Add(linha);
            }
            listViewMUs.EndUpdate();

            // Barra de status (req. 1.2 e 2.2)
            var (recebidos, processados, descartados) = TabelaStatus.CopiarContadores();
            toolStripStatusLabelResumo.Text =
                $"Threads ativas: {mus.Count}/{Configuracao.MaxMUs}   |   Recebidos: {recebidos}   |   Processados: {processados}   |   Descartados: {descartados}";
        }

        // Depois do trip a FSM volta ao E1, mas o disjuntor continua aberto até religar. Para não parecer
        // normal (verde), o E1 sem corrente nas 3 fases fica laranja, como o trip. "Sem corrente" usa o limiar
        // de corrente nula (A14) e não 0 exato: no M1 real, o ruído do TC dá alguns centésimos de A.
        private Color CorDaLinha(StatusMU s)
        {
            bool semCorrente = s.Ia < limiarCorrenteNula && s.Ib < limiarCorrenteNula && s.Ic < limiarCorrenteNula;
            if (s.Estado.StartsWith("E1") && semCorrente)
                return Color.Orange; // disjuntor aberto
            return CorDoEstado(s.Estado);
        }

        // Cor da linha pelo estado. O nome do estado sempre começa pelo código ("E1 - Normal").
        private static Color CorDoEstado(string estado)
        {
            string codigo = estado.Length >= 2 ? estado.Substring(0, 2) : "";
            switch (codigo)
            {
                case "E0": return Color.Gainsboro;    // inicialização: esperando o 100/11
                case "E1": return Color.PaleGreen;    // normal
                case "E2": return Color.Khaki;        // pickup da F51: curva contando
                case "E3":
                case "E4": return Color.Orange;       // trip e supervisão do 50BF
                case "E5": return Color.LightSkyBlue; // erro de rede
                case "E6": return Color.Tomato;       // falha de disjuntor: retaguarda acionada
                default: return SystemColors.Window;
            }
        }

        private static string NomeCurva(int tipo)
        {
            return tipo >= 0 && tipo < NomesCurvas.Length ? NomesCurvas[tipo] : $"? ({tipo})";
        }
    }
}
