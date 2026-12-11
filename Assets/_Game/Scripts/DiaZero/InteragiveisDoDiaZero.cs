using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.DiaZero
{
    /// <summary>Uma fileira de produtos na prateleira (o Dia 0): E põe um no carrinho.</summary>
    public class ProdutoNaPrateleira : Interagivel
    {
        public LojaDoDiaZero loja;
        public int indice;

        public override string Dica(ArmaJogador quem)
        {
            if (loja == null || !DiaZeroDaPartida.NoDia) return null;
            var p = PrecosDoDiaZero.DaLoja(loja.Tipo, indice);
            // (04/12/2026, a etapa 2 do Docs/28) o preço entre parênteses, e não depois de um "·": a linha vai inteira para a
            // lista do E ("E - Pôr no carrinho: Arroz ($ 5)")
            return p.HasValue ? $"[E] Pôr no carrinho: {p.Value.Nome} ({PrecosDoDiaZero.Dinheiro(p.Value.preco)})" : null;
        }

        public override void Usar(ArmaJogador quem) => Carrinho.Por(loja, indice);

        // (05/12/2026, a revisão da etapa 2 do Docs/28) as fileiras de um móvel são como as gavetas: uma bolinha só por
        // prateleira (o 'movel', o primeiro produto dela, posto pela loja), e vale a fileira da mira (pela proximidade, ganhava
        // sempre a da altura do peito)
        public Object movel;
        public override bool PorPerto => false;
        public override Object Grupo => movel != null ? movel : this;
        public override Object CompartimentoDoE => this;

        // (05/12/2026, a revisão) a caixa sólida do próprio móvel cobre algumas fileiras (a geladeira e a vitrine da lanchonete
        // da Woodcreek, mais fundas; a mesa das mochilas da loja de roupas): a mira que bate nela bem junto do gatilho do
        // produto vale o produto. Sem a proximidade, 5 dos 9 produtos da lanchonete ficavam sem jeito de pegar
        public override bool GanhaDe(Vector3 ponto, Interagivel antes) => antes == null && JuntoDoGatilho(this, ponto, transform.forward);

        /// <summary>
        /// O ponto a até 30 cm do gatilho e não atrás dele (a 'frente' da fileira, para quem compra; zero: sem esse lado).
        /// (05/12/2026, a segunda revisão) medido na caixa girada do gatilho, não na caixa do mundo: as lojas da Woodcreek ficam
        /// de 7 a 13° fora do eixo, e a caixa do mundo de uma fileira comprida crescia até 27 cm. Mirando a divisória da gôndola,
        /// ia para o carrinho o produto do outro corredor, e de fora, colado na parede, o da prateleira do lado de dentro: o
        /// ponto atrás da fileira (do outro lado da gôndola ou da parede) não vale mais.
        /// </summary>
        internal static bool JuntoDoGatilho(Component c, Vector3 ponto, Vector3 frente)
        {
            var col = c.GetComponent<Collider>();
            if (col == null || !col.enabled) return false;
            var perto = PontoMaisPerto(col, ponto);
            var dela = ponto - perto;
            if (dela.sqrMagnitude >= 0.3f * 0.3f) return false;
            return frente == Vector3.zero || Vector3.Dot(dela, frente.normalized) > -0.02f;
        }

        // o ponto do colisor mais perto de 'ponto' (a caixa na posição e no giro dela; a malha côncava, que o PhysX não mede,
        // pela caixa do mundo)
        static Vector3 PontoMaisPerto(Collider col, Vector3 ponto)
        {
            if (col is BoxCollider b)
            {
                var t = b.transform;
                var q = t.InverseTransformPoint(ponto) - b.center;
                var h = b.size * 0.5f;
                return t.TransformPoint(b.center + new Vector3(Mathf.Clamp(q.x, -h.x, h.x), Mathf.Clamp(q.y, -h.y, h.y), Mathf.Clamp(q.z, -h.z, h.z)));
            }
            if (col is MeshCollider m && !m.convex) return col.bounds.ClosestPoint(ponto);
            return col.ClosestPoint(ponto);
        }
    }

    /// <summary>Uma roupa na loja de roupas (o Dia 0): E prova (ou tira); paga no caixa.</summary>
    public class RoupaNaLoja : Interagivel
    {
        public LojaDoDiaZero loja;
        public int lugar;
        public byte valor;

        string Peca => AparenciaDoJogador.LugaresDaLoja[lugar].pecas[valor - 1];

        public override string Dica(ArmaJogador quem)
        {
            if (loja == null || !DiaZeroDaPartida.NoDia || JogadorRede.Local == null) return null;
            bool vestida = JogadorRede.Local.Aparencia.Value.DaLoja(lugar) == valor;
            string nome = Carrinho.Nome(Peca);
            // (04/12/2026, a etapa 2 do Docs/28) o preço entre parênteses, como no produto da prateleira
            return vestida ? $"[E] Tirar {nome}" : $"[E] Provar {nome} ({PrecosDoDiaZero.Dinheiro(PrecosDoDiaZero.PrecoDaRoupa(Peca))})";
        }

        public override void Usar(ArmaJogador quem) => Carrinho.Provar(loja, lugar, valor);

        // (05/12/2026) como o produto da prateleira: uma bolinha por móvel, vale a roupa da mira, e a caixa sólida do móvel
        // junto dela não tapa
        public Object movel;
        // a fileira em que ela está (o +z dela é a frente, para quem compra; a roupa vem do prefab, virada como ele)
        public Transform fileira;
        public override bool PorPerto => false;
        public override Object Grupo => movel != null ? movel : this;
        public override Object CompartimentoDoE => this;
        public override bool GanhaDe(Vector3 ponto, Interagivel antes)
            => antes == null && ProdutoNaPrateleira.JuntoDoGatilho(this, ponto, fileira != null ? fileira.forward : Vector3.zero);
    }

    /// <summary>O caixa de uma loja (o Dia 0): E abre a tela do caixa (o carrinho, o total e o pagar).</summary>
    public class CaixaDaLoja : Interagivel
    {
        public LojaDoDiaZero loja;

        public override string Dica(ArmaJogador quem)
        {
            if (loja == null || !DiaZeroDaPartida.NoDia) return null;
            // (04/12/2026, a etapa 2 do Docs/28) sem os "·": o porquê sozinho (sem a tecla, a lista do E mostra como está) e o
            // total entre parênteses
            if (Carrinho.Loja != loja || Carrinho.Quantos == 0) return "O carrinho está vazio: pegue os produtos nas prateleiras";
            return $"[E] Passar no caixa ({Carrinho.Quantos} {(Carrinho.Quantos == 1 ? "item" : "itens")}, {PrecosDoDiaZero.Dinheiro(Carrinho.Total)})";
        }

        public override void Usar(ArmaJogador quem)
        {
            if (Carrinho.Loja == loja && Carrinho.Quantos > 0) TelaDoCaixa.Abrir(loja);
        }
    }

    /// <summary>
    /// A TV da sala (o lobby do Dia 0): na casa, E liga o jornal para todos; com a rua liberada, E mostra o jornal de novo,
    /// só para quem apertou.
    /// </summary>
    public class TelevisaoDoDiaZero : Interagivel
    {
        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)
        // A linha de antes juntava a ação e o aviso ("[E] Ligar a TV · o jornal começa para todos (2 jogadores na casa)"):
        // agora, "Ligar a TV" e, embaixo, o aviso (que não faz nada).

        const int LigarOuReprisar = 0, Aviso = -1;

        static readonly List<OpcaoDoE> _paraADica = new List<OpcaoDoE>();

        // o aviso de quantos estão na casa (refeito só quando o número muda)
        int _avisoDe = -1;
        string _aviso;

        // a primeira opção, no jeito de antes (a mira e as bolinhas só perguntam se há o que fazer)
        public override string Dica(ArmaJogador quem)
        {
            _paraADica.Clear();
            Opcoes(quem, _paraADica);
            if (_paraADica.Count == 0) return null;
            var o = _paraADica[0];
            return o.pronto ? o.texto : "[E] " + o.texto;
        }

        /// <summary>Na casa: "Ligar a TV" e o aviso de que o jornal começa para todos. Na rua: "Ver o jornal de novo (só você)".</summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            var dia = DiaZeroDaPartida.Instancia;
            if (!DiaZeroDaPartida.NoDia || dia == null || IntroDoDiaZero.Tocando) return;
            switch (dia.Fase)
            {
                case FaseDoDia.Casa:
                    int n = 0;
                    foreach (var j in JogadorRede.Todos) if (j != null) n++;
                    if (n != _avisoDe)
                    {
                        _avisoDe = n;
                        _aviso = $"O jornal começa para todos ({n} {(n == 1 ? "jogador" : "jogadores")} na casa)";
                    }
                    lista.Add(new OpcaoDoE { texto = "Ligar a TV", dono = this, id = LigarOuReprisar });
                    lista.Add(new OpcaoDoE { texto = _aviso, pronto = true, dono = this, id = Aviso });
                    break;
                case FaseDoDia.Rua:
                    lista.Add(new OpcaoDoE { texto = "Ver o jornal de novo (só você)", dono = this, id = LigarOuReprisar });
                    break;
            }
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id == LigarOuReprisar) Usar(quem);
        }

        public override void Usar(ArmaJogador quem)
        {
            var dia = DiaZeroDaPartida.Instancia;
            if (dia == null) return;
            if (dia.Fase == FaseDoDia.Casa) dia.LigarATv();
            else if (dia.Fase == FaseDoDia.Rua) IntroDoDiaZero.Instancia?.Reprisar();
        }
    }

    /// <summary>
    /// As chaves da casa da família na Woodcreek (22/11/2026, o Dia 0 no Lakewood): o gancho ao lado da porta da frente, por
    /// dentro. Com a rua liberada, E duas vezes tranca a casa e acaba o dia para todos: por enquanto, o jogo pula para os 5
    /// anos depois, no bunker da comunidade (a quarentena, o colapso e a fuga são as próximas etapas do Docs/23). As compras
    /// já estão na caçamba da caminhonete: quem está fora de casa vai junto, sem perder nada.
    /// </summary>
    public class ChavesDaCasa : Interagivel
    {
        float _confirmarAte;

        /// <summary>O gancho com as chaves no objeto 'go' (encostado na parede, a frente para o +z dele) e a caixa da mira.</summary>
        public static void Montar(GameObject go, Material material)
        {
            var obra = new Obra(4243, Medidas.DoJogo);
            // a plaquinha de madeira, os três ganchos e as chaves penduradas (o chaveiro vermelho é o da caminhonete)
            obra.Caixa(new Vector3(0f, 0f, 0.01f), new Vector3(0.34f, 0.16f, 0.02f), "Madeira");
            for (int i = 0; i < 3; i++)
            {
                float x = -0.1f + i * 0.1f;
                obra.Caixa(new Vector3(x, 0.01f, 0.035f), new Vector3(0.012f, 0.012f, 0.03f), "Grade");
                if (i == 1) continue;
                obra.Caixa(new Vector3(x, -0.04f, 0.05f), new Vector3(0.022f, 0.06f, 0.006f), "Metal");
                obra.Caixa(new Vector3(x, -0.085f, 0.05f), new Vector3(0.035f, 0.03f, 0.012f), i == 0 ? "PlacaVermelha" : "PlacaAmarela");
            }
            var malha = obra.vis.ParaMesh("Chaves da casa");
            malha.hideFlags = HideFlags.DontSave;
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            MalhaDeObra.Devolver(obra.vis);
            MalhaDeObra.Devolver(obra.col);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, -0.02f, 0.12f);
            col.size = new Vector3(0.5f, 0.4f, 0.24f);
            go.AddComponent<ChavesDaCasa>();
        }

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)
        // A linha de antes juntava a ação e quem ainda está na rua ("[E] Trancar a casa e acabar o Dia 0 · ainda na rua: Ana"):
        // agora, a ação e, embaixo, quem está na rua (que não faz nada). O segundo E (o "De novo") é a mesma opção, e a escolha
        // continua nela.

        const int Trancar = 0, Aviso = -1;

        static readonly List<OpcaoDoE> _paraADica = new List<OpcaoDoE>();

        // os textos com os nomes de quem está na rua (refeitos só quando eles mudam)
        string _foraFeito, _deNovo, _aviso;

        // a primeira opção, no jeito de antes (a mira e as bolinhas só perguntam se há o que fazer)
        public override string Dica(ArmaJogador quem)
        {
            _paraADica.Clear();
            Opcoes(quem, _paraADica);
            if (_paraADica.Count == 0) return null;
            var o = _paraADica[0];
            return o.pronto ? o.texto : "[E] " + o.texto;
        }

        /// <summary>"Trancar a casa e acabar o Dia 0" (no segundo E, o "De novo") e, embaixo, quem ainda está na rua.</summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            // com a rua liberada (no lobby, todos ficam na casa até ver o jornal)
            if (!DiaZeroDaPartida.NoDia || DiaZeroDaPartida.Instancia.Fase != FaseDoDia.Rua) return;
            string fora = DiaZeroDaPartida.QuemEstaFora();
            if (_deNovo == null || fora != _foraFeito)
            {
                _foraFeito = fora;
                string nomes = NomesDeQuemEstaFora.ComE(fora, out bool varios);
                bool ninguem = string.IsNullOrEmpty(nomes);
                _deNovo = ninguem
                    ? "De novo: trancar a casa (o Dia 0 acaba para todos)"
                    : $"De novo: trancar mesmo assim ({nomes} ainda na rua: {(varios ? "vêm" : "vem")} junto)";
                _aviso = ninguem ? null : "Ainda na rua: " + nomes;
            }
            if (Time.time < _confirmarAte)
            {
                lista.Add(new OpcaoDoE { texto = _deNovo, dono = this, id = Trancar });
                return;
            }
            lista.Add(new OpcaoDoE { texto = "Trancar a casa e acabar o Dia 0", dono = this, id = Trancar });
            if (_aviso != null) lista.Add(new OpcaoDoE { texto = _aviso, pronto = true, dono = this, id = Aviso });
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id == Trancar) Usar(quem);
        }

        public override void Usar(ArmaJogador quem)
        {
            if (Time.time < _confirmarAte)
            {
                _confirmarAte = 0f;
                DiaZeroDaPartida.Instancia?.PedirFecharAPorta();
                return;
            }
            _confirmarAte = Time.time + 4f;
        }
    }

    /// <summary>
    /// A porta do abrigo na nossa casa (o Dia 0, a pedido: "uma porta na nossa casa que conseguimos abrir para passar o
    /// dia"; o bunker de verdade é do Gustavo). E duas vezes fecha a porta: o dia acaba para todos, e o jogo pula 5 anos.
    /// Quem estiver fora de casa perde as compras (a pedido).
    /// </summary>
    public class PortaDoAbrigo : Interagivel
    {
        float _confirmarAte;

        /// <summary>A porta de aço no objeto 'go' (a frente para o +z dele, encostada na parede): o batente, a folha e a placa.</summary>
        public static void Montar(GameObject go, Material material)
        {
            var obra = new Obra(4242, Medidas.DoJogo);
            const float L = 1.0f, A = 2.1f;
            obra.Caixa(new Vector3(0f, A / 2, 0.03f), new Vector3(L + 0.16f, A + 0.08f, 0.06f), "Concreto");
            obra.Caixa(new Vector3(0f, A / 2 - 0.02f, 0.07f), new Vector3(L, A - 0.04f, 0.05f), "Metal");
            // os reforços e a maçaneta de alavanca
            for (int i = 0; i < 3; i++) obra.Caixa(new Vector3(0f, 0.35f + i * 0.7f, 0.1f), new Vector3(L - 0.1f, 0.06f, 0.02f), "Grade");
            obra.Caixa(new Vector3(L * 0.36f, 1.05f, 0.13f), new Vector3(0.05f, 0.05f, 0.06f), "Grade");
            obra.Caixa(new Vector3(L * 0.28f, 1.05f, 0.16f), new Vector3(0.2f, 0.035f, 0.035f), "Grade");
            // a placa amarela em cima
            obra.Caixa(new Vector3(0f, A + 0.18f, 0.06f), new Vector3(0.6f, 0.2f, 0.02f), "PlacaAmarela");
            var malha = obra.vis.ParaMesh("Porta do abrigo");
            malha.hideFlags = HideFlags.DontSave;
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            MalhaDeObra.Devolver(obra.vis);
            MalhaDeObra.Devolver(obra.col);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, A / 2, 0.08f);
            col.size = new Vector3(L, A, 0.12f);
            go.AddComponent<PortaDoAbrigo>();
        }

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)
        // Como nas chaves da casa: a ação ("Fechar a porta do abrigo e passar o dia") e, embaixo, quem ainda está fora de casa
        // (que não faz nada), em vez dos dois numa linha com um "·". O segundo E (o "De novo") é a mesma opção.

        const int Fechar = 0, Aviso = -1;

        static readonly List<OpcaoDoE> _paraADica = new List<OpcaoDoE>();

        // os textos com os nomes de quem está fora (refeitos só quando eles mudam)
        string _foraFeito, _deNovo, _aviso;

        // a primeira opção, no jeito de antes (a mira e as bolinhas só perguntam se há o que fazer)
        public override string Dica(ArmaJogador quem)
        {
            _paraADica.Clear();
            Opcoes(quem, _paraADica);
            if (_paraADica.Count == 0) return null;
            var o = _paraADica[0];
            return o.pronto ? o.texto : "[E] " + o.texto;
        }

        /// <summary>"Fechar a porta do abrigo e passar o dia" (no segundo E, o "De novo") e, embaixo, quem ainda está fora.</summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            // a porta só abre com a rua liberada (no lobby, todos ficam na casa até ver o jornal)
            if (!DiaZeroDaPartida.NoDia || DiaZeroDaPartida.Instancia.Fase != FaseDoDia.Rua) return;
            string fora = DiaZeroDaPartida.QuemEstaFora();
            if (_deNovo == null || fora != _foraFeito)
            {
                _foraFeito = fora;
                string nomes = NomesDeQuemEstaFora.ComE(fora, out bool varios);
                bool ninguem = string.IsNullOrEmpty(nomes);
                _deNovo = ninguem
                    ? "De novo: fechar a porta (o dia acaba para todos)"
                    : $"De novo: fechar mesmo assim ({nomes} fora de casa: {(varios ? "as compras deles ficam" : "as compras ficam")} para trás)";
                _aviso = ninguem ? null : "Ainda fora de casa: " + nomes;
            }
            if (Time.time < _confirmarAte)
            {
                lista.Add(new OpcaoDoE { texto = _deNovo, dono = this, id = Fechar });
                return;
            }
            lista.Add(new OpcaoDoE { texto = "Fechar a porta do abrigo e passar o dia", dono = this, id = Fechar });
            if (_aviso != null) lista.Add(new OpcaoDoE { texto = _aviso, pronto = true, dono = this, id = Aviso });
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id == Fechar) Usar(quem);
        }

        public override void Usar(ArmaJogador quem)
        {
            if (Time.time < _confirmarAte)
            {
                _confirmarAte = 0f;
                DiaZeroDaPartida.Instancia?.PedirFecharAPorta();
                return;
            }
            _confirmarAte = Time.time + 4f;
        }
    }

    /// <summary>
    /// (26/11/2026, a revisão dos textos cortados) os nomes de quem ainda está fora, como o <see cref="DiaZeroDaPartida.QuemEstaFora"/>
    /// os junta ("Ana, Pedro"), com o "e" antes do último ("Ana e Pedro"), para as dicas das chaves e da porta do abrigo; e se são
    /// mais de um (o plural da frase)
    /// </summary>
    static class NomesDeQuemEstaFora
    {
        public static string ComE(string nomes, out bool varios)
        {
            varios = false;
            if (string.IsNullOrEmpty(nomes)) return nomes;
            int ultima = nomes.LastIndexOf(", ", System.StringComparison.Ordinal);
            varios = ultima >= 0;
            return varios ? nomes.Substring(0, ultima) + " e " + nomes.Substring(ultima + 2) : nomes;
        }
    }
}
