using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// Um painel de metal no chão (09/11/2026, a sucata, 2ª leva; <see cref="PaineisDoMundo"/> põe e tira): segurar o E
    /// por <see cref="MundoDaPartida.SegundosDoPainel"/> s desmonta, com o barulho do metal (o anfitrião confere, dá a
    /// sucata e chama os zumbis de perto: <c>MundoDaPartida.Sucata.cs</c>).
    /// </summary>
    public class PainelDeSucata : Interagivel
    {
        /// <summary>O número do painel (o índice em <see cref="PaineisDeSucata.Todos"/>; os do F1, de <see cref="MundoDaPartida.PrimeiroPainelDeTeste"/> em diante).</summary>
        public int indice;
        public byte modelo;
        /// <summary>Já assentou no chão de verdade (o raio para baixo achou a colisão)?</summary>
        internal bool assentado;
        internal int tentativas;
        public bool Assentado => assentado;

        public Vector3 Meio => transform.position + transform.up * 0.06f;

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)
        // A linha de antes ("Segure [E]: desmontar o painel (vira sucata · faz barulho)") não tinha a tecla no jeito de
        // sempre: virou a opção "Segure E - Desmontar o painel (vira sucata e faz barulho)", com a barra do segurar.

        // o texto da opção (feito uma vez por modelo)
        string _texto;
        int _textoDoModelo = -1;

        string Texto
        {
            get
            {
                if (_texto == null || _textoDoModelo != modelo)
                {
                    _textoDoModelo = modelo;
                    _texto = $"Desmontar {PaineisDeSucata.NomeComArtigo(modelo)} (vira sucata e faz barulho)";
                }
                return _texto;
            }
        }

        public override string Dica(ArmaJogador quem) => PaineisDoMundo.Desmontado(indice) ? null : "[Segure E] " + Texto;

        /// <summary>Uma opção só, de segurar (o toque não faz nada); no fim, o <see cref="Segurado"/> de sempre.</summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (PaineisDoMundo.Desmontado(indice)) return;
            lista.Add(new OpcaoDoE { texto = Texto, segurar = MundoDaPartida.SegundosDoPainel, dono = this, id = 0 });
        }

        public override void Usar(ArmaJogador quem) { }

        public override float Segurar(ArmaJogador quem) => PaineisDoMundo.Desmontado(indice) ? 0f : MundoDaPartida.SegundosDoPainel;

        public override string Segurando(ArmaJogador quem) => $"Desmontando {PaineisDeSucata.NomeComArtigo(modelo)}";

        public override void Segurado(ArmaJogador quem)
        {
            // (12/11/2026) no Lakewood, a rede é a do MundoDeLakewood (MundoDeLakewood.Sucata.cs)
            if (MundoDaPartida.Instancia != null) MundoDaPartida.Instancia.PedirDesmontarPainel(indice);
            else MundoDeLakewood.Instancia?.PedirDesmontarPainel(indice);
        }
    }
}
