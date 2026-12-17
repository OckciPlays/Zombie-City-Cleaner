using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (12-13/12/2026, a Parte C, lote 3, onda 2: o F13, o projeto 12.2) O console do meio da sala de controle da usina: um gatilho
    /// do tamanho dele com uma linha na lista do E, "Sem ninguém para operar isto." (sem ação: o operador é da Parte D). Sem rede.
    /// </summary>
    public sealed class PainelDaUsina : Interagivel
    {
        /// <summary>A linha da lista do E.</summary>
        public const string Texto = "Sem ninguém para operar isto.";
        const int Linha = -1;

        /// <summary>Põe o painel: um filho de 'pai' (a peça da sala) com o gatilho na caixa 'caixa' (o meio dela, no quadro da peça).</summary>
        public static PainelDaUsina Por(Transform pai, AberturaDoKit caixa)
        {
            var go = new GameObject("Painel da sala de controle");
            go.transform.SetParent(pai, false);
            go.transform.SetLocalPositionAndRotation(caixa.Meio, Quaternion.Euler(0f, caixa.Giro, 0f));
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = caixa.Tamanho + Vector3.one * 0.1f;
            return go.AddComponent<PainelDaUsina>();
        }

        public override string Dica(ArmaJogador quem) => Texto;

        public override void Usar(ArmaJogador quem) { }

        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista) =>
            lista.Add(new OpcaoDoE { texto = Texto, pronto = true, dono = this, id = Linha });

        public override void UsarOpcao(ArmaJogador quem, int id) { }

        public override void SeguradoOpcao(ArmaJogador quem, int id) { }
    }
}
