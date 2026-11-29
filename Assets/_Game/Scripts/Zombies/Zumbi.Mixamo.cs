using UnityEngine;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// As animações do Mixamo nos zumbis (26/11/2026, a pedido do Pedro: "zombie crawl", "zombie biting (para alguns ocos que
    /// estão caídos)" e as do mutante para o Brutamonte; a montagem: MontagemDosZumbis.Mixamo.cs). No Animator, dois estados
    /// novos na camada base, sem transição de volta (o "Pernas" de antes leva de volta, como os outros):
    ///  - <b>MordendoNoChao</b> ("Pernas" em 8): o Oco que rasteja ataca mordendo, de quatro, em vez do golpe do tronco (que
    ///    ele não tinha: o tronco de pé por cima do rastejar ficava torto). Dura <see cref="TempoDaMordida"/> e volta a rastejar;
    ///  - <b>VirandoNoLugar</b> ("Pernas" em 9): o Brutamonte procurando, parado, gira devagar no lugar (o olho nas costas
    ///    varre em volta): os pés dão os passos do giro, em vez de o corpo deslizar girando.
    /// Os dois só entram se o controlador tem o estado (os zumbis montados antes não têm).
    /// </summary>
    public partial class Zumbi
    {
        static readonly int MordendoNoChaoId = Animator.StringToHash("MordendoNoChao");
        static readonly int VirandoNoLugarId = Animator.StringToHash("VirandoNoLugar");
        const int PernasMordendo = 8, PernasVirando = 9;
        /// <summary>A mordida de quem rasteja (o tempo do golpe, como o dos outros).</summary>
        const float TempoDaMordida = 1.2f;
        float _mordendoAte;
        int _pernasAplicadas = -1;

        /// <summary>O "Pernas" com as do Mixamo por cima: rastejando e mordendo (8), o Brutamonte girando no lugar (9).</summary>
        int PernasComOMixamo(int pernas)
        {
            int devorar = PernasDoDevorar(pernas);   // (29/11/2026: descendo, comendo e levantando do corpo, Zumbi.Devorar.cs)
            if (devorar >= 0) return devorar;
            if (pernas == 4 && Time.time < _mordendoAte && animador.HasState(0, MordendoNoChaoId)) return PernasMordendo;
            if (pernas == 7 && tipo == TipoDeZumbi.Brutamonte && FaseBruto == FaseDoBruto.Procurando && Velocidade < 0.15f
                && animador.HasState(0, VirandoNoLugarId)) return PernasVirando;
            return pernas;
        }

        /// <summary>O golpe de quem rasteja: a mordida no chão (em todas as máquinas, do <see cref="MostrarGolpe"/>).</summary>
        void MorderNoChao()
        {
            if (PernasNoAnimador != 4) return;
            _mordendoAte = Time.time + TempoDaMordida;
            AplicarPernasNoAnimador();
        }

        /// <summary>A cada quadro, em todas as máquinas: a mordida acaba com o tempo, e o giro do Brutamonte vem com a fase e a
        /// velocidade (o "Pernas" só é posto de novo quando muda).</summary>
        void PernasDoMixamoNoQuadro()
        {
            if (EhChefe || !animador.isActiveAndEnabled) return;
            if (PernasComOMixamo(PernasNoAnimador) != _pernasAplicadas) AplicarPernasNoAnimador();
        }
    }
}
