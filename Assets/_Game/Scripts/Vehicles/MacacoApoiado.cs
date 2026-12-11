using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// O macaco apoiado embaixo do carro: um gatilho em volta dele, que passa para fora da lateral (o que a mira procura;
    /// o <see cref="Carro"/> o liga só com o macaco apoiado e o estica com ele). Desde 04/12/2026 (a etapa 2 do Docs/28), a
    /// mesma lista da roda dele (<see cref="RodaDoCarro.OpcoesDoMacaco"/>): "Levantar o carro" e "Pegar o macaco"; erguido,
    /// tirar a roda ou pôr o pneu e "Baixar o carro". Antes, o clique esquerdo subia e descia o carro, e o E só pegava o
    /// macaco de volta.
    /// </summary>
    public class MacacoApoiado : Interagivel
    {
        public Carro carro;

        string _dicaDe, _dica;

        // a primeira opção, no jeito de antes (a mira e as bolinhas só perguntam se há o que fazer)
        public override string Dica(ArmaJogador quem) => PrimeiraDaLista.Dica(this, quem, ref _dicaDe, ref _dica);

        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (!Pode(quem)) return;
            int m = carro.MacacoNaRoda;
            RodaDoCarro.OpcoesDoMacaco(quem, this, Roda(m), this, m, carro.MacacoMexendo, carro.Erguido, carro.Pneus,
                carro.Estepe >= 0 ? (carro.cacamba ? "Sem pneu nas mãos: o estepe está na caçamba" : "Sem pneu nas mãos: o estepe está no porta-malas") : "Sem pneu nas mãos", lista);   // (o pneu fica só nas mãos, 05/12/2026)
        }

        /// <summary>A principal (a primeira da lista).</summary>
        public override void Usar(ArmaJogador quem) => PrimeiraDaLista.Usar(this, quem);

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id < 0 || !Pode(quem)) return;
            RodaDoCarro.UsarNoMacaco(carro, quem, id);
        }

        // as rodas e o macaco são do carro: de longe, uma bolinha só
        public override Object Grupo => carro != null ? carro : this;

        // os gatilhos das rodas deste carro, pela roda (a bolinha de tirar a roda e de pôr o pneu fica na roda do macaco);
        // procurados uma vez só
        RodaDoCarro[] _rodas;

        RodaDoCarro Roda(int i)
        {
            if (_rodas == null)
            {
                _rodas = new RodaDoCarro[PneusDoCarro.Quantas];
                foreach (var r in carro.GetComponentsInChildren<RodaDoCarro>(true))
                    if (r.carro == carro && r.roda >= 0 && r.roda < _rodas.Length) _rodas[r.roda] = r;
            }
            return i >= 0 && i < _rodas.Length ? _rodas[i] : null;
        }

        bool Pode(ArmaJogador quem)
        {
            if (carro == null || !carro.IsSpawned || carro.MacacoNaRoda < 0 || quem == null) return false;
            var p = quem.GetComponent<PassageiroDoCarro>();
            return p == null || !p.NoCarro;
        }
    }
}
