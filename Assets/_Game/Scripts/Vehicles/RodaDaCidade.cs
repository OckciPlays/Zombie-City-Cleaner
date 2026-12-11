using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// A roda de um carro da cidade: um gatilho do lado de fora dela (para fora da caixa de colisão do carro), o que a
    /// mira procura. Como na perua (<see cref="RodaDoCarro"/>): com o macaco na mochila, E apoia o macaco ao lado da
    /// roda; apoiado, a roda dele e o próprio macaco (<see cref="MacacoDaCidade"/>) mostram a mesma lista ("Levantar o
    /// carro" e "Pegar o macaco"; erguido, "Tirar a roda", que vai para a mochila ou para as mãos com o estado do pneu, ou
    /// "Pôr o pneu" na roda vazia, e "Baixar o carro"). Desde 04/12/2026 (a etapa 2 do Docs/28), tudo pelo E: antes, subir
    /// e descer aquele canto era no clique esquerdo.
    /// O que muda fica no <see cref="PecasDosCarros"/>, pelo carro (<see cref="CapoDaCidade"/>).
    /// </summary>
    public class RodaDaCidade : Interagivel
    {
        public CapoDaCidade capo;
        [Tooltip("A roda deste gatilho: 0 dianteira esquerda, 1 dianteira direita, 2 e 3 atrás.")]
        public int roda;

        FonteDasPecas Pecas => capo != null ? capo.pecas : null;

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)
        // (os ids são os da perua: RodaDoCarro.ApoiarOMacaco, LevantarOuBaixar, ARoda e PegarOMacaco)

        string _dicaDe, _dica;

        // a primeira opção, no jeito de antes (a mira e as bolinhas só perguntam se há o que fazer)
        public override string Dica(ArmaJogador quem) => PrimeiraDaLista.Dica(this, quem, ref _dicaDe, ref _dica);

        /// <summary>
        /// O carro quebrado com os donos ali: o porquê. Sem o macaco apoiado: "Apoiar o macaco" (com ele na mochila) ou o
        /// porquê. Apoiado, só a roda dele tem o E: a lista do macaco (<see cref="RodaDoCarro.OpcoesDoMacaco"/>).
        /// </summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            string ocupado = capo != null && Pecas != null ? Pecas.Ocupado(capo.indice) : null;
            if (ocupado != null)
            {
                lista.Add(Porque(ocupado));   // o carro quebrado com os donos ali
                return;
            }
            if (!Pode(quem)) return;
            int m = capo.MacacoNaRoda;
            if (m >= 0)
            {
                if (capo.NaRodaDoMacaco(roda)) OpcoesDoMacaco(capo, quem, this, this, Macaco, lista);
                return;
            }
            if (!PortaMalasDoCarro.Achar(quem.Inventario, Item.Macaco, out _))
            {
                if (capo.Pneus.Tem(roda)) lista.Add(Porque("Para tirar a roda, você precisa de um macaco"));
                return;
            }
            lista.Add(new OpcaoDoE { texto = "Apoiar o macaco", dono = this, id = RodaDoCarro.ApoiarOMacaco });
        }

        OpcaoDoE Porque(string texto) => new OpcaoDoE { texto = texto, pronto = true, dono = this, id = -1 };

        /// <summary>A principal (a primeira da lista), como o E de antes.</summary>
        public override void Usar(ArmaJogador quem) => PrimeiraDaLista.Usar(this, quem);

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id < 0 || !Pode(quem)) return;
            if (id == RodaDoCarro.ApoiarOMacaco)
            {
                if (capo.MacacoNaRoda < 0 && PortaMalasDoCarro.Achar(quem.Inventario, Item.Macaco, out _)) Pecas.PedirApoiarMacaco(capo.indice, roda);
                return;
            }
            if (capo.NaRodaDoMacaco(roda)) UsarNoMacaco(capo, quem, id);
        }

        /// <summary>As opções do macaco apoiado no carro da cidade (as mesmas da perua, sem o estepe).</summary>
        internal static void OpcoesDoMacaco(CapoDaCidade capo, ArmaJogador quem, Interagivel dono, Component naRoda, Component noMacaco,
                                            List<OpcaoDoE> lista) =>
            RodaDoCarro.OpcoesDoMacaco(quem, dono, naRoda, noMacaco, capo.MacacoNaRoda, capo.MacacoMexendo, capo.Erguido, capo.Pneus,
                "Sem pneu nas mãos", lista);   // (o pneu fica só nas mãos, 05/12/2026)

        /// <summary>
        /// O E numa opção do macaco apoiado (na roda dele ou no próprio macaco): cada toque faz o que um clique ou um E fazia
        /// (subir ou descer aquele canto, pegar o macaco, tirar a roda ou pôr o pneu). O anfitrião confere tudo de novo.
        /// </summary>
        internal static void UsarNoMacaco(CapoDaCidade capo, ArmaJogador quem, int id)
        {
            var pecas = capo.pecas;
            int m = capo.MacacoNaRoda;
            if (pecas == null || m < 0 || capo.MacacoMexendo) return;
            switch (id)
            {
                case RodaDoCarro.LevantarOuBaixar:
                    pecas.PedirErguer(capo.indice, !capo.Erguido);
                    break;
                case RodaDoCarro.PegarOMacaco:
                    if (!capo.Erguido) pecas.PedirTirarMacaco(capo.indice);
                    break;
                case RodaDoCarro.ARoda:
                    var inv = quem.Inventario;
                    if (!capo.Erguido || inv == null) break;
                    if (capo.Pneus.Tem(m)) pecas.PedirTirarRoda(capo.indice, m);
                    else if (PortaMalasDoCarro.AcharPneu(inv, out _, out ushort pneu)) pecas.PedirPorRoda(capo.indice, m, pneu);
                    break;
            }
        }

        // o gatilho do macaco apoiado deste carro (a bolinha de levantar, baixar e pegar o macaco fica nele)
        MacacoDaCidade _macaco;
        bool _procurouOMacaco;

        MacacoDaCidade Macaco
        {
            get
            {
                if (!_procurouOMacaco && capo != null)
                {
                    _procurouOMacaco = true;
                    if (capo.macaco != null) _macaco = capo.macaco.GetComponent<MacacoDaCidade>();
                }
                return _macaco;
            }
        }

        // as rodas, o macaco e o capô são do mesmo carro: de longe, uma bolinha só
        public override Object Grupo => capo != null ? capo : this;

        bool Pode(ArmaJogador quem)
        {
            if (capo == null || Pecas == null || !Pecas.IsSpawned || quem == null || quem.Inventario == null) return false;
            if (Pecas.Ocupado(capo.indice) != null) return false;
            var p = quem.GetComponent<PassageiroDoCarro>();
            return p == null || !p.NoCarro;
        }
    }
}
