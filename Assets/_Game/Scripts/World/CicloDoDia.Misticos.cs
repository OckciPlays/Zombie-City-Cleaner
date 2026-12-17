using Unity.Netcode;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// Os místicos de hoje (16/12/2026, a pedido do Pedro: "só 1 peixe por espécie por dia no mapa, para a pesca deles não
    /// ficar excessiva"). Quando alguém pesca um místico (o Lúcio-Oco, o Guardião e os 6 novos; os mutantes, não), aquela
    /// espécie sai do sorteio de todos até o dia seguinte (<see cref="Player.PescaJogador.Sortear"/>). Dá para pegar místicos
    /// de espécies diferentes no mesmo dia. O anfitrião anota, pelo número do caderno da pesca
    /// (<see cref="Player.JeitoDoPeixe.Indice"/>), e a rede leva; o dia novo apaga. Não vai no save: carregar o mundo
    /// devolve os místicos do dia.
    /// </summary>
    public partial class CicloDoDia
    {
        /// <summary>Um bit por número do caderno: os místicos pescados no <see cref="DiaDosMisticosRede"/>.</summary>
        public readonly NetworkVariable<ulong> MisticosPegosRede = new(0UL);
        /// <summary>O dia em que os místicos do <see cref="MisticosPegosRede"/> foram pescados.</summary>
        public readonly NetworkVariable<int> DiaDosMisticosRede = new(0);

        /// <summary>Esse místico (o número do caderno) já foi pescado hoje, por alguém?</summary>
        public static bool MisticoPegoHoje(int k)
        {
            var c = Instancia;
            if (c == null || !c.IsSpawned || k < 0 || k >= 64) return false;
            return c.DiaDosMisticosRede.Value == Dia && (c.MisticosPegosRede.Value & (1UL << k)) != 0UL;
        }

        /// <summary>No anfitrião: esse místico (o número do caderno) foi pescado hoje.</summary>
        public static void MisticoPego(int k)
        {
            var c = Instancia;
            if (c == null || !c.IsServer || k < 0 || k >= 64) return;
            if (c.DiaDosMisticosRede.Value != Dia)
            {
                c.DiaDosMisticosRede.Value = Dia;
                c.MisticosPegosRede.Value = 0UL;
            }
            c.MisticosPegosRede.Value |= 1UL << k;
        }

        /// <summary>O teste (o menu do desenvolvedor): devolve os místicos de hoje.</summary>
        public static void MisticosDeVolta()
        {
            var c = Instancia;
            if (c != null && c.IsServer) c.MisticosPegosRede.Value = 0UL;
        }
    }
}
