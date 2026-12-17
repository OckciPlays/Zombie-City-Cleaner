using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// O E no casco do caiaque (06/11/2026): entra no lugar livre (o de remar primeiro; o da frente, para pescar). Sentado,
    /// o E sai (<see cref="PassageiroDoCaiaque"/>), e o casco não oferece nada.
    /// Desde 04/12/2026 (a etapa 2 do Docs/28), o casco e a escotilha de trás (<see cref="CompartimentoDoCaiaque"/>) mostram a
    /// mesma lista: "Entrar no caiaque" e, embaixo, "Abrir o compartimento"; a escolha começa na parte da mira (pela
    /// proximidade, quase sempre o casco, que é maior: antes, a escotilha só vinha mirando nela).
    /// </summary>
    public class PortaDoCaiaque : Interagivel
    {
        public Caiaque caiaque;

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)

        public const int Entrar = 0;

        string _dicaDe, _dica;

        // a primeira opção, no jeito de antes (a mira e as bolinhas só perguntam se há o que fazer)
        public override string Dica(ArmaJogador quem) => PrimeiraDaLista.Dica(this, quem, ref _dicaDe, ref _dica);

        /// <summary>Entrar no lugar livre (ou o porquê: cheio) e o compartimento de trás.</summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            MinhaOpcao(quem, lista);
            var c = Compartimento;
            if (c != null) c.MinhaOpcao(quem, lista);
        }

        /// <summary>A opção do casco (a de antes): entrar no lugar livre, ou o porquê.</summary>
        internal void MinhaOpcao(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (caiaque == null || !caiaque.IsSpawned) return;
            var p = quem.GetComponent<PassageiroDoCaiaque>();
            if (p != null && p.NoCaiaque) return;
            int l = caiaque.LugarLivre();
            // (05/12/2026, Docs/29) com o pneu nas mãos, não entra (o Caiaque já recusava, sem dizer por quê)
            if (quem.Inventario != null && quem.Inventario.MaosCheias)
                lista.Add(new OpcaoDoE
                {
                    // (a segunda revisão de 05/12/2026) nadando, o G não larga: o porquê é sair da água
                    texto = quem.movimento != null && quem.movimento.Nadando ? $"Saia da água para largar {quem.Inventario.OQueCarrega} (G)" : $"Largue {quem.Inventario.OQueCarrega} (G) para entrar no caiaque",
                    pronto = true, dono = this, id = -1,
                });
            else if (l < 0) lista.Add(new OpcaoDoE { texto = "O caiaque está cheio", pronto = true, dono = this, id = -1 });
            else lista.Add(new OpcaoDoE { texto = l == 0 ? "Entrar no caiaque (atrás: remar)" : "Entrar no caiaque (na frente: pescar)", dono = this, id = Entrar });
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id == Entrar) Usar(quem);
        }

        public override void Usar(ArmaJogador quem)
        {
            if (caiaque == null) return;
            var p = quem.GetComponent<PassageiroDoCaiaque>();
            if (p != null && p.NoCaiaque) return;
            int l = caiaque.LugarLivre();
            if (l >= 0) caiaque.PedirEntrar(l);
        }

        // o casco e a escotilha são do caiaque: de longe, uma bolinha só
        public override Object Grupo => caiaque != null ? caiaque : this;

        // a escotilha deste caiaque (o Caiaque a põe no Awake), procurada uma vez só
        CompartimentoDoCaiaque _compartimento;
        bool _procurou;

        CompartimentoDoCaiaque Compartimento
        {
            get
            {
                if (!_procurou && caiaque != null)
                {
                    _procurou = true;
                    _compartimento = caiaque.GetComponentInChildren<CompartimentoDoCaiaque>(true);
                }
                return _compartimento;
            }
        }
    }
}
