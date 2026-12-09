namespace Modulo2.Core.Protecao
{
    // Acumulador da F51 (D2). A corrente muda entre um pacote e outro, então não dá para
    // contar um tempo fixo de curva: cada amostra cumpre uma fração da curva da corrente atual.
    // A soma das frações chega a 1 (100 %) no instante do trip.
    public class AcumuladorF51
    {
        // Teto do Δt = watchdog (300 ms). Um intervalo maior que isso não é amostra normal:
        // a MU já teria ido para o E5. Sem o teto, pacotes voltando depois de 2 s somariam 2 s de uma vez.
        public const double DtMaximoS = Configuracao.WatchdogMs / 1000.0;

        public double Valor { get; private set; } // 0 a 1; a tela mostra em %

        public bool Disparou => Valor >= 1;

        // Ao entrar no E2 (pickup) a contagem recomeça do zero.
        public void Zerar()
        {
            Valor = 0;
        }

        // Soma a fração da curva cumprida em dtS segundos. Devolve true quando chega a 1 (trip da F51).
        // tempoCurvaS vem de FuncoesProtecao.TempoCurvaF51 com a corrente desta amostra.
        public bool Somar(double dtS, double tempoCurvaS)
        {
            double dt = Math.Min(dtS, DtMaximoS);
            Valor += dt / tempoCurvaS; // tempo infinito (abaixo do pickup) soma 0
            return Disparou;
        }
    }
}
