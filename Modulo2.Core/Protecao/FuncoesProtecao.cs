namespace Modulo2.Core.Protecao
{
    // Funções puras da proteção: sem rede, sem thread, sem relógio.
    // Recebem números e devolvem números, por isso dá para testar cada uma sozinha (req. 2.1).
    public static class FuncoesProtecao
    {
        // Constantes da IEC 60255, na ordem do código tipo_curva (A11):
        // 0 Normal Inversa, 1 Muito Inversa, 2 Extremamente Inversa, 3 Inversa Longa.
        private static readonly double[] K = { 0.14, 13.5, 80, 120 };
        private static readonly double[] Alfa = { 0.02, 1, 2, 1 };

        // D6: tipo_curva fora de 0–3 é recusado.
        public static bool TipoCurvaValido(int tipoCurva)
        {
            return tipoCurva >= 0 && tipoCurva < K.Length;
        }

        // D1: avalia a maior das 3 fases; a fase vai na descrição do 200/3. Empate fica com a primeira.
        public static (double Corrente, string Fase) MaiorFase(double ia, double ib, double ic)
        {
            if (ia >= ib && ia >= ic)
                return (ia, "A");
            if (ib >= ic)
                return (ib, "B");
            return (ic, "C");
        }

        // F50 (instantânea): atua assim que a corrente passa do pickup, sem esperar tempo nenhum.
        public static bool AtuaF50(double corrente, double pickupF50)
        {
            return corrente > pickupF50;
        }

        // F51: tempo de trip, em segundos, se a corrente ficasse constante.
        // t = dial · k / ((I / pickup)^α − 1)
        public static double TempoCurvaF51(double corrente, double pickupF51, double dial, int tipoCurva)
        {
            double multiplo = corrente / pickupF51; // quantas vezes o pickup
            if (multiplo <= 1)
                return double.PositiveInfinity; // no pickup ou abaixo: a curva não atua (o divisor seria 0 ou negativo)
            return dial * K[tipoCurva] / (Math.Pow(multiplo, Alfa[tipoCurva]) - 1);
        }
    }
}
