using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F0, o projeto 5.8) A porta que não abre: um gatilho do tamanho da porta (+ 0,1 m), filho
    /// da peça (a porta em si é parede: sem vão), com uma linha na lista do E, "Trancada" (sem ação, como o "Baú revirado" do
    /// <see cref="CaixaNaMira"/>), e a dica embaixo dela ("Uma porta de aço com cadeado..."). Sem rede: o mesmo em toda máquina.
    /// Usada na sala do comando do forte (o F10a), na casa do chefe da pedreira (o F11a) e, na onda 2, na "RESTRICTED AREA", nas
    /// portas da usina e nas bocas das galerias.
    /// </summary>
    public sealed class PortaTrancadaNaMira : Interagivel
    {
        /// <summary>A linha da lista do E.</summary>
        public const string Texto = "Trancada";
        /// <summary>A dica embaixo da linha (null ou vazia: só "Trancada").</summary>
        public string dica;

        // os ids das linhas (nenhuma faz nada)
        const int LinhaDaPorta = -1, LinhaDaDica = -2;

        public override string Dica(ArmaJogador quem) => Texto;

        public override void Usar(ArmaJogador quem) { }

        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            lista.Add(new OpcaoDoE { texto = Texto, pronto = true, dono = this, id = LinhaDaPorta });
            if (!string.IsNullOrEmpty(dica)) lista.Add(new OpcaoDoE { texto = dica, pronto = true, dono = this, id = LinhaDaDica });
        }

        public override void UsarOpcao(ArmaJogador quem, int id) { }

        public override void SeguradoOpcao(ArmaJogador quem, int id) { }

        /// <summary>
        /// Põe uma porta trancada: um filho de 'pai' (a peça ou a obra; null: no mundo) no 'lugar' (o pé da porta, no meio dela) e
        /// no 'giro' (y, graus) dele, com o gatilho do 'tamanho' (largura, altura, espessura) + 0,1 m e a 'dica'. A malha e a
        /// colisão da porta são de quem chama.
        /// </summary>
        public static PortaTrancadaNaMira Por(Transform pai, Vector3 lugar, float giro, Vector3 tamanho, string dica)
        {
            var go = new GameObject("Porta trancada");
            go.transform.SetParent(pai, false);
            go.transform.SetLocalPositionAndRotation(lugar, Quaternion.Euler(0f, giro, 0f));
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, tamanho.y * 0.5f, 0f);
            col.size = tamanho + Vector3.one * 0.1f;
            var p = go.AddComponent<PortaTrancadaNaMira>();
            p.dica = dica;
            return p;
        }
    }
}
