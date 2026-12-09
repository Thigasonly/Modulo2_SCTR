using Modulo2.Core.Protecao;

namespace Modulo2.Testes
{
    // Curvas IEC, F50 e acumulador da F51 (req. 2.1).
    public class FuncoesProtecaoTestes
    {
        // Ajuste dos casos de teste: pickup 100 A, dial 0,1
        private const double Pickup = 100;
        private const double Dial = 0.1;
        private const int NormalInversa = 0;
        private const double PassoS = 0.001; // amostra a cada 1 ms (10 MUs a 1 ms, Etapa 6)

        // Relógio simulado: manda uma amostra de "corrente" a cada 1 ms, por até duracaoS.
        // Devolve o tempo até o trip, ou duracaoS se não disparou. Conta passos inteiros
        // (i * PassoS) para não acumular erro de soma de double no tempo.
        private static double Simular(AcumuladorF51 f51, double corrente, double duracaoS, int tipoCurva = NormalInversa)
        {
            int passos = (int)Math.Round(duracaoS / PassoS);
            double tempoCurva = FuncoesProtecao.TempoCurvaF51(corrente, Pickup, Dial, tipoCurva);
            for (int i = 1; i <= passos; i++)
            {
                if (f51.Somar(PassoS, tempoCurva))
                    return i * PassoS;
            }
            return duracaoS;
        }

        // --- MODELO: fórmula da curva com [Theory] ---
        // Cada InlineData é um caso: corrente, tipo de curva, tempo esperado (s).
        // Precisão 3 = compara até a 3ª casa decimal (ms).
        [Theory]
        [InlineData(200, 0, 1.003)] // Normal Inversa, 2x o pickup
        [InlineData(400, 0, 0.498)] // Normal Inversa, 4x o pickup
        [InlineData(200, 1, 1.350)] // Muito Inversa: 0,1 · 13,5 / (2 − 1)
        [InlineData(400, 1, 0.450)] // Muito Inversa: 0,1 · 13,5 / (4 − 1)
        [InlineData(200, 2, 2.667)] // Extremamente Inversa: 0,1 · 80 / (2² − 1)
        [InlineData(400, 2, 0.533)] // Extremamente Inversa: 0,1 · 80 / (4² − 1) = 8 / 15
        [InlineData(200, 3, 12.000)] // Inversa Longa: 0,1 · 120 / (2 − 1)
        [InlineData(400, 3, 4.000)] // Inversa Longa: 0,1 · 120 / (4 − 1)
        public void Tempo_da_curva_F51(double corrente, int tipoCurva, double esperadoS)
        {
            double t = FuncoesProtecao.TempoCurvaF51(corrente, Pickup, Dial, tipoCurva);
            Assert.Equal(esperadoS, t, 3);
        }

        [Theory]
        [InlineData(100)] // no pickup: (I/pickup)^α − 1 = 0, não pode dividir
        [InlineData(50)]  // abaixo do pickup
        public void No_pickup_ou_abaixo_a_curva_nao_atua(double corrente)
        {
            double t = FuncoesProtecao.TempoCurvaF51(corrente, Pickup, Dial, NormalInversa);
            Assert.Equal(double.PositiveInfinity, t);

            var f51 = new AcumuladorF51();
            Simular(f51, corrente, 10); // 10 s de amostras
            Assert.Equal(0, f51.Valor);
        }

        // --- MODELO: acumulador com relógio simulado ---
        [Fact]
        public void Acumulador_a_200A_dispara_em_cerca_de_1003ms()
        {
            // Arrange
            var f51 = new AcumuladorF51();

            // Act: 200 A constantes, por até 5 s
            double t = Simular(f51, 200, 5);

            // Assert: disparou perto de 1,003 s (± 2 ms: 1 amostra a cada 1 ms)
            Assert.True(f51.Disparou);
            Assert.InRange(t, 1.001, 1.005);
        }

        [Fact]
        public void Acumulador_a_400A_dispara_em_cerca_de_498ms()
        {
            // Arrange
            var f51 = new AcumuladorF51();

            // Act: 400 A constantes, por até 5 s
            double t = Simular(f51, 400, 5);

            // Assert: disparou perto de 0,498 s (± 2 ms: 1 amostra a cada 1 ms)
            Assert.True(f51.Disparou);
            Assert.InRange(t, 0.496, 0.500); // InRange(valor, mínimo, máximo): o mínimo vem primeiro
        }

        // Corrente variando: cada trecho cumpre uma fração da curva da sua própria corrente.
        [Fact]
        public void Acumulador_200A_por_500ms_e_depois_400A_dispara_em_cerca_de_750ms()
        {
            // Arrange
            var f51 = new AcumuladorF51();

            // Act 1: 200 A por 0,5 s cumpre cerca de 50 % da curva de 1,003 s
            double t1 = Simular(f51, 200, 0.5);
            Assert.False(f51.Disparou); // ainda não disparou

            // Act 2: o mesmo f51 continua a 400 A; os 50 % restantes levam cerca de 0,25 s
            double t2 = Simular(f51, 400, 5);

            // Assert: disparou perto de 0,75 s no total (± 2 ms)
            Assert.True(f51.Disparou);
            Assert.InRange(t1 + t2, 0.748, 0.752);
        }

        [Fact]
        public void Intervalo_maior_que_o_watchdog_conta_so_300ms()
        {
            var f51 = new AcumuladorF51();
            double tempoCurva = FuncoesProtecao.TempoCurvaF51(200, Pickup, Dial, NormalInversa); // ≈ 1,003 s

            f51.Somar(2.0, tempoCurva); // pacote chega 2 s depois do anterior

            Assert.False(f51.Disparou);                       // sem o teto, 2 s > 1,003 s dispararia
            Assert.Equal(0.3 / tempoCurva, f51.Valor, 6);     // contou só 300 ms
        }

        [Fact]
        public void Zerar_recomeca_a_contagem()
        {
            var f51 = new AcumuladorF51();
            Simular(f51, 200, 0.5);
            Assert.True(f51.Valor > 0);

            f51.Zerar(); // o que a FSM faz ao entrar no E2

            Assert.Equal(0, f51.Valor);
        }

        [Theory]
        [InlineData(50.1, true)]
        [InlineData(50, false)]  // igual ao pickup não atua (é "maior que")
        [InlineData(30, false)]
        public void F50_atua_so_acima_do_pickup(double corrente, bool esperado)
        {
            Assert.Equal(esperado, FuncoesProtecao.AtuaF50(corrente, 50));
        }

        [Theory]
        [InlineData(10, 20, 30, 30, "C")]
        [InlineData(10, 40, 30, 40, "B")]
        [InlineData(50, 40, 30, 50, "A")]
        [InlineData(12, 12, 12, 12, "A")] // M1 real: as 3 fases iguais, fica a A
        public void MaiorFase_escolhe_a_maior_corrente(double ia, double ib, double ic, double corrente, string fase)
        {
            var (c, f) = FuncoesProtecao.MaiorFase(ia, ib, ic);
            Assert.Equal(corrente, c);
            Assert.Equal(fase, f);
        }

        [Theory]
        [InlineData(0, true)]
        [InlineData(3, true)]
        [InlineData(-1, false)]
        [InlineData(4, false)]
        public void Tipo_de_curva_valido_so_de_0_a_3(int tipo, bool esperado)
        {
            Assert.Equal(esperado, FuncoesProtecao.TipoCurvaValido(tipo));
        }
    }
}
