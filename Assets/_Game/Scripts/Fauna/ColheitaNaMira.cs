using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Fauna
{
    /// <summary>
    /// Um ponto de colheita na mira (06/12/2026, Docs/31-A-Vegetacao-Nova.md, a etapa 6), no molde do <see cref="LixoNaMira"/>:
    /// o gatilho pequeno que a <see cref="ColheitaNaTela"/> põe nos pontos a até 8 m do jogador (e reaproveita). Na lista do E,
    /// uma linha só, segurando: "Colher os mirtilos" (1,5 s), "Pegar os cogumelos" (o cacho do tronco, 1,2 s) ou "Pegar o
    /// cogumelo" (o do chão e a Amanita, 0,8 s: a Amanita não se identifica, o jogador não sabe que é venenosa). Colhido, sem
    /// linha e sem bolinha (nada no arbusto pelado).
    /// <para>
    /// A chave vai no id da opção (o <see cref="OpcaoDoE.id"/>): o E guarda o id no começo do segurar e o devolve no
    /// <see cref="SeguradoOpcao"/>, então o pedido é o do ponto em que se começou, mesmo que o gatilho mude de ponto (e, se
    /// mudar, o id da linha muda e o segurar se cancela).
    /// </para>
    /// </summary>
    public sealed class ColheitaNaMira : Interagivel
    {
        /// <summary>A chave do ponto (<see cref="Mundo.ChaveDaColheita"/>).</summary>
        public uint chave;
        public TipoDeColheita tipo;
        /// <summary>Onde fica a bolinha (o meio da esfera: no cacho, fora do tronco).</summary>
        public Vector3 ancora;
        /// <summary>Preso a um ponto (o gatilho solto, guardado, não tem linha).</summary>
        public bool ligada;
        /// <summary>A esfera do gatilho (a <see cref="ColheitaNaTela"/> muda o raio a cada ponto, sem o GetComponent).</summary>
        internal SphereCollider esfera;

        bool Colhivel => ligada && !FaunaDoMundo.Colhido(chave);

        string Texto => tipo == TipoDeColheita.Mirtilo ? "Colher os mirtilos"
            : tipo == TipoDeColheita.CachoDoTronco ? "Pegar os cogumelos" : "Pegar o cogumelo";

        string TextoSegurando => tipo == TipoDeColheita.Mirtilo ? "Colhendo os mirtilos"
            : tipo == TipoDeColheita.CachoDoTronco ? "Pegando os cogumelos" : "Pegando o cogumelo";

        float Segundos => tipo == TipoDeColheita.Mirtilo ? 1.5f : tipo == TipoDeColheita.CachoDoTronco ? 1.2f : 0.8f;

        public override string Dica(ArmaJogador quem) => Colhivel ? "[Segure E] " + Texto : null;

        public override void Usar(ArmaJogador quem)
        {
            if (Colhivel) Pedir(quem, chave);
        }

        public override float Segurar(ArmaJogador quem) => Colhivel ? Segundos : 0f;

        public override string Segurando(ArmaJogador quem) => TextoSegurando;

        public override void Segurado(ArmaJogador quem)
        {
            if (Colhivel) Pedir(quem, chave);
        }

        static void Pedir(ArmaJogador quem, uint k)
        {
            if (quem == null || quem.rede == null) return;
            quem.rede.PedirColher(k);
        }

        // ------------------------------------------------------------------ a lista do E

        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (!Colhivel) return;
            lista.Add(new OpcaoDoE { texto = Texto, segurar = Segundos, dono = this, id = unchecked((int)chave) });
        }

        // (um toque não colhe: a linha é de segurar, sem o toque que usa)
        public override void UsarOpcao(ArmaJogador quem, int id) { }

        // a chave do começo do segurar (o id da opção), e não a de agora
        public override void SeguradoOpcao(ArmaJogador quem, int id) => Pedir(quem, unchecked((uint)id));

        public override string SegurandoOpcao(ArmaJogador quem, int id) => TextoSegurando;

        public override Vector3 Ancora => ancora;
    }
}
