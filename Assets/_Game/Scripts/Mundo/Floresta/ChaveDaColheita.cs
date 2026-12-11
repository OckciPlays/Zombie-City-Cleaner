using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// A chave de um ponto de colheita (06/12/2026, Docs/31-A-Vegetacao-Nova.md): o pé de mirtilo, o cacho de cogumelos no
    /// tronco caído, o cogumelo do chão. É o lugar dele no mapa do Lakewood, de 0,25 em 0,25 m (o x e o z arredondados, 16
    /// bits cada: o x nos bits de cima, o z nos de baixo), e não a ordem na lista: a mesma em todas as máquinas e no save,
    /// mesmo que a lista mude. A altura não conta.
    /// <para>
    /// Cabe? O mapa do Lakewood vai de 0 a 12 km no x e de 0 a 10 km no z (<see cref="OrigemDeLakewood"/>): de 0 a 48.000 e de
    /// 0 a 40.000 passos de 0,25 m, abaixo dos 65.536 de 16 bits. Então, no mapa inteiro (e até 16.384 m a partir do canto
    /// sudoeste dele), dois pontos têm a mesma chave só se ficam no mesmo quadrado de 0,25 m: sem colisão nenhuma. Fora disso
    /// (outro mundo maior, um teste longe), a conta dá a volta (o resto por 65.536, sem o clamp, que juntaria uma faixa
    /// inteira na beirada numa chave só): repete a cada 16.384 m, longe demais para dois pontos de colheita se confundirem.
    /// </para>
    /// Quem registra os pontos põe dois deles a pelo menos 0,25 m um do outro (a 0,12 m ou menos do mesmo ponto da grade, a
    /// chave é a mesma).
    /// </summary>
    public static class ChaveDaColheita
    {
        /// <summary>O lado do quadrado da chave (m).</summary>
        public const float Passo = 0.25f;
        const float PorMetro = 1f / Passo;

        /// <summary>A chave pela posição do mundo (o y é ignorado).</summary>
        public static uint De(Vector3 posicao)
        {
            Vector3 m = OrigemDeLakewood.NoMapa(posicao);
            // (o arredondamento para cima no meio, igual em todas as máquinas: o Mathf.RoundToInt arredonda o .5 para o par)
            int x = Mathf.FloorToInt(m.x * PorMetro + 0.5f), z = Mathf.FloorToInt(m.z * PorMetro + 0.5f);
            return unchecked(((uint)(x & 0xFFFF) << 16) | (uint)(z & 0xFFFF));
        }

        /// <summary>
        /// O ponto da grade de uma chave, no mundo, com y = 0 (o do quadrado dentro dos primeiros 16.384 m do mapa, que cobre
        /// o Lakewood inteiro). Para o F1 e os testes.
        /// </summary>
        public static Vector3 PosicaoDe(uint chave)
        {
            int x = (int)(chave >> 16), z = (int)(chave & 0xFFFF);
            return OrigemDeLakewood.NoMundo(new Vector3(x * Passo, 0f, z * Passo));
        }
    }
}
