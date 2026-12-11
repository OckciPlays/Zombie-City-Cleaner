using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// Um item do saque num móvel de perto (o Plano_Saque.md da pasta de arte, a parte 4; <see cref="MobiliaNovaDoMundo"/>):
    /// a mira acha o colisor dele (um gatilho do tamanho do item), e o E pede ao anfitrião para pegar. O de dentro (atrás
    /// de uma porta, numa gaveta, debaixo de uma tampa) só se pega com a parte aberta. A dica tem o nome na cor da raridade.
    /// Desde 04/12/2026 (a etapa 2 do Docs/28), o de dentro traz na lista do E os outros itens da mesma parte aberta e, depois,
    /// as portas e gavetas do móvel: antes, o item ganhava da gaveta aberta na mira (<see cref="GanhaDe"/>), e para fechá-la
    /// era preciso mirar num canto vazio dela.
    /// </summary>
    public class SaqueNaMira : Interagivel
    {
        /// <summary>A chave dele na lista dos pegos (<see cref="MobiliaNovaDoMundo.ChaveDoSaque"/>).</summary>
        public ulong chave;
        /// <summary>Onde ele está: a obra, o ponto do móvel, a peça e o lugar (o anfitrião acha o item por eles).</summary>
        public ulong obra;
        public int ponto, peca, lugar;
        public Item item;
        /// <summary>O número da dica: as balas (da caixa ou do pente), a pilha; -1, nenhum.</summary>
        public int qtd = -1;
        public Raridade raridade;
        /// <summary>A parte que precisa estar aberta (null: à vista).</summary>
        public ParteQueAbre porta;
        /// <summary>O móvel e a caixa dele (nas coordenadas dele, fechado): a mira passa pela colisão dele até o item.</summary>
        public Transform movel;
        public Bounds caixaDoMovel;

        /// <summary>O id da opção de pegar (a linha do porquê de não caber é -1: não faz nada).</summary>
        public const int Pegar = 0;

        string _dica, _dicaComCor, _texto;
        bool _cabe;
        InventarioJogador _feitaPara;
        int _feitaNoQuadro = -1;

        public override string Dica(ArmaJogador quem)
        {
            if (!AindaAqui(quem)) return null;
            Refazer(quem.Inventario);
            return _dicaComCor;
        }

        public override void Usar(ArmaJogador quem) => MobiliaNovaDoMundo.Instancia?.PedirPegar(this, quem.Inventario);

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)

        /// <summary>
        /// "Pegar o item" (o nome na cor da raridade) ou o porquê de não caber; no de dentro, depois, os outros itens da mesma
        /// parte aberta e as portas e gavetas do móvel (as linhas da <see cref="ParteDoMovel"/> dona da parte, cada uma com o seu
        /// dono: "Fechar a gaveta do meio" fecha a gaveta).
        /// </summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            // (sem a linha deste, nada: a Dica também volta null, e a mira passa)
            if (!AindaAqui(quem) || !Linha(quem, lista)) return;
            if (porta == null) return;
            LinhasDaParte(porta, quem, lista, this);
            // (as linhas do móvel vêm sem os itens desta parte, que já estão aqui; e elas não voltam ao Opcoes de nenhum item)
            var dona = DonaDaParte;
            if (dona != null && dona.isActiveAndEnabled) dona.OpcoesDoMovel(quem, lista, porta);
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id == Pegar && AindaAqui(quem)) Usar(quem);
        }

        // ainda está aqui para quem mira: com a mochila, à vista (ou com a parte aberta de vez: 05/12/2026) e não pego por ninguém
        bool AindaAqui(ArmaJogador quem) =>
            quem != null && quem.Inventario != null && (porta == null || porta.AbertaDeVez) && !MobiliaNovaDoMundo.Pego(chave);

        // a linha deste item: pegar (sem a tecla) ou o porquê de não caber, que não faz nada (o id -1). Falso sem a dica
        bool Linha(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            Refazer(quem.Inventario);
            if (_texto == null) return false;
            lista.Add(new OpcaoDoE { texto = _texto, pronto = !_cabe, dono = this, id = _cabe ? Pegar : -1 });
            return true;
        }

        // a dica com o nome na cor da raridade e o texto da opção (a dica muda com a mochila: só são refeitos quando ela muda;
        // e ela é pedida uma vez por quadro, por mais que a mira, as bolinhas e a lista perguntem)
        void Refazer(InventarioJogador inventario)
        {
            if (_feitaNoQuadro == Time.frameCount && _feitaPara == inventario && _dicaComCor != null) return;
            _feitaNoQuadro = Time.frameCount;
            _feitaPara = inventario;
            var d = inventario.DicaDePegar(item, qtd);
            // (o item Nada não tem dica nem motivo: sem linha, como antes, e não o erro no IndexOf)
            if (d == null)
            {
                _dica = _dicaComCor = _texto = null;
                _cabe = false;
                return;
            }
            if (d == _dica && _dicaComCor != null) return;
            _dica = d;
            string nome = Itens.Nome(item);
            int k = d.IndexOf(nome, System.StringComparison.Ordinal);
            _dicaComCor = k < 0 ? d : d.Substring(0, k) + $"<color={CatalogoDoSaque.CorEmHex(raridade)}>{nome}</color>" + d.Substring(k + nome.Length);
            // (a dica de pegar começa com a tecla; sem ela, é o porquê: "Sem espaço na mochila para a lata de comida")
            _cabe = d.StartsWith("[E]", System.StringComparison.Ordinal);
            _texto = _cabe ? _dicaComCor.Substring(3).TrimStart() : _dicaComCor;
        }

        // a ParteDoMovel da parte que precisa estar aberta (no mesmo objeto dela: os moldes do MobiliaNovaDoMundo)
        ParteDoMovel _dona;
        bool _procurouADona;

        ParteDoMovel DonaDaParte
        {
            get
            {
                if (!_procurouADona && porta != null)
                {
                    _procurouADona = true;
                    _dona = porta.GetComponent<ParteDoMovel>();
                }
                return _dona;
            }
        }

        // ------------------------------------------------------------------ os itens de cada parte

        // os itens que estão em cada parte que abre (a gaveta, a porta do armário), sem procurar na cena: entram quando
        // aparecem e saem quando somem (pegos, o MobiliaNovaDoMundo os desliga; com o móvel que saiu, são apagados)
        static readonly Dictionary<ParteQueAbre, List<SaqueNaMira>> _naParte = new Dictionary<ParteQueAbre, List<SaqueNaMira>>();
        ParteQueAbre _registradoEm;

        // o Play sem recarregar o domínio guardaria a lista do Play de antes
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() => _naParte.Clear();

        // os campos vêm depois do AddComponent (MobiliaNovaDoMundo.PorOSaque): no OnEnable de lá, a parte ainda é null, e o
        // Start já a tem
        void OnEnable() => Registrar();

        void Start() => Registrar();

        void OnDisable() => Tirar();

        void Registrar()
        {
            if (porta == _registradoEm) return;
            Tirar();
            if (porta == null) return;
            if (!_naParte.TryGetValue(porta, out var itens)) _naParte[porta] = itens = new List<SaqueNaMira>();
            // na ordem dos lugares (a lista do E não muda com a ordem em que eles entraram)
            int k = itens.Count;
            while (k > 0 && (itens[k - 1] == null || itens[k - 1].lugar > lugar)) k--;
            itens.Insert(k, this);
            _registradoEm = porta;
        }

        void Tirar()
        {
            if (ReferenceEquals(_registradoEm, null)) return;
            if (_naParte.TryGetValue(_registradoEm, out var itens))
            {
                itens.Remove(this);
                if (itens.Count == 0) _naParte.Remove(_registradoEm);
            }
            _registradoEm = null;
        }

        /// <summary>
        /// As linhas de pegar dos itens que ainda estão na parte (só aberta), menos 'menos' (null: todos), cada uma com o item
        /// como dono ("Pegar a lata de comida", ou o porquê de não caber). A <see cref="ParteDoMovel"/> põe as da parte aberta
        /// logo depois dela. Não chama o Opcoes de ninguém.
        /// </summary>
        internal static void LinhasDaParte(ParteQueAbre parte, ArmaJogador quem, List<OpcaoDoE> lista, SaqueNaMira menos)
        {
            if (parte == null || !parte.Aberta || !_naParte.TryGetValue(parte, out var itens)) return;
            for (int i = 0; i < itens.Count; i++)
            {
                var s = itens[i];
                if (s == null || s == menos || !s.isActiveAndEnabled || !s.AindaAqui(quem)) continue;
                s.Linha(quem, lista);
            }
        }

        // ------------------------------------------------------------------ a mira

        // (04/12/2026, a etapa 2 do Docs/28) o de dentro do móvel só pela mira (a gaveta aberta tem vários); o de cima, à vista,
        // também por perto. Uma bolinha só por móvel
        public override bool PorPerto => porta == null;
        public override Object Grupo => movel != null ? movel : this;
        // o item dentro da gaveta ou da porta é do compartimento dela (a escolha da roda fica, mirando de um para o outro)
        public override Object CompartimentoDoE => porta != null ? porta : Grupo;

        // a caixa de colisão do móvel (na obra), a parte aberta dele e o gatilho de dormir da cama (08/11/2026) não tapam o item
        public override bool GanhaDe(Vector3 ponto, Interagivel antes)
        {
            if (movel == null) return false;
            if (antes != null) return (antes is ParteDoMovel || antes is Salvar.CamaDeDormir) && antes.transform.IsChildOf(movel);
            var b = caixaDoMovel;
            b.Expand(0.06f);
            return b.Contains(movel.InverseTransformPoint(ponto));
        }
    }
}
