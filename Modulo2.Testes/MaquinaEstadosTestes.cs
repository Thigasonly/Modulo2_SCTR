using Modulo2.Core.Protecao;

namespace Modulo2.Testes
{
    // FSM E0–E6 com relógio simulado (req. 2.1): o teste escolhe o instante de cada amostra, em segundos.
    public class MaquinaEstadosTestes
    {
        // Ajuste dos casos: pickup F51 100 A, dial 0,1, Normal Inversa, limiar de corrente nula 1 A
        private static Configuracao Ajuste(double pickupF50)
        {
            return new Configuracao { PickupF50 = pickupF50, PickupF51 = 100, DialF51 = 0.1, TipoCurva = 0, LimiarCorrenteNula = 1 };
        }

        // FSM que nasceu em t = 0 e passou ao E1 em t = 1 s com os padrões (A12)
        private static MaquinaEstados NovaEmE1(double pickupF50 = 1000)
        {
            var fsm = new MaquinaEstados(Ajuste(pickupF50), 0);
            fsm.VerificarPrazos(1.0);
            return fsm;
        }

        // Uma medição com as 3 fases iguais (como o M1 real), no instante t
        private static AcaoFSM Medir(MaquinaEstados fsm, double corrente, double t)
        {
            return fsm.ProcessarMedicao(corrente, corrente, corrente, t);
        }

        // --- E0 (A12) ---

        [Fact]
        public void E0_espera_1s_e_depois_usa_os_padroes()
        {
            var fsm = new MaquinaEstados(Ajuste(1000), 0);

            fsm.VerificarPrazos(0.5);
            Assert.Equal(EstadoMU.E0, fsm.Estado); // ainda esperando o 100/11

            fsm.VerificarPrazos(1.0);
            Assert.Equal(EstadoMU.E1, fsm.Estado);
            Assert.Equal(100, fsm.PickupF51); // padrão da tela
        }

        [Fact]
        public void E0_vai_ao_E1_quando_chega_o_100_11()
        {
            var fsm = new MaquinaEstados(Ajuste(1000), 0);

            string? erro = fsm.AplicarParametro("pickup_F51", 20);

            Assert.Null(erro);
            Assert.Equal(EstadoMU.E1, fsm.Estado);
            Assert.Equal(20, fsm.PickupF51);
        }

        // --- MODELO: trip ---

        // D3: E1 → E2 → E3 na mesma amostra, sem esperar o próximo pacote (req. 3.1)
        [Fact]
        public void F50_dispara_na_mesma_amostra_que_sai_do_E1()
        {
            // Arrange: F50 em 500 A
            var fsm = NovaEmE1(pickupF50: 500);

            // Act: o primeiro pacote do curto já vem com 600 A
            AcaoFSM acao = Medir(fsm, 600, 1.0);

            // Assert
            Assert.Equal(AcaoFSM.Trip, acao);
            Assert.Equal(EstadoMU.E3, fsm.Estado);
            Assert.Equal("F50", fsm.FuncaoTrip);
            Assert.Equal(600, fsm.CorrenteTrip);

            fsm.ConcluirTrip(); // a ProtecaoMU chama depois de enviar as 3 mensagens
            Assert.Equal(EstadoMU.E4, fsm.Estado);
        }

        // D2 com pacotes a 100 ms: a curva de 1,003 s fecha no 11º pacote depois do pickup (1,1 s)
        [Fact]
        public void F51_com_pacotes_a_100ms_dispara_no_11o_pacote()
        {
            var fsm = NovaEmE1();
            double instanteTrip = -1;

            for (int k = 0; k <= 20; k++)
            {
                double t = 1.0 + k * 0.1;
                if (Medir(fsm, 200, t) == AcaoFSM.Trip)
                {
                    instanteTrip = t;
                    break;
                }
            }

            Assert.Equal("F51", fsm.FuncaoTrip);
            Assert.Equal(2.1, instanteTrip, 6); // entrou no E2 em 1,0 s; 11 × 100 ms depois
        }

        [Fact]
        public void E2_volta_ao_E1_abaixo_do_pickup_e_zera_o_acumulador()
        {
            var fsm = NovaEmE1();
            Medir(fsm, 200, 1.0); // pickup: E2
            Medir(fsm, 200, 1.1);
            Assert.True(fsm.F51.Valor > 0);

            Medir(fsm, 50, 1.2); // era só um transitório (partida de motor)

            Assert.Equal(EstadoMU.E1, fsm.Estado);
            Assert.Equal(0, fsm.F51.Valor);
        }

        // Cenário 2: o transitório devolve a ação Transitorio com os dados que vão para o log
        [Fact]
        public void Transitorio_devolve_duracao_pico_e_fracao_da_curva()
        {
            // Arrange
            var fsm = NovaEmE1();

            // Act: 30 ms acima do pickup (100 A), com pico de 250 A, e depois volta
            Medir(fsm, 200, 1.000); // entra no E2 (a curva começa a contar aqui)
            Medir(fsm, 250, 1.010);
            Medir(fsm, 180, 1.020);
            AcaoFSM acao = Medir(fsm, 50, 1.030);

            // Assert: cada amostra cumpriu Δt / t_curva(I) da curva
            double fracaoEsperada = 0.010 / FuncoesProtecao.TempoCurvaF51(250, 100, 0.1, 0)
                                  + 0.010 / FuncoesProtecao.TempoCurvaF51(180, 100, 0.1, 0);
            Assert.Equal(AcaoFSM.Transitorio, acao);
            Assert.Equal(EstadoMU.E1, fsm.Estado);
            Assert.Equal(0.030, fsm.DuracaoTransitorioS, 6);
            Assert.Equal(250, fsm.PicoTransitorio);
            Assert.Equal(fracaoEsperada, fsm.FracaoCurvaTransitorio, 6);
            Assert.Equal(0, fsm.F51.Valor); // o acumulador zera depois de copiar a fração
        }

        [Fact]
        public void Segundo_transitorio_nao_herda_o_pico_do_anterior()
        {
            var fsm = NovaEmE1();
            Medir(fsm, 300, 1.000);
            Medir(fsm, 50, 1.001);
            Assert.Equal(300, fsm.PicoTransitorio);

            Medir(fsm, 150, 2.000);
            AcaoFSM acao = Medir(fsm, 50, 2.005);

            Assert.Equal(AcaoFSM.Transitorio, acao);
            Assert.Equal(150, fsm.PicoTransitorio);
            Assert.Equal(0.005, fsm.DuracaoTransitorioS, 6);
        }

        // --- MODELO: E4 (supervisão do 50BF) ---

        // A13: 3 amostras seguidas abaixo do pickup dentro de 100 ms = o disjuntor abriu
        [Fact]
        public void E4_volta_ao_E1_com_3_amostras_abaixo_do_pickup()
        {
            // Arrange: trip em t = 1,0 s
            var fsm = NovaEmE1(pickupF50: 500);
            Medir(fsm, 600, 1.0);
            fsm.ConcluirTrip();

            // Act + Assert: o disjuntor abriu; o M1 manda amostras a 1 ms
            Assert.Equal(AcaoFSM.Nenhuma, Medir(fsm, 0, 1.030));
            Assert.Equal(AcaoFSM.Nenhuma, Medir(fsm, 0, 1.031));
            Assert.Equal(AcaoFSM.FimEvento, Medir(fsm, 0, 1.032));
            Assert.Equal(EstadoMU.E1, fsm.Estado);
        }

        // A13: as 3 amostras têm que ser seguidas; um pico no meio recomeça a contagem
        [Fact]
        public void Pico_no_E4_zera_a_contagem()
        {
            // Arrange: trip em t = 1,0 s
            var fsm = NovaEmE1(pickupF50: 500);
            Medir(fsm, 600, 1.0);
            fsm.ConcluirTrip();

            // Act + Assert: 2 amostras em 0 A, um pico de 300 A e a contagem volta a zero
            Assert.Equal(AcaoFSM.Nenhuma, Medir(fsm, 0, 1.030));
            Assert.Equal(AcaoFSM.Nenhuma, Medir(fsm, 0, 1.031));
            Assert.Equal(AcaoFSM.Nenhuma, Medir(fsm, 300, 1.032)); // pico: ainda não dá para dizer que abriu
            Assert.Equal(AcaoFSM.Nenhuma, Medir(fsm, 0, 1.033));   // 1ª depois do pico
            Assert.Equal(AcaoFSM.Nenhuma, Medir(fsm, 0, 1.034));   // 2ª
            Assert.Equal(EstadoMU.E4, fsm.Estado);
            Assert.Equal(AcaoFSM.FimEvento, Medir(fsm, 0, 1.035)); // 3ª seguida: o disjuntor abriu
            Assert.Equal(EstadoMU.E1, fsm.Estado);
        }

        // Um pacote que chega no E5 volta ao E1 e é avaliado na hora: um curto nele dispara sem esperar outro pacote
        [Fact]
        public void Pacote_que_volta_do_E5_com_curto_dispara_na_mesma_amostra()
        {
            // Arrange: E5 por falta de pacotes (como no teste do watchdog abaixo)
            var fsm = NovaEmE1(pickupF50: 500);
            Medir(fsm, 10, 1.0);
            Assert.Equal(AcaoFSM.ErroRede, fsm.VerificarPrazos(1.31));
            Assert.Equal(EstadoMU.E5, fsm.Estado);

            // Act: a rede volta e o primeiro pacote já é um curto de 600 A
            AcaoFSM acao = Medir(fsm, 600, 2.0);

            // Assert: E5 → E1 → E2 → E3 na mesma amostra
            Assert.Equal(AcaoFSM.Trip, acao);
            Assert.Equal(EstadoMU.E3, fsm.Estado);
            Assert.Equal("F50", fsm.FuncaoTrip);
        }

        [Fact]
        public void E4_vai_ao_E6_se_o_disjuntor_nao_abrir_em_100ms_e_volta_ao_E1_com_corrente_nula()
        {
            var fsm = NovaEmE1(pickupF50: 500);
            Medir(fsm, 600, 1.0); // trip em t = 1,0 s
            fsm.ConcluirTrip();

            Assert.Equal(AcaoFSM.Nenhuma, Medir(fsm, 600, 1.05)); // a corrente continua alta
            Assert.Equal(AcaoFSM.Nenhuma, fsm.VerificarPrazos(1.09));
            Assert.Equal(AcaoFSM.FalhaDisjuntor, fsm.VerificarPrazos(1.11)); // passou de 100 ms
            Assert.Equal(EstadoMU.E6, fsm.Estado);

            Assert.Equal(AcaoFSM.Nenhuma, Medir(fsm, 600, 1.12));   // retaguarda ainda abrindo
            Assert.Equal(AcaoFSM.FimEvento, Medir(fsm, 0.5, 1.15)); // A14: abaixo do limiar de 1 A
            Assert.Equal(EstadoMU.E1, fsm.Estado);
        }

        // --- E5 (watchdog) ---

        [Fact]
        public void Watchdog_de_300ms_leva_ao_E5_e_um_pacote_volta_ao_E1()
        {
            var fsm = NovaEmE1();
            Medir(fsm, 10, 1.0); // último pacote

            Assert.Equal(AcaoFSM.Nenhuma, fsm.VerificarPrazos(1.29));
            Assert.Equal(AcaoFSM.ErroRede, fsm.VerificarPrazos(1.31));
            Assert.Equal(EstadoMU.E5, fsm.Estado);
            Assert.Equal(AcaoFSM.Nenhuma, fsm.VerificarPrazos(1.5)); // o alarme sai uma vez só

            Medir(fsm, 10, 2.0); // a rede voltou
            Assert.Equal(EstadoMU.E1, fsm.Estado);
        }

        // --- 100/11 (D6) ---

        [Fact]
        public void Parametros_validos_sao_aplicados()
        {
            var fsm = NovaEmE1(pickupF50: 500);

            Assert.Null(fsm.AplicarParametro("pickup_F50", 800));
            Assert.Null(fsm.AplicarParametro("pickup_F51", 150));
            Assert.Null(fsm.AplicarParametro("dial_F51", 0.5));
            Assert.Null(fsm.AplicarParametro("tipo_curva", 2));

            Assert.Equal(800, fsm.PickupF50);
            Assert.Equal(150, fsm.PickupF51);
            Assert.Equal(0.5, fsm.DialF51);
            Assert.Equal(2, fsm.TipoCurva);
        }

        // MODELO: cada InlineData é um 100/11 que a D6 recusa. Ajuste em vigor: F50 500 A, F51 100 A, dial 0,1, curva 0.
        [Theory]
        [InlineData("tipo_curva", 4)]  // fora de 0–3
        [InlineData("pickup_F51", 0)]  // ≤ 0
        [InlineData("tipo_curva", -1)]   // fora de 0–3
        [InlineData("tipo_curva", 1.5)]  // não é inteiro
        [InlineData("dial_F51", 0)]      // ≤ 0
        [InlineData("pickup_F51", 600)]  // acima do F50 em vigor (500 A)
        [InlineData("pickup_F50", 80)]   // abaixo do F51 em vigor (100 A)
        [InlineData("pickup_F52", 20)]   // nome que não existe
        public void Parametro_invalido_e_recusado_e_o_anterior_continua(string parametro, double valor)
        {
            var fsm = NovaEmE1(pickupF50: 500);

            string? erro = fsm.AplicarParametro(parametro, valor);

            Assert.NotNull(erro); // o motivo vai para o log, sem ACK
            Assert.Equal(500, fsm.PickupF50);
            Assert.Equal(100, fsm.PickupF51);
            Assert.Equal(0.1, fsm.DialF51);
            Assert.Equal(0, fsm.TipoCurva);
        }
    }
}
