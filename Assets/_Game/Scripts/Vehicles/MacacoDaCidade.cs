using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// O macaco apoiado embaixo de um carro da cidade: o gatilho dele (o <see cref="CapoDaCidade"/> o liga só com o
    /// macaco apoiado e o estica com ele). Como na perua (<see cref="MacacoApoiado"/>), desde 04/12/2026 (a etapa 2 do
    /// Docs/28), a mesma lista da roda dele (<see cref="RodaDaCidade.OpcoesDoMacaco"/>): "Levantar o carro" e "Pegar o
    /// macaco"; erguido, tirar a roda ou pôr o pneu e "Baixar o carro". Antes, o clique esquerdo subia e descia o carro, e o
    /// E só pegava o macaco de volta.
    /// O mundo gerado usa o mesmo (os carros com o kit).
    /// </summary>
    public class MacacoDaCidade : Interagivel
    {
        public CapoDaCidade capo;

        string _dicaDe, _dica;

        // a primeira opção, no jeito de antes (a mira e as bolinhas só perguntam se há o que fazer)
        public override string Dica(ArmaJogador quem) => PrimeiraDaLista.Dica(this, quem, ref _dicaDe, ref _dica);

        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            string ocupado = capo != null && capo.pecas != null ? capo.pecas.Ocupado(capo.indice) : null;
            if (ocupado != null)
            {
                // o carro quebrado com os donos ali
                lista.Add(new OpcaoDoE { texto = ocupado, pronto = true, dono = this, id = -1 });
                return;
            }
            if (!Pode(quem)) return;
            RodaDaCidade.OpcoesDoMacaco(capo, quem, this, Roda(capo.MacacoNaRoda), this, lista);
        }

        /// <summary>A principal (a primeira da lista).</summary>
        public override void Usar(ArmaJogador quem) => PrimeiraDaLista.Usar(this, quem);

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id < 0 || !Pode(quem)) return;
            RodaDaCidade.UsarNoMacaco(capo, quem, id);
        }

        // as rodas, o macaco e o capô são do mesmo carro: de longe, uma bolinha só
        public override Object Grupo => capo != null ? capo : this;

        // os gatilhos das rodas deste carro, pela roda (a bolinha de tirar a roda e de pôr o pneu fica na roda do macaco);
        // procurados uma vez só, no carro da cidade (onde a montagem os põe)
        RodaDaCidade[] _rodas;

        RodaDaCidade Roda(int i)
        {
            if (_rodas == null)
            {
                _rodas = new RodaDaCidade[PneusDoCarro.Quantas];
                foreach (var r in capo.Carro.GetComponentsInChildren<RodaDaCidade>(true))
                    if (r.capo == capo && r.roda >= 0 && r.roda < _rodas.Length) _rodas[r.roda] = r;
            }
            return i >= 0 && i < _rodas.Length ? _rodas[i] : null;
        }

        bool Pode(ArmaJogador quem)
        {
            if (capo == null || capo.pecas == null || !capo.pecas.IsSpawned || capo.MacacoNaRoda < 0 || quem == null) return false;
            if (capo.pecas.Ocupado(capo.indice) != null) return false;
            var p = quem.GetComponent<PassageiroDoCarro>();
            return p == null || !p.NoCarro;
        }
    }
}
