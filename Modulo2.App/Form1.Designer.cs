namespace Modulo2.App
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            tableLayoutPanelPrincipal = new TableLayoutPanel();
            panelBotoes = new Panel();
            labelInfo = new Label();
            buttonParar = new Button();
            buttonIniciar = new Button();
            panelConfiguracao = new Panel();
            groupBoxRede = new GroupBox();
            labelPortaM1 = new Label();
            numericPortaM1 = new NumericUpDown();
            labelPortaEscutaM3 = new Label();
            numericPortaEscutaM3 = new NumericUpDown();
            labelDestinoM3 = new Label();
            textBoxIpM3 = new TextBox();
            numericPortaM3 = new NumericUpDown();
            labelDestinoM6 = new Label();
            textBoxIpM6 = new TextBox();
            numericPortaM6 = new NumericUpDown();
            labelPortaConfirmacao = new Label();
            numericPortaConfirmacaoM1 = new NumericUpDown();
            labelPortaConfirmacaoObs = new Label();
            groupBoxPadroes = new GroupBox();
            labelPickupF50 = new Label();
            numericPickupF50 = new NumericUpDown();
            labelPickupF51 = new Label();
            numericPickupF51 = new NumericUpDown();
            labelDial = new Label();
            numericDial = new NumericUpDown();
            labelCurva = new Label();
            comboBoxCurva = new ComboBox();
            groupBoxTempos = new GroupBox();
            labelRemocao = new Label();
            numericRemocao = new NumericUpDown();
            labelLimiar = new Label();
            numericLimiar = new NumericUpDown();
            labelFixos = new Label();
            listViewMUs = new ListView();
            columnHeaderIdMU = new ColumnHeader();
            columnHeaderIp = new ColumnHeader();
            columnHeaderEstado = new ColumnHeader();
            columnHeaderIa = new ColumnHeader();
            columnHeaderIb = new ColumnHeader();
            columnHeaderIc = new ColumnHeader();
            columnHeaderAcumulador = new ColumnHeader();
            columnHeaderUltimoTrip = new ColumnHeader();
            columnHeaderRecebidos = new ColumnHeader();
            columnHeaderProcessados = new ColumnHeader();
            columnHeaderCiclo = new ColumnHeader();
            columnHeaderPickupF51 = new ColumnHeader();
            columnHeaderPickupF50 = new ColumnHeader();
            columnHeaderDial = new ColumnHeader();
            columnHeaderCurva = new ColumnHeader();
            listBoxLog = new ListBox();
            statusStripPrincipal = new StatusStrip();
            toolStripStatusLabelResumo = new ToolStripStatusLabel();
            timerTela = new System.Windows.Forms.Timer(components);
            tableLayoutPanelPrincipal.SuspendLayout();
            panelBotoes.SuspendLayout();
            panelConfiguracao.SuspendLayout();
            groupBoxRede.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numericPortaM1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numericPortaEscutaM3).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numericPortaM3).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numericPortaM6).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numericPortaConfirmacaoM1).BeginInit();
            groupBoxPadroes.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numericPickupF50).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numericPickupF51).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numericDial).BeginInit();
            groupBoxTempos.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numericRemocao).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numericLimiar).BeginInit();
            statusStripPrincipal.SuspendLayout();
            SuspendLayout();
            //
            // tableLayoutPanelPrincipal
            //
            tableLayoutPanelPrincipal.ColumnCount = 1;
            tableLayoutPanelPrincipal.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelPrincipal.Controls.Add(panelBotoes, 0, 0);
            tableLayoutPanelPrincipal.Controls.Add(panelConfiguracao, 0, 1);
            tableLayoutPanelPrincipal.Controls.Add(listViewMUs, 0, 2);
            tableLayoutPanelPrincipal.Controls.Add(listBoxLog, 0, 3);
            tableLayoutPanelPrincipal.Dock = DockStyle.Fill;
            tableLayoutPanelPrincipal.Location = new Point(0, 0);
            tableLayoutPanelPrincipal.Name = "tableLayoutPanelPrincipal";
            tableLayoutPanelPrincipal.RowCount = 4;
            tableLayoutPanelPrincipal.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            tableLayoutPanelPrincipal.RowStyles.Add(new RowStyle(SizeType.Absolute, 172F));
            tableLayoutPanelPrincipal.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanelPrincipal.RowStyles.Add(new RowStyle(SizeType.Absolute, 180F));
            tableLayoutPanelPrincipal.Size = new Size(1384, 798);
            tableLayoutPanelPrincipal.TabIndex = 0;
            //
            // panelBotoes
            //
            panelBotoes.Controls.Add(labelInfo);
            panelBotoes.Controls.Add(buttonParar);
            panelBotoes.Controls.Add(buttonIniciar);
            panelBotoes.Dock = DockStyle.Fill;
            panelBotoes.Location = new Point(3, 3);
            panelBotoes.Name = "panelBotoes";
            panelBotoes.Size = new Size(1378, 42);
            panelBotoes.TabIndex = 0;
            //
            // labelInfo
            //
            labelInfo.AutoSize = true;
            labelInfo.Location = new Point(250, 13);
            labelInfo.Name = "labelInfo";
            labelInfo.Size = new Size(600, 15);
            labelInfo.TabIndex = 2;
            labelInfo.Text = "Cores: cinza E0  ·  verde E1  ·  amarelo E2  ·  laranja E3/E4 (trip) ou disjuntor aberto (E1 sem corrente)  ·  azul E5 (rede)  ·  vermelho E6 (50BF)";
            //
            // buttonParar
            //
            buttonParar.Enabled = false;
            buttonParar.Location = new Point(124, 6);
            buttonParar.Name = "buttonParar";
            buttonParar.Size = new Size(110, 30);
            buttonParar.TabIndex = 1;
            buttonParar.Text = "Parar";
            buttonParar.UseVisualStyleBackColor = true;
            buttonParar.Click += buttonParar_Click;
            //
            // buttonIniciar
            //
            buttonIniciar.Location = new Point(6, 6);
            buttonIniciar.Name = "buttonIniciar";
            buttonIniciar.Size = new Size(110, 30);
            buttonIniciar.TabIndex = 0;
            buttonIniciar.Text = "Iniciar";
            buttonIniciar.UseVisualStyleBackColor = true;
            buttonIniciar.Click += buttonIniciar_Click;
            //
            // panelConfiguracao
            //
            panelConfiguracao.Controls.Add(groupBoxRede);
            panelConfiguracao.Controls.Add(groupBoxPadroes);
            panelConfiguracao.Controls.Add(groupBoxTempos);
            panelConfiguracao.Dock = DockStyle.Fill;
            panelConfiguracao.Location = new Point(3, 51);
            panelConfiguracao.Name = "panelConfiguracao";
            panelConfiguracao.Size = new Size(1378, 166);
            panelConfiguracao.TabIndex = 1;
            //
            // groupBoxRede
            //
            groupBoxRede.Controls.Add(labelPortaM1);
            groupBoxRede.Controls.Add(numericPortaM1);
            groupBoxRede.Controls.Add(labelPortaEscutaM3);
            groupBoxRede.Controls.Add(numericPortaEscutaM3);
            groupBoxRede.Controls.Add(labelDestinoM3);
            groupBoxRede.Controls.Add(textBoxIpM3);
            groupBoxRede.Controls.Add(numericPortaM3);
            groupBoxRede.Controls.Add(labelDestinoM6);
            groupBoxRede.Controls.Add(textBoxIpM6);
            groupBoxRede.Controls.Add(numericPortaM6);
            groupBoxRede.Controls.Add(labelPortaConfirmacao);
            groupBoxRede.Controls.Add(numericPortaConfirmacaoM1);
            groupBoxRede.Controls.Add(labelPortaConfirmacaoObs);
            groupBoxRede.Location = new Point(3, 3);
            groupBoxRede.Name = "groupBoxRede";
            groupBoxRede.Size = new Size(470, 160);
            groupBoxRede.TabIndex = 0;
            groupBoxRede.TabStop = false;
            groupBoxRede.Text = "Rede (UDP)";
            //
            // labelPortaM1
            //
            labelPortaM1.AutoSize = true;
            labelPortaM1.Location = new Point(10, 28);
            labelPortaM1.Name = "labelPortaM1";
            labelPortaM1.Size = new Size(118, 15);
            labelPortaM1.TabIndex = 0;
            labelPortaM1.Text = "Escuta do M1 (porta):";
            //
            // numericPortaM1
            //
            numericPortaM1.Location = new Point(165, 25);
            numericPortaM1.Maximum = new decimal(new int[] { 65535, 0, 0, 0 });
            numericPortaM1.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numericPortaM1.Name = "numericPortaM1";
            numericPortaM1.Size = new Size(75, 23);
            numericPortaM1.TabIndex = 1;
            numericPortaM1.Value = new decimal(new int[] { 1, 0, 0, 0 });
            //
            // labelPortaEscutaM3
            //
            labelPortaEscutaM3.AutoSize = true;
            labelPortaEscutaM3.Location = new Point(255, 28);
            labelPortaEscutaM3.Name = "labelPortaEscutaM3";
            labelPortaEscutaM3.Size = new Size(118, 15);
            labelPortaEscutaM3.TabIndex = 2;
            labelPortaEscutaM3.Text = "Escuta do M3 (porta):";
            //
            // numericPortaEscutaM3
            //
            numericPortaEscutaM3.Location = new Point(385, 25);
            numericPortaEscutaM3.Maximum = new decimal(new int[] { 65535, 0, 0, 0 });
            numericPortaEscutaM3.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numericPortaEscutaM3.Name = "numericPortaEscutaM3";
            numericPortaEscutaM3.Size = new Size(75, 23);
            numericPortaEscutaM3.TabIndex = 3;
            numericPortaEscutaM3.Value = new decimal(new int[] { 1, 0, 0, 0 });
            //
            // labelDestinoM3
            //
            labelDestinoM3.AutoSize = true;
            labelDestinoM3.Location = new Point(10, 61);
            labelDestinoM3.Name = "labelDestinoM3";
            labelDestinoM3.Size = new Size(131, 15);
            labelDestinoM3.TabIndex = 4;
            labelDestinoM3.Text = "Destino M3 (IP, porta):";
            //
            // textBoxIpM3
            //
            textBoxIpM3.Location = new Point(165, 58);
            textBoxIpM3.Name = "textBoxIpM3";
            textBoxIpM3.Size = new Size(120, 23);
            textBoxIpM3.TabIndex = 5;
            //
            // numericPortaM3
            //
            numericPortaM3.Location = new Point(295, 58);
            numericPortaM3.Maximum = new decimal(new int[] { 65535, 0, 0, 0 });
            numericPortaM3.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numericPortaM3.Name = "numericPortaM3";
            numericPortaM3.Size = new Size(75, 23);
            numericPortaM3.TabIndex = 6;
            numericPortaM3.Value = new decimal(new int[] { 1, 0, 0, 0 });
            //
            // labelDestinoM6
            //
            labelDestinoM6.AutoSize = true;
            labelDestinoM6.Location = new Point(10, 94);
            labelDestinoM6.Name = "labelDestinoM6";
            labelDestinoM6.Size = new Size(131, 15);
            labelDestinoM6.TabIndex = 7;
            labelDestinoM6.Text = "Destino M6 (IP, porta):";
            //
            // textBoxIpM6
            //
            textBoxIpM6.Location = new Point(165, 91);
            textBoxIpM6.Name = "textBoxIpM6";
            textBoxIpM6.Size = new Size(120, 23);
            textBoxIpM6.TabIndex = 8;
            //
            // numericPortaM6
            //
            numericPortaM6.Location = new Point(295, 91);
            numericPortaM6.Maximum = new decimal(new int[] { 65535, 0, 0, 0 });
            numericPortaM6.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numericPortaM6.Name = "numericPortaM6";
            numericPortaM6.Size = new Size(75, 23);
            numericPortaM6.TabIndex = 9;
            numericPortaM6.Value = new decimal(new int[] { 1, 0, 0, 0 });
            //
            // labelPortaConfirmacao
            //
            labelPortaConfirmacao.AutoSize = true;
            labelPortaConfirmacao.Location = new Point(10, 127);
            labelPortaConfirmacao.Name = "labelPortaConfirmacao";
            labelPortaConfirmacao.Size = new Size(124, 15);
            labelPortaConfirmacao.TabIndex = 10;
            labelPortaConfirmacao.Text = "100/10 ao M1 (porta):";
            //
            // numericPortaConfirmacaoM1
            //
            numericPortaConfirmacaoM1.Location = new Point(165, 124);
            numericPortaConfirmacaoM1.Maximum = new decimal(new int[] { 65535, 0, 0, 0 });
            numericPortaConfirmacaoM1.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numericPortaConfirmacaoM1.Name = "numericPortaConfirmacaoM1";
            numericPortaConfirmacaoM1.Size = new Size(75, 23);
            numericPortaConfirmacaoM1.TabIndex = 11;
            numericPortaConfirmacaoM1.Value = new decimal(new int[] { 1, 0, 0, 0 });
            //
            // labelPortaConfirmacaoObs
            //
            labelPortaConfirmacaoObs.AutoSize = true;
            labelPortaConfirmacaoObs.ForeColor = SystemColors.GrayText;
            labelPortaConfirmacaoObs.Location = new Point(250, 127);
            labelPortaConfirmacaoObs.Name = "labelPortaConfirmacaoObs";
            labelPortaConfirmacaoObs.Size = new Size(160, 15);
            labelPortaConfirmacaoObs.TabIndex = 12;
            labelPortaConfirmacaoObs.Text = "no IP de origem de cada MU";
            //
            // groupBoxPadroes
            //
            groupBoxPadroes.Controls.Add(labelPickupF50);
            groupBoxPadroes.Controls.Add(numericPickupF50);
            groupBoxPadroes.Controls.Add(labelPickupF51);
            groupBoxPadroes.Controls.Add(numericPickupF51);
            groupBoxPadroes.Controls.Add(labelDial);
            groupBoxPadroes.Controls.Add(numericDial);
            groupBoxPadroes.Controls.Add(labelCurva);
            groupBoxPadroes.Controls.Add(comboBoxCurva);
            groupBoxPadroes.Location = new Point(482, 3);
            groupBoxPadroes.Name = "groupBoxPadroes";
            groupBoxPadroes.Size = new Size(300, 160);
            groupBoxPadroes.TabIndex = 1;
            groupBoxPadroes.TabStop = false;
            groupBoxPadroes.Text = "Padrões do E0 (até chegar um 100/11)";
            //
            // labelPickupF50
            //
            labelPickupF50.AutoSize = true;
            labelPickupF50.Location = new Point(10, 28);
            labelPickupF50.Name = "labelPickupF50";
            labelPickupF50.Size = new Size(88, 15);
            labelPickupF50.TabIndex = 0;
            labelPickupF50.Text = "Pickup F50 (A):";
            //
            // numericPickupF50
            //
            numericPickupF50.DecimalPlaces = 2;
            numericPickupF50.Location = new Point(130, 25);
            numericPickupF50.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            numericPickupF50.Minimum = new decimal(new int[] { 1, 0, 0, 131072 });
            numericPickupF50.Name = "numericPickupF50";
            numericPickupF50.Size = new Size(90, 23);
            numericPickupF50.TabIndex = 1;
            numericPickupF50.Value = new decimal(new int[] { 1, 0, 0, 131072 });
            //
            // labelPickupF51
            //
            labelPickupF51.AutoSize = true;
            labelPickupF51.Location = new Point(10, 61);
            labelPickupF51.Name = "labelPickupF51";
            labelPickupF51.Size = new Size(88, 15);
            labelPickupF51.TabIndex = 2;
            labelPickupF51.Text = "Pickup F51 (A):";
            //
            // numericPickupF51
            //
            numericPickupF51.DecimalPlaces = 2;
            numericPickupF51.Location = new Point(130, 58);
            numericPickupF51.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            numericPickupF51.Minimum = new decimal(new int[] { 1, 0, 0, 131072 });
            numericPickupF51.Name = "numericPickupF51";
            numericPickupF51.Size = new Size(90, 23);
            numericPickupF51.TabIndex = 3;
            numericPickupF51.Value = new decimal(new int[] { 1, 0, 0, 131072 });
            //
            // labelDial
            //
            labelDial.AutoSize = true;
            labelDial.Location = new Point(10, 94);
            labelDial.Name = "labelDial";
            labelDial.Size = new Size(55, 15);
            labelDial.TabIndex = 4;
            labelDial.Text = "Dial F51:";
            //
            // numericDial
            //
            numericDial.DecimalPlaces = 3;
            numericDial.Increment = new decimal(new int[] { 1, 0, 0, 131072 });
            numericDial.Location = new Point(130, 91);
            numericDial.Maximum = new decimal(new int[] { 100, 0, 0, 0 });
            numericDial.Minimum = new decimal(new int[] { 1, 0, 0, 196608 });
            numericDial.Name = "numericDial";
            numericDial.Size = new Size(90, 23);
            numericDial.TabIndex = 5;
            numericDial.Value = new decimal(new int[] { 1, 0, 0, 196608 });
            //
            // labelCurva
            //
            labelCurva.AutoSize = true;
            labelCurva.Location = new Point(10, 127);
            labelCurva.Name = "labelCurva";
            labelCurva.Size = new Size(41, 15);
            labelCurva.TabIndex = 6;
            labelCurva.Text = "Curva:";
            //
            // comboBoxCurva
            //
            comboBoxCurva.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBoxCurva.Location = new Point(130, 124);
            comboBoxCurva.Name = "comboBoxCurva";
            comboBoxCurva.Size = new Size(160, 23);
            comboBoxCurva.TabIndex = 7;
            //
            // groupBoxTempos
            //
            groupBoxTempos.Controls.Add(labelRemocao);
            groupBoxTempos.Controls.Add(numericRemocao);
            groupBoxTempos.Controls.Add(labelLimiar);
            groupBoxTempos.Controls.Add(numericLimiar);
            groupBoxTempos.Controls.Add(labelFixos);
            groupBoxTempos.Location = new Point(791, 3);
            groupBoxTempos.Name = "groupBoxTempos";
            groupBoxTempos.Size = new Size(420, 160);
            groupBoxTempos.TabIndex = 2;
            groupBoxTempos.TabStop = false;
            groupBoxTempos.Text = "Temporizações";
            //
            // labelRemocao
            //
            labelRemocao.AutoSize = true;
            labelRemocao.Location = new Point(10, 28);
            labelRemocao.Name = "labelRemocao";
            labelRemocao.Size = new Size(160, 15);
            labelRemocao.TabIndex = 0;
            labelRemocao.Text = "Remoção da thread (s) (A9):";
            //
            // numericRemocao
            //
            numericRemocao.DecimalPlaces = 1;
            numericRemocao.Location = new Point(195, 25);
            numericRemocao.Maximum = new decimal(new int[] { 3600, 0, 0, 0 });
            numericRemocao.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numericRemocao.Name = "numericRemocao";
            numericRemocao.Size = new Size(70, 23);
            numericRemocao.TabIndex = 1;
            numericRemocao.Value = new decimal(new int[] { 1, 0, 0, 0 });
            //
            // labelLimiar
            //
            labelLimiar.AutoSize = true;
            labelLimiar.Location = new Point(10, 61);
            labelLimiar.Name = "labelLimiar";
            labelLimiar.Size = new Size(180, 15);
            labelLimiar.TabIndex = 2;
            labelLimiar.Text = "Limiar de corrente nula (A) (A14):";
            //
            // numericLimiar
            //
            numericLimiar.DecimalPlaces = 2;
            numericLimiar.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            numericLimiar.Location = new Point(195, 58);
            numericLimiar.Maximum = new decimal(new int[] { 1000, 0, 0, 0 });
            numericLimiar.Minimum = new decimal(new int[] { 1, 0, 0, 131072 });
            numericLimiar.Name = "numericLimiar";
            numericLimiar.Size = new Size(70, 23);
            numericLimiar.TabIndex = 3;
            numericLimiar.Value = new decimal(new int[] { 1, 0, 0, 131072 });
            //
            // labelFixos
            //
            labelFixos.ForeColor = SystemColors.GrayText;
            labelFixos.Location = new Point(10, 92);
            labelFixos.Name = "labelFixos";
            labelFixos.Size = new Size(400, 60);
            labelFixos.TabIndex = 4;
            labelFixos.Text = "Fixos";
            //
            // listViewMUs
            //
            listViewMUs.Columns.AddRange(new ColumnHeader[] { columnHeaderIdMU, columnHeaderIp, columnHeaderEstado, columnHeaderIa, columnHeaderIb, columnHeaderIc, columnHeaderAcumulador, columnHeaderUltimoTrip, columnHeaderRecebidos, columnHeaderProcessados, columnHeaderCiclo, columnHeaderPickupF51, columnHeaderPickupF50, columnHeaderDial, columnHeaderCurva });
            listViewMUs.Dock = DockStyle.Fill;
            listViewMUs.FullRowSelect = true;
            listViewMUs.GridLines = true;
            listViewMUs.Location = new Point(3, 223);
            listViewMUs.Name = "listViewMUs";
            listViewMUs.Size = new Size(1378, 392);
            listViewMUs.TabIndex = 2;
            listViewMUs.UseCompatibleStateImageBehavior = false;
            listViewMUs.View = View.Details;
            //
            // columnHeaderIdMU
            //
            columnHeaderIdMU.Text = "idMU";
            columnHeaderIdMU.Width = 50;
            //
            // columnHeaderIp
            //
            columnHeaderIp.Text = "IP";
            columnHeaderIp.Width = 110;
            //
            // columnHeaderEstado
            //
            columnHeaderEstado.Text = "Estado";
            columnHeaderEstado.Width = 160;
            //
            // columnHeaderIa
            //
            columnHeaderIa.Text = "Ia (A)";
            columnHeaderIa.Width = 70;
            //
            // columnHeaderIb
            //
            columnHeaderIb.Text = "Ib (A)";
            columnHeaderIb.Width = 70;
            //
            // columnHeaderIc
            //
            columnHeaderIc.Text = "Ic (A)";
            columnHeaderIc.Width = 70;
            //
            // columnHeaderAcumulador
            //
            columnHeaderAcumulador.Text = "F51 (%)";
            columnHeaderAcumulador.Width = 65;
            //
            // columnHeaderUltimoTrip
            //
            columnHeaderUltimoTrip.Text = "Último trip";
            columnHeaderUltimoTrip.Width = 130;
            //
            // columnHeaderRecebidos
            //
            columnHeaderRecebidos.Text = "Recebidos";
            columnHeaderRecebidos.Width = 80;
            //
            // columnHeaderProcessados
            //
            columnHeaderProcessados.Text = "Processados";
            columnHeaderProcessados.Width = 85;
            //
            // columnHeaderCiclo
            //
            columnHeaderCiclo.Text = "Ciclo (ms)";
            columnHeaderCiclo.Width = 75;
            //
            // columnHeaderPickupF51
            //
            columnHeaderPickupF51.Text = "Pickup F51 (A)";
            columnHeaderPickupF51.Width = 95;
            //
            // columnHeaderPickupF50
            //
            columnHeaderPickupF50.Text = "Pickup F50 (A)";
            columnHeaderPickupF50.Width = 95;
            //
            // columnHeaderDial
            //
            columnHeaderDial.Text = "Dial";
            columnHeaderDial.Width = 50;
            //
            // columnHeaderCurva
            //
            columnHeaderCurva.Text = "Curva";
            columnHeaderCurva.Width = 140;
            //
            // listBoxLog
            //
            listBoxLog.Dock = DockStyle.Fill;
            listBoxLog.Font = new Font("Consolas", 9F);
            listBoxLog.FormattingEnabled = true;
            listBoxLog.HorizontalScrollbar = true;
            listBoxLog.IntegralHeight = false;
            listBoxLog.Location = new Point(3, 621);
            listBoxLog.Name = "listBoxLog";
            listBoxLog.Size = new Size(1378, 174);
            listBoxLog.TabIndex = 3;
            //
            // statusStripPrincipal
            //
            statusStripPrincipal.Items.AddRange(new ToolStripItem[] { toolStripStatusLabelResumo });
            statusStripPrincipal.Location = new Point(0, 798);
            statusStripPrincipal.Name = "statusStripPrincipal";
            statusStripPrincipal.Size = new Size(1384, 22);
            statusStripPrincipal.TabIndex = 1;
            //
            // toolStripStatusLabelResumo
            //
            toolStripStatusLabelResumo.Name = "toolStripStatusLabelResumo";
            toolStripStatusLabelResumo.Size = new Size(45, 17);
            toolStripStatusLabelResumo.Text = "Parado";
            //
            // timerTela
            //
            timerTela.Interval = 200;
            timerTela.Tick += timerTela_Tick;
            //
            // Form1
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1384, 820);
            Controls.Add(tableLayoutPanelPrincipal);
            Controls.Add(statusStripPrincipal);
            Name = "Form1";
            Text = "Módulo 2 - Proteção (ANSI 50/51/50BF)";
            FormClosing += Form1_FormClosing;
            tableLayoutPanelPrincipal.ResumeLayout(false);
            panelBotoes.ResumeLayout(false);
            panelBotoes.PerformLayout();
            panelConfiguracao.ResumeLayout(false);
            groupBoxRede.ResumeLayout(false);
            groupBoxRede.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numericPortaM1).EndInit();
            ((System.ComponentModel.ISupportInitialize)numericPortaEscutaM3).EndInit();
            ((System.ComponentModel.ISupportInitialize)numericPortaM3).EndInit();
            ((System.ComponentModel.ISupportInitialize)numericPortaM6).EndInit();
            ((System.ComponentModel.ISupportInitialize)numericPortaConfirmacaoM1).EndInit();
            groupBoxPadroes.ResumeLayout(false);
            groupBoxPadroes.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numericPickupF50).EndInit();
            ((System.ComponentModel.ISupportInitialize)numericPickupF51).EndInit();
            ((System.ComponentModel.ISupportInitialize)numericDial).EndInit();
            groupBoxTempos.ResumeLayout(false);
            groupBoxTempos.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numericRemocao).EndInit();
            ((System.ComponentModel.ISupportInitialize)numericLimiar).EndInit();
            statusStripPrincipal.ResumeLayout(false);
            statusStripPrincipal.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TableLayoutPanel tableLayoutPanelPrincipal;
        private Panel panelBotoes;
        private Label labelInfo;
        private Button buttonParar;
        private Button buttonIniciar;
        private Panel panelConfiguracao;
        private GroupBox groupBoxRede;
        private Label labelPortaM1;
        private NumericUpDown numericPortaM1;
        private Label labelPortaEscutaM3;
        private NumericUpDown numericPortaEscutaM3;
        private Label labelDestinoM3;
        private TextBox textBoxIpM3;
        private NumericUpDown numericPortaM3;
        private Label labelDestinoM6;
        private TextBox textBoxIpM6;
        private NumericUpDown numericPortaM6;
        private Label labelPortaConfirmacao;
        private NumericUpDown numericPortaConfirmacaoM1;
        private Label labelPortaConfirmacaoObs;
        private GroupBox groupBoxPadroes;
        private Label labelPickupF50;
        private NumericUpDown numericPickupF50;
        private Label labelPickupF51;
        private NumericUpDown numericPickupF51;
        private Label labelDial;
        private NumericUpDown numericDial;
        private Label labelCurva;
        private ComboBox comboBoxCurva;
        private GroupBox groupBoxTempos;
        private Label labelRemocao;
        private NumericUpDown numericRemocao;
        private Label labelLimiar;
        private NumericUpDown numericLimiar;
        private Label labelFixos;
        private ListView listViewMUs;
        private ColumnHeader columnHeaderIdMU;
        private ColumnHeader columnHeaderIp;
        private ColumnHeader columnHeaderEstado;
        private ColumnHeader columnHeaderIa;
        private ColumnHeader columnHeaderIb;
        private ColumnHeader columnHeaderIc;
        private ColumnHeader columnHeaderAcumulador;
        private ColumnHeader columnHeaderUltimoTrip;
        private ColumnHeader columnHeaderRecebidos;
        private ColumnHeader columnHeaderProcessados;
        private ColumnHeader columnHeaderCiclo;
        private ColumnHeader columnHeaderPickupF51;
        private ColumnHeader columnHeaderPickupF50;
        private ColumnHeader columnHeaderDial;
        private ColumnHeader columnHeaderCurva;
        private ListBox listBoxLog;
        private StatusStrip statusStripPrincipal;
        private ToolStripStatusLabel toolStripStatusLabelResumo;
        private System.Windows.Forms.Timer timerTela;
    }
}
