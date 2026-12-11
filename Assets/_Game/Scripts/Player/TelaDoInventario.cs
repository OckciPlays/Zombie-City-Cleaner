using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.UI;
using ZombieCityCleaner.Video;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A tela do inventário (TAB, só no dono; fecha com TAB, ESC ou o X do canto). OnGUI, como o resto do HUD: uma janela
    /// de 1160 × 590 (a 720p) com o fundo do concreto do chão do bunker e a borda escura com rebites.
    /// - À esquerda, o retrato do jogador (<see cref="RetratoDoJogador"/>; gira arrastando), os lugares das roupas em volta
    ///   dele (TelaDoInventario.Roupas.cs), o da mochila (a vestida; arrastar para fora, ou G, tira e larga no chão) e,
    ///   embaixo dos pés, a barra de atalhos.
    /// - No meio, as abas Mochila (a grade do <see cref="InventarioJogador"/>, do tamanho dos bolsos ou da mochila vestida;
    ///   desde 31/10/2026 sem a alça: as armas vão na grade, quantas couberem) e Criar (as receitas de
    ///   <see cref="Receitas"/>: o que gasta, o que tem e o botão de criar; as da bancada só perto de uma). Desde 05/11/2026,
    ///   também a aba Corpo (H abre direto nela; TelaDoInventario.Corpo.cs): a silhueta das 6 partes e os curativos.
    /// - À direita, o item escolhido (ou a receita): o nome, a foto e os detalhes.
    /// Clique escolhe um item. Arrastar move na grade, põe num atalho (o item continua na mochila), junta uma pilha em
    /// outra do mesmo item ou, para fora da janela, larga no chão; segurando o item, R gira ele 90° (a largura e a altura
    /// trocam). G larga o escolhido; 1, 2 e 3 com o mouse em cima de um item põem ele no atalho. Um atalho arrastado para
    /// outro troca os dois; para fora da barra, sai (o item fica na mochila). O botão direito abre o menu do item (31/10/2026,
    /// a pedido: "apertar o botão direito nos itens e ter a opção de jogar o item fora do inventário, comer, beber (se for
    /// consumível), usar no atalho (1, 2 e 3)"): comer, beber ou usar, pôr ou tirar de um atalho, desmontar, largar (um ou
    /// todos). Passando o mouse, o nome aparece ao lado. Com a tela aberta, o jogador não anda, não olha nem atira
    /// (<see cref="MenuOnline.Tela"/>).
    /// </summary>
    public partial class TelaDoInventario : MonoBehaviour
    {
        public JogadorRede rede;
        public InventarioJogador inventario;
        public ArmaJogador arma;
        [Tooltip("O material do retrato do jogador (shader ZombieCityCleaner/Retrato).")]
        public Material materialDoRetrato;

        public bool Aberta { get; private set; }

        // as medidas, a 720p (vezes u)
        const float W = 1160f, H = 590f;
        // a grade muda com a mochila (os bolsos 4 × 2 até a grande 10 × 7): as células têm até 54 e cabem neste espaço
        const float GradeX = 336f, GradeY = 58f, GradeMaxW = 486f, GradeMaxH = 336f;
        int Colunas => inventario.Colunas;
        int Linhas => inventario.Linhas;
        // (16/11/2026: dois Mathf.Min de dois números; o de três criava um array a cada chamada, várias por quadro)
        float Celula => Mathf.Min(Mathf.Min(54f, GradeMaxW / Colunas), GradeMaxH / Linhas);
        Rect AreaDaGrade => new Rect(GradeX, GradeY, Celula * Colunas, Celula * Linhas);
        // as dicas e o aviso do que foi feito, embaixo da grade
        static readonly Rect AreaDoRodape = new Rect(GradeX, 448, GradeMaxW, 112);
        // a lista das receitas (a aba Criar), no lugar da grade
        static readonly Rect AreaDasReceitas = new Rect(GradeX, 58, GradeMaxW, 486);
        const float LinhaDaReceita = 48f;
        // (11/11/2026: 392 de altura até a proteção de sucata; o grupo PROTEÇÃO ficou embaixo dele, TelaDoInventario.Protecao.cs)
        static readonly Rect AreaDoRetrato = new Rect(18, 58, 300, 338);
        static readonly Rect AreaDoNome = new Rect(840, 58, 302, 40);
        static readonly Rect AreaDaFoto = new Rect(840, 106, 302, 250);
        static readonly Rect AreaDosDetalhes = new Rect(840, 364, 302, 208);
        // a receita escolhida (11/11/2026): a foto menor e os detalhes maiores (os quadrados do que ela pede)
        static readonly Rect AreaDaFotoDaReceita = new Rect(840, 106, 302, 124);
        static readonly Rect AreaDosDetalhesDaReceita = new Rect(840, 238, 302, 334);
        // (06/11/2026: as 4 abas, com a HABILIDADES, cabem até a coluna da direita; 25/11/2026: 5, com a ANOTAÇÕES, mais estreitas)
        static readonly Rect AbaMochila = new Rect(336, 14, 90, 36), AbaCriar = new Rect(431, 14, 70, 36);
        static readonly Rect BotaoFechar = new Rect(W - 52, 12, 36, 36);
        const float AtalhoY = 506f, AtalhoW = 92f, AtalhoH = 60f, AtalhoVao = 12f;   // (era 478 até o grupo PROTEÇÃO, 11/11/2026)
        // o que se veste e já existe: a mochila (o coldre saiu em 31/10/2026), embaixo das roupas da direita (os lugares das
        // roupas: TelaDoInventario.Roupas.cs)
        static readonly Rect LugarDaMochila = new Rect(ColunaDaDireita, LinhaDasRoupas + 4 * PassoDasRoupas, LadoDaRoupa, LadoDaRoupa);

        // as cores: o concreto do chão do bunker (Concreto, #6A6A64), a borda escura e o amarelo das paredes de lá (na
        // borda da dica)
        static readonly Color Fundo = new Color32(0x6A, 0x6A, 0x64, 0xFF);
        static readonly Color Borda = new Color32(0x2A, 0x2A, 0x27, 0xFF);
        static readonly Color BordaClara = new Color32(0x4A, 0x4A, 0x45, 0xFF);
        static readonly Color Friso = new Color32(0xC2, 0x9B, 0x2E, 0xE6);
        static readonly Color Painel = new Color(0f, 0f, 0f, 0.2f);
        static readonly Color CorDaCelula = new Color(0.09f, 0.09f, 0.085f, 0.55f);
        // o fundo de cada espécie de item: claro, porque as armas são escuras
        static readonly Color FundoDeArma = new Color(0.5f, 0.52f, 0.53f, 0.95f);
        static readonly Color FundoDeComida = new Color(0.58f, 0.5f, 0.37f, 0.95f);
        static readonly Color FundoDeAgua = new Color(0.4f, 0.51f, 0.58f, 0.95f);
        static readonly Color FundoDoAtalho = new Color(0.4f, 0.41f, 0.41f, 0.9f);
        static readonly Color FundoDeEquipamento = new Color(0.52f, 0.5f, 0.44f, 0.95f);
        static readonly Color FundoDeMunicao = new Color(0.47f, 0.45f, 0.38f, 0.95f);
        static readonly Color FundoDePeca = new Color(0.55f, 0.53f, 0.5f, 0.95f);
        static readonly Color FundoDeRemedio = new Color(0.62f, 0.45f, 0.45f, 0.95f);
        static readonly Color FundoDeMaterial = new Color(0.5f, 0.47f, 0.42f, 0.95f);
        static readonly Color FundoDeConstrucao = new Color(0.47f, 0.5f, 0.42f, 0.95f);
        static readonly Color Bom = new Color(0.55f, 0.9f, 0.5f), Ruim = new Color(1f, 0.5f, 0.42f);
        // a sinuca: o verde do pano, claro (o estojo e a base dos tacos são escuros)
        static readonly Color FundoDaSinuca = new Color(0.44f, 0.54f, 0.46f, 0.95f);
        static readonly Color CorDoTexto = new Color(0.94f, 0.92f, 0.86f);
        static readonly Color TextoApagado = new Color(0.8f, 0.78f, 0.72f, 0.85f);
        static readonly Color Destaque = new Color(0.98f, 0.82f, 0.36f);
        static readonly CultureInfo Br = new CultureInfo("pt-BR");

        // a aba Corpo (05/11/2026, o sistema de vida por membro): TelaDoInventario.Corpo.cs; a aba Habilidades (06/11/2026,
        // a árvore de habilidades): TelaDoInventario.Habilidades.cs
        enum Aba { Mochila, Criar, Corpo, Habilidades, Anotacoes }   // (as ANOTAÇÕES: 25/11/2026, TelaDoInventario.Anotacoes.cs)
        enum Origem { Nada, Mochila, Atalho, Retrato, Equipamento, Roupa, Estante, Protecao }

        Aba _aba;
        RetratoDoJogador _retrato;
        ushort _escolhido, _sobMouse;
        // o equipamento apertado e o escolhido (os detalhes mostram ele no lugar de um item da mochila)
        Item _equipApertado, _equipEscolhido;
        Origem _apertou;
        ushort _idApertado;
        int _atalhoApertado, _quadrosSolto;
        Vector2 _inicio, _pega, _ultimoMouse;
        // arrastando, e se o item segurado está girado (R)
        bool _arrastando, _girado;
        // as posições pedidas ao anfitrião que ainda não voltaram (para o item não pular de volta enquanto isso)
        readonly Dictionary<ushort, (int x, int y, bool girado, float ate)> _pendentes = new Dictionary<ushort, (int, int, bool, float)>();
        float _u = 1f, _uDosEstilos;
        // a aba Criar: a receita escolhida e a primeira linha mostrada (a roda rola)
        int _receita = -1, _rolagem;
        // o aviso do que foi feito (uma receita, uma desmontagem)
        string _aviso;
        float _avisoAte;
        Vector2 _origem;
        GUIStyle _titulo, _nome, _texto, _pequeno, _direita, _centro, _numero, _dica, _fechar, _raridade;
        // (26/11/2026, a pedido do Pedro: os textos cortados) o nome comprido na letra menor, o valor das linhas dos detalhes
        // (ao lado do rótulo e, comprido, embaixo dele) e o calibre da caixa de munição em 3 letras, guardados: os textos
        // medidos não criam estilos novos a cada desenho
        GUIStyle _nomeMenor, _valorDaLinha, _valorEmbaixo;
        GUIStyle[] _calibres;
        readonly GUIContent _conteudoDoAviso = new GUIContent(), _conteudoDoNome = new GUIContent(), _conteudoDoResumo = new GUIContent(),
            _conteudoDaLinha = new GUIContent(), _conteudoDoCalibre = new GUIContent();
        static Texture2D _circulo;

        void OnEnable()
        {
            MenuOnline.FecharTelas += Fechar;
            if (inventario != null) inventario.Feito += Avisar;
        }

        void OnDisable()
        {
            MenuOnline.FecharTelas -= Fechar;
            if (inventario != null) inventario.Feito -= Avisar;
            Abrir(false);
        }

        void Avisar(string texto)
        {
            _aviso = texto;
            _avisoAte = Time.unscaledTime + 3f;
        }

        /// <summary>Abre a tela na aba Criar (a bancada).</summary>
        /// <summary>Para o teste: a aba Criar com a receita <paramref name="indice"/> (de <see cref="Receitas.Todas"/>) escolhida e à vista.</summary>
        public void EscolherReceitaDeTeste(int indice)
        {
            _aba = Aba.Criar;
            _melhorias = false;
            _receita = Mathf.Clamp(indice, -1, Receitas.Todas.Length - 1);
            _escolhido = 0;
            _equipEscolhido = Item.Nada;
            _rolagem = Mathf.Clamp(Visiveis().IndexOf(_receita) - 2, 0, Mathf.Max(0, Visiveis().Count - ReceitasNaTela));
        }

        /// <summary>A animação do craft (25/11/2026) fecha a mochila; no fim, ela volta na aba Criar.</summary>
        public void FecharParaOCraft() => Abrir(false);

        // as receitas da aba Criar (25/11/2026: só as que ele sabe; os índices em Receitas.Todas), uma vez por quadro. Longe de
        // uma mesa de oficina, só as feitas à mão; perto dela, as da mesa também, primeiro (a pedido: "no craft do tab, deixar
        // coisas mais simples mesmo")
        readonly List<int> _visiveis = new List<int>();
        int _visiveisNoQuadro = -1;

        List<int> Visiveis()
        {
            if (_visiveisNoQuadro == Time.frameCount) return _visiveis;
            _visiveisNoQuadro = Time.frameCount;
            _visiveis.Clear();
            if (inventario == null) return _visiveis;
            bool naMesa = Bancada.Perto(inventario.transform.position);
            if (naMesa)
                for (int k = 0; k < Receitas.Todas.Length; k++)
                    if (Receitas.Todas[k].bancada && inventario.ConheceAReceita(k)) _visiveis.Add(k);
            for (int k = 0; k < Receitas.Todas.Length; k++)
                if (!Receitas.Todas[k].bancada && inventario.ConheceAReceita(k)) _visiveis.Add(k);
            return _visiveis;
        }

        public void AbrirNaAbaCriar()
        {
            if (rede == null || !rede.IsOwner || MenuOnline.Aberto) return;
            _aba = Aba.Criar;
            Abrir(true);
        }

        void Fechar() => Abrir(false);

        void Abrir(bool abrir)
        {
            if (abrir == Aberta) return;
            Aberta = abrir;
            if (!abrir) _estante = -1;
            if (!abrir && inventario != null) inventario.CancelarDesmontar();   // (o desmontar com a barra, 09/11/2026)
            MenuOnline.Tela(this, abrir);
            _apertou = Origem.Nada;
            _arrastando = false;
            _opcoes.Clear();
            FecharQuantos();
            if (abrir)
            {
                _u = Escala();
                // o retrato é feito uma vez (a cópia do corpo, os materiais e a imagem) e só escondido ao fechar (31/10/2026:
                // era feito do zero a cada TAB); com a tela de outro tamanho, de novo
                int largura = Mathf.RoundToInt(AreaDoRetrato.width * _u), altura = Mathf.RoundToInt(AreaDoRetrato.height * _u);
                if (_retrato != null && !_retrato.DoTamanho(largura, altura))
                {
                    _retrato.Destruir();
                    _retrato = null;
                }
                if (_retrato != null) _retrato.Mostrar(true);
                else if (materialDoRetrato != null) _retrato = new RetratoDoJogador(rede, materialDoRetrato, largura, altura);
                if (inventario.Do(_escolhido) == Item.Nada) _escolhido = inventario.IdNaMao;
            }
            else _retrato?.Mostrar(false);
        }

        void OnDestroy()
        {
            _retrato?.Destruir();
            _retrato = null;
            _imagemDoCorpo?.Destruir();
            _imagemDoCorpo = null;
        }

        static float Escala() => Mathf.Min(Screen.height / 720f, Screen.width / 1280f);

        void Update()
        {
            if (rede == null || !rede.IsSpawned || !rede.IsOwner || MenuOnline.Bot) return;
            var teclado = Keyboard.current;
            // (05/12/2026, Docs/30) com o machado preso na madeira, a mochila não abre (as mãos estão no cabo)
            if (!Aberta && arma != null && arma.MachadoPreso && teclado != null && !MenuOnline.Aberto && GUIUtility.keyboardControl == 0
                && (teclado.tabKey.wasPressedThisFrame || teclado.hKey.wasPressedThisFrame || teclado.kKey.wasPressedThisFrame || teclado.pKey.wasPressedThisFrame))
            {
                InventarioJogador.AvisoLocal("O machado está preso na madeira: clique para puxar (ou G para largar o cabo)");
                return;
            }
            if (teclado != null && teclado.tabKey.wasPressedThisFrame && !MenuOnline.Aberto)
            {
                // sentado no caiaque (07/11/2026), o TAB abre com o compartimento dele ao lado
                var noCaiaque = GetComponent<PassageiroDoCaiaque>();
                // (sem as estantes na cena, como no Lakewood, o compartimento não abre: a tela abria e fechava no mesmo quadro)
                if (!Aberta && noCaiaque != null && noCaiaque.NoCaiaque && Estantes != null) AbrirEstante(noCaiaque.Caiaque.Compartimento);
                else Abrir(!Aberta);
            }
            // H: direto na aba Corpo (05/11/2026; não enquanto digita num campo de texto nem com a escolha de quantos largar)
            else if (teclado != null && teclado.hKey.wasPressedThisFrame && !MenuOnline.Aberto && GUIUtility.keyboardControl == 0 && !QuantosAberto) TeclaDoCorpo();
            // K: direto na aba HABILIDADES (06/11/2026)
            else if (teclado != null && teclado.kKey.wasPressedThisFrame && !MenuOnline.Aberto && GUIUtility.keyboardControl == 0 && !QuantosAberto) TeclaDasHabilidades();
            // P: direto na aba ANOTAÇÕES (25/11/2026, o caderno das missões)
            else if (teclado != null && teclado.pKey.wasPressedThisFrame && !MenuOnline.Aberto && GUIUtility.keyboardControl == 0 && !QuantosAberto) TeclaDasAnotacoes();
            if (!Aberta) return;
            ConferirEstante();
            if (!Aberta) return;
            // (25/11/2026, a etapa 9) no caderno do P, ← e → viram a folha
            if (_aba == Aba.Anotacoes && teclado != null && GUIUtility.keyboardControl == 0)
            {
                if (teclado.leftArrowKey.wasPressedThisFrame) UI.CadernoDeMissoes.Virar(-1);
                else if (teclado.rightArrowKey.wasPressedThisFrame) UI.CadernoDeMissoes.Virar(1);
            }
            _retrato?.Atualizar();
            AtualizarImagemDoCorpo();   // (a foto da aba CORPO, só quando o personagem muda: 11/11/2026)
            // arrastando, o botão solto fora da janela do jogo não chega ao OnGUI: solto há uns quadros, solta onde o
            // mouse estava (antes disso, o soltar de verdade ainda pode chegar)
            var mouse = Mouse.current;
            if (_arrastando && mouse != null && !mouse.leftButton.isPressed)
            {
                if (++_quadrosSolto >= 3)
                {
                    Soltar(_ultimoMouse);
                    _apertou = Origem.Nada;
                    _arrastando = false;
                }
            }
            else _quadrosSolto = 0;
            if (!MenuOnline.Aberto && TeclasDoQuantos(teclado)) return;   // (a escolha de quantos largar fica com as teclas)
            if (teclado == null || MenuOnline.Aberto) return;
            if (teclado.gKey.wasPressedThisFrame && _aba != Aba.Corpo)   // (na aba CORPO o escolhido nem aparece)
            {
                if (Vestido(_equipEscolhido))
                {
                    inventario.TirarEquipamento(_equipEscolhido);
                    _equipEscolhido = Item.Nada;
                }
                else if (RoupaEscolhida(out var lugarEscolhido))
                {
                    inventario.LargarRoupa(lugarEscolhido);
                    _roupaEscolhida = -1;
                }
                else if (ProtecaoEscolhida(out var protecaoEscolhida))
                {
                    inventario.LargarProtecao(protecaoEscolhida);
                    _protecaoEscolhida = -1;
                }
                else if (inventario.Do(_escolhido) != Item.Nada) inventario.Largar(_escolhido);
            }
            if (teclado.rKey.wasPressedThisFrame && (_apertou == Origem.Mochila || _apertou == Origem.Estante)) Girar();
            if (_sobMouse != 0)
            {
                if (teclado.digit1Key.wasPressedThisFrame) inventario.PorNoAtalho(0, _sobMouse);
                else if (teclado.digit2Key.wasPressedThisFrame) inventario.PorNoAtalho(1, _sobMouse);
                else if (teclado.digit3Key.wasPressedThisFrame) inventario.PorNoAtalho(2, _sobMouse);
            }
        }

        // ------------------------------------------------------------------ medidas

        Rect Em(Rect r) => new Rect(_origem.x + r.x * _u, _origem.y + r.y * _u, r.width * _u, r.height * _u);
        Rect Janela => new Rect(_origem.x, _origem.y, W * _u, H * _u);
        Rect Atalho(int k) => Em(new Rect(AreaDoRetrato.x + k * (AtalhoW + AtalhoVao), AtalhoY, AtalhoW, AtalhoH));

        // a posição e o giro de um item na grade (os pedidos ao anfitrião, enquanto a resposta não chega)
        (int x, int y, bool girado) Posicao(ItemNaMochila it)
        {
            if (_pendentes.TryGetValue(it.id, out var p))
            {
                if (Time.unscaledTime < p.ate && (p.x != it.x || p.y != it.y || p.girado != it.girado)) return (p.x, p.y, p.girado);
                _pendentes.Remove(it.id);
            }
            return (it.x, it.y, it.girado);
        }

        /// <summary>
        /// Segurando um item da mochila, R gira ele 90° (a largura e a altura trocam), em volta do mouse: o ponto do item
        /// embaixo dele continua embaixo dele. Ele passa a acompanhar o mouse, se ainda não acompanhava. Os quadrados
        /// (a lata) não giram.
        /// </summary>
        void Girar()
        {
            Item item;
            if (EstanteApertada(out var daEstante)) item = daEstante.item;
            else if (_apertou == Origem.Mochila && inventario.Achar(_idApertado, out var it)) item = it.item;
            else return;
            // (25/11/2026, a revisão: o bug 81) a mochila vinda da estante tem o tamanho dela na estante (na grade é 0 × 0)
            var t = Itens.EhMochila(item) && _apertou == Origem.Estante ? World.EstantesDoBunker.TamanhoNaEstante(item, _girado)
                : InventarioJogador.TamanhoNaGrade(item, _girado);
            if (t.x == t.y) return;
            // o ponto em que ele foi pego está na medida da grade de onde ele saiu
            float c = _celulaDaPega;
            // deitado para girado, no sentido do relógio; de volta, ao contrário
            _pega = _girado ? new Vector2(_pega.y, t.x * c - _pega.x) : new Vector2(t.y * c - _pega.y, _pega.x);
            _girado = !_girado;
            _arrastando = true;
        }

        Rect RetanguloNaGrade(int x, int y, Vector2Int tamanho)
        {
            var g = Em(AreaDaGrade);
            float c = Celula * _u;
            return new Rect(g.x + x * c, g.y + y * c, tamanho.x * c, tamanho.y * c);
        }

        /// <summary>O equipamento está vestido agora.</summary>
        bool Vestido(Item e) => Itens.EhMochila(e) && inventario.MochilaVestida.Value == e;

        /// <summary>O lugar do equipamento embaixo do mouse, e o que está vestido nele (Nada, vazio).</summary>
        bool EquipamentoEm(Vector2 m, out Item vestido)
        {
            vestido = Item.Nada;
            if (!Em(LugarDaMochila).Contains(m)) return false;
            vestido = inventario.MochilaVestida.Value;
            return true;
        }

        bool ItemEm(Vector2 m, out ItemNaMochila item, out Rect r)
        {
            var lista = inventario.Mochila;
            for (int i = 0; i < lista.Count; i++)
            {
                var p = Posicao(lista[i]);
                r = RetanguloNaGrade(p.x, p.y, InventarioJogador.TamanhoNaGrade(lista[i].item, p.girado));
                if (r.Contains(m))
                {
                    item = lista[i];
                    return true;
                }
            }
            item = default;
            r = default;
            return false;
        }

        bool AtalhoEm(Vector2 m, out int k)
        {
            for (k = 0; k < InventarioJogador.Atalhos; k++)
                if (Atalho(k).Contains(m)) return true;
            k = -1;
            return false;
        }

        // a célula onde o item arrastado cairia (o canto de cima, à esquerda, do item que acompanha o mouse, com o giro)
        bool CelulaDoArrasto(Vector2 m, Item item, bool girado, out int x, out int y)
        {
            var g = Em(AreaDaGrade);
            float c = Celula * _u;
            var canto = m - PegaPara(c) - g.position;
            x = Mathf.RoundToInt(canto.x / c);
            y = Mathf.RoundToInt(canto.y / c);
            var t = InventarioJogador.TamanhoNaGrade(item, girado);
            x = Mathf.Clamp(x, 0, Colunas - t.x);
            y = Mathf.Clamp(y, 0, Linhas - t.y);
            return _aba == Aba.Mochila && g.Contains(m);
        }

        // ------------------------------------------------------------------ o mouse

        void OnGUI()
        {
            if (!Aberta || MenuOnline.Aberto || ModoVideo.Ligado) return;
            GUI.depth = 0;
            _u = Escala();
            Estilos();
            _origem = new Vector2(Mathf.Round((Screen.width - W * _u) / 2f), Mathf.Round((Screen.height - H * _u) / 2f));
            var e = Event.current;
            _ultimoMouse = e.mousePosition;
            if (!MenuDoDesenvolvedor.Area.Contains(e.mousePosition)) Processar(e);
            if (e.type == EventType.Repaint) Desenhar(MouseDeTeste.x >= 0f ? MouseDeTeste : e.mousePosition);
        }

        /// <summary>
        /// Um evento do mouse (em pixels da tela, de cima para baixo): apertar, arrastar e soltar. O OnGUI manda os de
        /// verdade; um teste pode mandar os dele (com a tela aberta e já desenhada uma vez).
        /// </summary>
        public void Processar(Event e)
        {
            if (ProcessarQuantos(e)) return;   // (a escolha de quantos largar, aberta, fica com o mouse: 17/11/2026)
            var m = e.mousePosition;
            switch (e.type)
            {
                case EventType.MouseDown when e.button == 1:
                    // o menu do botão direito: o do item, o do atalho ou o da mochila vestida
                    _opcoes.Clear();
                    _apertou = Origem.Nada;
                    _arrastando = false;
                    if (_aba == Aba.Mochila && ItemEm(m, out var doMenu, out _))
                    {
                        Escolher(doMenu.id);
                        MenuDoItem(doMenu, -1);
                    }
                    else if (_aba == Aba.Corpo && ParteNaAbaCorpo(m, out var parteDoMenu)) MenuDaParte(parteDoMenu);
                    else if (_aba == Aba.Habilidades && TirarNaAbaHabilidades(m)) { }   // (tira um ponto do nó, 09/11/2026)
                    else if (ItemDaEstanteEm(m, out var daEstanteDoMenu, out _))
                    {
                        // o item da estante: pegar para a mochila (no primeiro lugar livre)
                        int estante = _estante;
                        ushort idDaEstante = daEstanteDoMenu.id;
                        // (25/11/2026, a revisão: o bug 81) a mochila guardada não vai para dentro da outra: o Pegar a veste (trocando
                        // pela vestida, quando cabe); o menu diz isso
                        string rotulo = !Itens.EhMochila(daEstanteDoMenu.item) ? "Pegar (para a mochila)"
                            : inventario.MochilaVestida.Value != Item.Nada ? "Vestir (trocar pela sua mochila)" : "Vestir";
                        // (05/12/2026, a revisão do Docs/29) o pneu vai para as mãos; com outro nelas, a linha fica apagada
                        if (daEstanteDoMenu.item == Item.Pneu)
                        {
                            if (inventario.CarregandoPneu) Opcao("Você já carrega um pneu nas mãos", null);
                            else Opcao("Pegar (para as mãos)", () => Estantes?.Pegar(estante, idDaEstante, -1, -1, false));
                        }
                        else Opcao(rotulo, () => Estantes?.Pegar(estante, idDaEstante, -1, -1, false));
                    }
                    else if (AtalhoEm(m, out int atalhoDoMenu) && inventario.Achar(inventario.Atalho(atalhoDoMenu), out var noAtalho))
                    {
                        Escolher(noAtalho.id);
                        MenuDoItem(noAtalho, atalhoDoMenu);
                    }
                    else if (EquipamentoEm(m, out var vestidoDoMenu) && vestidoDoMenu != Item.Nada)
                    {
                        _equipEscolhido = vestidoDoMenu;
                        _escolhido = 0;
                        _roupaEscolhida = -1;
                        _protecaoEscolhida = -1;
                        Opcao("Tirar e largar no chão", () => inventario.TirarEquipamento(vestidoDoMenu));
                    }
                    else if (RoupaEm(m, out var lugarDoMenu) && inventario.Roupas.Value.Peca(lugarDoMenu) != Item.Nada) MenuDaRoupa(lugarDoMenu);
                    else if (ProtecaoEm(m, out var protecaoDoMenu) && inventario.Protecao.Value.Peca(protecaoDoMenu) != Item.Nada) MenuDaProtecao(protecaoDoMenu);
                    _menuEm = m;
                    e.Use();
                    break;
                case EventType.ScrollWheel when _aba == Aba.Anotacoes:
                    UI.CadernoDeMissoes.Virar(e.delta.y > 0f ? 1 : -1);   // (a roda vira a folha do caderno do P)
                    e.Use();
                    break;
                case EventType.ScrollWheel when _aba == Aba.Criar:
                    _rolagem = Mathf.Clamp(_rolagem + (e.delta.y > 0f ? 1 : -1), 0, Mathf.Max(0, Visiveis().Count - ReceitasNaTela));
                    e.Use();
                    break;
                case EventType.MouseDown when e.button == 0 && MenuAberto:
                    {
                        // com o menu aberto, o clique é dele: uma opção (apagada não faz nada) ou fora (fecha)
                        var menu = RetanguloDoMenu();
                        System.Action acao = null;
                        bool naOpcao = false;
                        for (int i = 0; i < _opcoes.Count; i++)
                            if (LinhaDoMenu(menu, i).Contains(m))
                            {
                                naOpcao = true;
                                acao = _opcoes[i].acao;
                            }
                        if (!naOpcao || acao != null) _opcoes.Clear();
                        acao?.Invoke();
                        _apertou = Origem.Nada;
                        e.Use();
                        break;
                    }
                case EventType.MouseDown when e.button == 0:
                    _inicio = m;
                    _arrastando = false;
                    _apertou = Origem.Nada;
                    _celulaDaPega = Celula * _u;
                    if (Em(BotaoFechar).Contains(m)) Abrir(false);
                    else if (Em(AbaMochila).Contains(m)) _aba = Aba.Mochila;
                    else if (Em(AbaCriar).Contains(m)) _aba = Aba.Criar;
                    else if (Em(AbaCorpo).Contains(m)) IrParaAbaCorpo();
                    else if (_aba == Aba.Corpo && CliqueNaAbaCorpo(m)) { }
                    else if (Em(AbaHabilidades).Contains(m)) IrParaAbaHabilidades();
                    else if (_aba == Aba.Habilidades && CliqueNaAbaHabilidades(m)) { }
                    else if (Em(AbaAnotacoes).Contains(m)) IrParaAbaAnotacoes();
                    // (25/11/2026, a etapa 9: o caderno do P) as abas de papel e as setas de virar a folha
                    else if (_aba == Aba.Anotacoes && UI.CadernoDeMissoes.CliqueNoCaderno(m, Em(AreaDasAnotacoes), _u)) { }
                    else if (BotaoDeDescarregar().Contains(m)) DescarregarACacamba();   // (o armazém da casa da família, 25/11/2026)
                    else if (_aba == Aba.Criar && CliqueNaCriar(m)) { }   // (a barra e o painel das melhorias, 10/11/2026)
                    else if (_aba == Aba.Criar && ReceitaEm(m, out int receita, out bool noBotao))
                    {
                        _receita = receita;
                        _escolhido = 0;
                        _equipEscolhido = Item.Nada;
                        if (noBotao) inventario.CriarComAnimacao(receita);   // (com a animação, 25/11/2026: AnimacaoDoCraft.cs)
                    }
                    else if (_aba == Aba.Mochila && ItemEm(m, out var it, out var r))
                    {
                        _apertou = Origem.Mochila;
                        _idApertado = it.id;
                        _pega = m - r.position;
                        _celulaDaPega = Celula * _u;
                        _girado = Posicao(it).girado;
                    }
                    else if (ItemDaEstanteEm(m, out var naEstante, out var re))
                    {
                        _apertou = Origem.Estante;
                        _idApertado = naEstante.id;
                        _pega = m - re.position;
                        _celulaDaPega = CelulaDaEstante(FormaAberta) * _u;
                        _girado = naEstante.girado;
                    }
                    else if (EquipamentoEm(m, out var vestido) && vestido != Item.Nada)
                    {
                        _apertou = Origem.Equipamento;
                        _equipApertado = vestido;
                        _pega = Vector2.one * (27f * _u);
                    }
                    else if (RoupaEm(m, out var lugarApertado) && inventario.Roupas.Value.Peca(lugarApertado) != Item.Nada)
                    {
                        _apertou = Origem.Roupa;
                        _lugarApertado = lugarApertado;
                        _pega = Vector2.one * (27f * _u);
                    }
                    else if (ProtecaoEm(m, out var protecaoApertada) && inventario.Protecao.Value.Peca(protecaoApertada) != Item.Nada)
                    {
                        _apertou = Origem.Protecao;
                        _protecaoApertada = protecaoApertada;
                        _pega = Vector2.one * (22f * _u);
                    }
                    else if (AtalhoEm(m, out int k))
                    {
                        _apertou = Origem.Atalho;
                        _atalhoApertado = k;
                        _pega = m - Atalho(k).position;
                    }
                    else if (Em(AreaDoRetrato).Contains(m)) _apertou = Origem.Retrato;
                    e.Use();
                    break;
                case EventType.MouseDrag when e.button == 0:
                    if (_apertou == Origem.Retrato && _retrato != null) _retrato.Giro -= e.delta.x * 0.6f / _u;
                    else if (_apertou != Origem.Nada && !_arrastando && (m - _inicio).magnitude > 5f * _u) _arrastando = true;
                    e.Use();
                    break;
                case EventType.MouseUp when e.button == 0:
                    if (_arrastando) Soltar(m);
                    // Shift + clique (08/11/2026, a pedido: "poder apertar Shift e transferir rápido um pack para o baú"): com
                    // uma estante aberta (o armário e a prateleira do bunker, o compartimento do caiaque), a pilha inteira
                    // passa de um lado para o outro (guardando, completa as pilhas iguais; pegando, vai para a mochila)
                    else if (e.shift && _estante >= 0 && Estantes != null && _apertou == Origem.Mochila)
                    {
                        bool naMaoOcupada = arma != null && arma.Usando && _idApertado == inventario.IdNaMao;
                        if (!naMaoOcupada) Estantes.Guardar(_estante, inventario, arma, _idApertado, -1, -1, false);
                    }
                    else if (e.shift && _estante >= 0 && Estantes != null && _apertou == Origem.Estante)
                        Estantes.Pegar(_estante, _idApertado, -1, -1, false);
                    else if (_apertou == Origem.Mochila) Escolher(_idApertado);
                    else if (_apertou == Origem.Atalho && inventario[_atalhoApertado] != Item.Nada) Escolher(inventario.Atalho(_atalhoApertado));
                    else if (_apertou == Origem.Equipamento)
                    {
                        _equipEscolhido = _equipApertado;
                        _escolhido = 0;
                        _roupaEscolhida = -1;
                        _protecaoEscolhida = -1;
                    }
                    else if (_apertou == Origem.Roupa)
                    {
                        _roupaEscolhida = (int)_lugarApertado;
                        _protecaoEscolhida = -1;
                        _escolhido = 0;
                        _equipEscolhido = Item.Nada;
                    }
                    else if (_apertou == Origem.Protecao)
                    {
                        _protecaoEscolhida = (int)_protecaoApertada;
                        _roupaEscolhida = -1;
                        _escolhido = 0;
                        _equipEscolhido = Item.Nada;
                    }
                    _apertou = Origem.Nada;
                    _arrastando = false;
                    e.Use();
                    break;
            }
        }

        void Escolher(ushort id)
        {
            _escolhido = id;
            _equipEscolhido = Item.Nada;
            _roupaEscolhida = -1;
            _protecaoEscolhida = -1;
            _receita = -1;
        }

        // ------------------------------------------------------------------ o menu do botão direito

        struct Opcao_
        {
            public string texto;
            /// <summary>O que a opção faz (null: apagada; o texto diz por quê).</summary>
            public System.Action acao;
        }

        readonly List<Opcao_> _opcoes = new List<Opcao_>();
        Vector2 _menuEm;
        const float MenuLinha = 26f;
        bool MenuAberto => _opcoes.Count > 0;

        void Opcao(string texto, System.Action acao) => _opcoes.Add(new Opcao_ { texto = texto, acao = acao });

        /// <summary>
        /// As opções de um item da mochila (ou do atalho <paramref name="atalho"/>, -1 da grade): comer, beber ou usar;
        /// pôr ou tirar dos atalhos; desmontar; largar (um, ou todos da pilha).
        /// </summary>
        void MenuDoItem(ItemNaMochila it, int atalho)
        {
            var item = it.item;
            ushort id = it.id;
            int n = Itens.Quantos(item, it.qtd);
            bool ocupado = arma != null && arma.Usando;
            // com uma estante aberta: guardar nela (no primeiro lugar livre, completando as pilhas)
            if (_estante >= 0 && Estantes != null)
            {
                int estante = _estante;
                bool naMao = ocupado && id == inventario.IdNaMao;
                Opcao("Guardar na estante" + (naMao ? " (ocupado)" : ""), naMao ? null : () => Estantes?.Guardar(estante, inventario, arma, id, -1, -1, false));
            }
            if (Itens.EhRoupa(item)) OpcaoDeVestir(it);
            if (Protecao.EhPeca(item)) OpcaoDeVestirProtecao(it);   // (a proteção de sucata, 11/11/2026)
            // os curativos (05/11/2026): uma opção por parte que ele trata, pela barra de tempo (TelaDoInventario.Corpo.cs)
            if (PartesDoCorpo.EhTratamento(item)) OpcoesDoTratamento(item, id, ocupado);
            else if (Itens.EhConsumivel(item))
                Opcao(Maiuscula(Itens.Consumivel(item).verbo) + (ocupado ? " (ocupado)" : ""), ocupado ? null : () => inventario.UsarDaMochila(id));
            if (Itens.EhConstrucao(item))
                Opcao("Montar no chão", ocupado ? null : () =>
                {
                    Abrir(false);
                    var montador = GetComponent<MontadorDeConstrucao>();
                    if (montador == null) montador = gameObject.AddComponent<MontadorDeConstrucao>();
                    montador.Comecar(id);
                });
            if (Itens.VaiNaMao(item))
            {
                for (int k = 0; k < InventarioJogador.Atalhos; k++)
                {
                    int lugar = k;
                    if (inventario.Atalho(k) == id) Opcao($"Tirar do atalho {k + 1}", ocupado ? null : () => inventario.TirarDoAtalho(lugar));
                    else if (atalho < 0) Opcao($"Pôr no atalho {k + 1}", ocupado ? null : () => inventario.PorNoAtalho(lugar, id));
                }
            }
            if (Itens.ComDesgaste(item) && it.desgaste > 0)
                Opcao(inventario.PodeReparar(id) ? $"Reparar ({100 - it.desgaste}% → 100%, gasta 1 kit de reparo)" : "Reparar (precisa de um kit de reparo)",
                      inventario.PodeReparar(id) ? () => inventario.Reparar(id) : (System.Action)null);
            if (item == Item.Pneu && it.qtd < Vehicles.PneusDoCarro.Minimo)
            {
                if (it.qtd <= 0) Opcao("Rasgado: não tem remendo", null);
                else Opcao(inventario.PodeRemendar(id) ? $"Remendar o pneu ({it.qtd}% → {Vehicles.PneusDoCarro.Remendo}%, gasta 1 kit de reparo)" : "Remendar o pneu (precisa de um kit de reparo)",
                           inventario.PodeRemendar(id) ? () => inventario.Remendar(id) : (System.Action)null);
            }
            OpcoesDoFogo(it);   // o lampião: Reabastecer (11/11/2026, TelaDoInventario.Fogo.cs)
            if (Itens.EhLanterna(item) && it.desgaste > 0)
                Opcao(inventario.PodeTrocarPilhas(id) ? $"Trocar as pilhas ({100 - it.desgaste}% → 100%, gasta 1 par)" : "Trocar as pilhas (precisa de pilhas)",
                      inventario.PodeTrocarPilhas(id) ? () => inventario.TrocarPilhas(id) : (System.Action)null);
            // (09/11/2026, a sucata: com o Sucateiro, a sucata a mais já no texto; o que dá sucata leva uns segundos, um de
            // cada vez)
            if (!inventario.PodeDesmontar(id, out var d, out var falta) && d != null)
                Opcao($"{Maiuscula(d.verbo)}: {Receitas.Lista(ViraComBonus(d))} ({falta})", null);
            else if (d != null)
                Opcao($"{Maiuscula(d.verbo)}: {Receitas.Lista(ViraComBonus(d))}" + (inventario.Desmontando ? " (desmontando outro)" : ""),
                      inventario.Desmontando ? null : () => inventario.Desmontar(id));
            // (17/11/2026, a pedido: "dropar quantidade de loot": a escolha de quantos, TelaDoInventario.Quantos.cs)
            if (Itens.EmPilha(item) && !Itens.EhMunicao(item) && n > 1)
            {
                Opcao("Largar um", () => inventario.LargarUm(id));
                Opcao("Largar quantos...", () => AbrirQuantos(id));
                Opcao($"Largar todos ({n})", () => LargarDoMenu(id));
            }
            else if (Itens.EhMunicao(item) && n > 1)
            {
                Opcao("Largar quantas balas...", () => AbrirQuantos(id));
                Opcao($"Largar a caixa ({n} balas)", () => LargarDoMenu(id));
            }
            else Opcao("Largar", () => LargarDoMenu(id));
        }

        // as peças do desmontar com a sucata a mais do Sucateiro
        Parte[] ViraComBonus(Desmontagem d) => Receitas.SucataDe(d) > 0 ? Receitas.ComBonus(d.vira, inventario.BonusDoSucateiro) : d.vira;

        void LargarDoMenu(ushort id)
        {
            inventario.Largar(id);
            if (_escolhido == id) _escolhido = 0;
        }

        Rect RetanguloDoMenu()
        {
            float u = _u, w = 160f * u;
            foreach (var o in _opcoes) w = Mathf.Max(w, _texto.CalcSize(new GUIContent(o.texto)).x + 28f * u);
            var r = new Rect(_menuEm.x + 2f * u, _menuEm.y + 2f * u, w, (_opcoes.Count * MenuLinha + 8f) * u);
            if (r.xMax > Screen.width) r.x = Screen.width - r.width;
            if (r.yMax > Screen.height) r.y = Screen.height - r.height;
            return r;
        }

        Rect LinhaDoMenu(Rect menu, int i) => new Rect(menu.x + 4f * _u, menu.y + (4f + i * MenuLinha) * _u, menu.width - 8f * _u, MenuLinha * _u);

        void DesenharMenu(Vector2 mouse)
        {
            if (!MenuAberto) return;
            float u = _u;
            var menu = RetanguloDoMenu();
            Ret(new Rect(menu.x + 4 * u, menu.y + 5 * u, menu.width, menu.height), new Color(0f, 0f, 0f, 0.4f));
            Ret(menu, new Color(0.07f, 0.07f, 0.065f, 0.96f));
            Moldura(menu, Mathf.Max(1f, Mathf.Round(u)), Friso);
            var estilo = new GUIStyle(_texto) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
            for (int i = 0; i < _opcoes.Count; i++)
            {
                var r = LinhaDoMenu(menu, i);
                bool ativa = _opcoes[i].acao != null;
                if (ativa && r.Contains(mouse)) Ret(r, new Color(0.98f, 0.82f, 0.36f, 0.25f));
                PorCor(estilo, ativa ? CorDoTexto : new Color(0.6f, 0.58f, 0.54f, 0.8f));
                GUI.Label(new Rect(r.x + 10 * u, r.y, r.width - 12 * u, r.height), _opcoes[i].texto, estilo);
            }
        }

        void Soltar(Vector2 m)
        {
            if (_apertou == Origem.Mochila)
            {
                if (!inventario.Achar(_idApertado, out var it)) return;
                // a roupa solta no lugar dela (ou no retrato): veste
                if (Itens.EhRoupa(it.item) && SoltarRoupaNoCorpo(m, it)) return;
                if (Protecao.EhPeca(it.item) && SoltarProtecaoNoCorpo(m, it)) return;   // (e a proteção de sucata, 11/11/2026)
                if (AtalhoEm(m, out int k)) inventario.PorNoAtalho(k, it.id);
                // uma pilha solta em cima de outra do mesmo item (a caixa de munição, do mesmo calibre): passa para ela
                else if (_aba == Aba.Mochila && Itens.EmPilha(it.item) && ItemEm(m, out var outra, out _) && outra.id != it.id && outra.item == it.item)
                    inventario.Juntar(it.id, outra.id);
                else if (CelulaDoArrasto(m, it.item, _girado, out int x, out int y))
                {
                    if (inventario.PodeMover(it.id, x, y, _girado) && (x != it.x || y != it.y || _girado != it.girado))
                    {
                        inventario.Mover(it.id, x, y, _girado);
                        _pendentes[it.id] = (x, y, _girado, Time.unscaledTime + 0.8f);
                    }
                }
                else if (_estante >= 0 && SoltarNaEstante(m, it)) { }
                else if (!Janela.Contains(m))
                {
                    inventario.Largar(it.id);
                    if (_escolhido == it.id) _escolhido = 0;
                }
            }
            else if (_apertou == Origem.Estante) SoltarDaEstante(m);
            else if (_apertou == Origem.Equipamento)
            {
                if (!Janela.Contains(m) && Vestido(_equipApertado))
                {
                    inventario.TirarEquipamento(_equipApertado);
                    if (_equipEscolhido == _equipApertado) _equipEscolhido = Item.Nada;
                }
            }
            else if (_apertou == Origem.Atalho)
            {
                if (AtalhoEm(m, out int k)) inventario.TrocarAtalhos(_atalhoApertado, k);
                else inventario.TirarDoAtalho(_atalhoApertado);
            }
            else if (_apertou == Origem.Roupa) SoltarRoupaVestida(m);
            else if (_apertou == Origem.Protecao) SoltarProtecaoVestida(m);
        }

        // ------------------------------------------------------------------ o desenho

        void Desenhar(Vector2 mouse)
        {
            var janela = Janela;
            float u = _u;
            // a sombra, a borda escura, o fundo, o friso amarelo e os rebites
            Ret(new Rect(janela.x + 8 * u, janela.y + 10 * u, janela.width, janela.height), new Color(0f, 0f, 0f, 0.45f));
            Ret(janela, Borda);
            var dentro = Encolher(janela, 8 * u);
            Ret(dentro, Fundo);
            Moldura(Encolher(janela, 3 * u), Mathf.Max(1f, Mathf.Round(u)), BordaClara);
            Rebites(janela, u);

            _sobMouse = 0;
            Cabecalho(mouse);
            LadoEsquerdo(mouse);
            if (_aba == Aba.Mochila)
            {
                Grade(mouse);
                Rodape();
            }
            else if (_aba == Aba.Corpo) Corpo(mouse);
            else if (_aba == Aba.Habilidades) AbaDasHabilidades(mouse);
            else if (_aba == Aba.Anotacoes) AbaDasAnotacoes();
            else Criar(mouse);
            if (_estante >= 0 && FormaAberta != null) DesenharEstante(mouse);
            else Detalhes();
            Arrasto(mouse);
            if (MenuAberto || QuantosAberto) _dicaTexto = null;
            Dica(mouse);
            DesenharMenu(mouse);
            DesenharQuantos(mouse);
        }

        void Cabecalho(Vector2 mouse)
        {
            float u = _u;
            Rotulo(Em(new Rect(AreaDoRetrato.x + 4, 18, 300, 28)), "EQUIPAMENTO", _titulo);
            foreach (var (r, nome, aba) in new[] { (AbaMochila, "MOCHILA", Aba.Mochila), (AbaCriar, "CRIAR", Aba.Criar), (AbaCorpo, "CORPO", Aba.Corpo), (AbaHabilidades, "HABILIDADES", Aba.Habilidades), (AbaAnotacoes, "ANOTAÇÕES", Aba.Anotacoes) })
            {
                var a = Em(r);
                bool ativa = _aba == aba;
                Ret(a, ativa ? new Color(0f, 0f, 0f, 0.3f) : (a.Contains(mouse) ? new Color(0f, 0f, 0f, 0.18f) : new Color(0f, 0f, 0f, 0.1f)));
                if (ativa) Ret(new Rect(a.x, a.yMax - 3 * u, a.width, 3 * u), Destaque);
                PorCor(_titulo, ativa ? Destaque : TextoApagado);
                GUI.Label(a, nome, new GUIStyle(_titulo) { alignment = TextAnchor.MiddleCenter });
                PorCor(_titulo, CorDoTexto);
            }
            bool comEstante = _estante >= 0 && FormaAberta != null;
            Rotulo(Em(new Rect(AreaDoNome.x + 4, 18, 300, 28)), comEstante ? FormaAberta.nome.ToUpperInvariant() : _aba == Aba.Corpo ? "A PARTE ESCOLHIDA" : _aba == Aba.Habilidades ? "A ÁRVORE" : _aba == Aba.Anotacoes ? "" : "DETALHES", _titulo);
            // o dinheiro do personagem (02/11/2026: o que sobrou do Dia 0; os comerciantes vêm depois); com a estante aberta,
            // o nome dela fica no lugar
            if (!comEstante && inventario != null && inventario.IsSpawned)
            {
                PorCor(_titulo, Destaque);
                GUI.Label(Em(new Rect(AreaDoNome.x + 100, 18, 160, 28)), DiaZero.PrecosDoDiaZero.Dinheiro(inventario.Dinheiro.Value),
                          new GUIStyle(_titulo) { alignment = TextAnchor.MiddleRight });
                PorCor(_titulo, CorDoTexto);
            }
            var x = Em(BotaoFechar);
            Ret(x, x.Contains(mouse) ? new Color(0.62f, 0.16f, 0.12f, 0.95f) : new Color(0f, 0f, 0f, 0.35f));
            Moldura(x, Mathf.Max(1f, Mathf.Round(u)), BordaClara);
            GUI.Label(x, "X", _fechar);
        }

        void LadoEsquerdo(Vector2 mouse)
        {
            float u = _u;
            var area = Em(AreaDoRetrato);
            Ret(area, Painel);
            if (_retrato != null && _retrato.Imagem != null)
            {
                // a sombra no chão, embaixo dos pés
                var pes = _retrato.Pes;
                var p = new Vector2(area.x + pes.x * area.width, area.y + pes.y * area.height);
                var antes = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.35f);
                GUI.DrawTexture(new Rect(p.x - 52 * u, p.y - 9 * u, 104 * u, 18 * u), Circulo());
                GUI.color = antes;
                GUI.DrawTexture(area, _retrato.Imagem, ScaleMode.StretchToFill, true);
            }
            // as roupas vestidas, em volta do retrato, e a proteção de sucata embaixo dele (11/11/2026)
            DesenharRoupas(mouse);
            DesenharProtecao(mouse);
            // a mochila: o ícone da vestida (arrastar para fora tira e larga no chão)
            foreach (var (r, nome, vestido) in new[] { (LugarDaMochila, "Mochila", inventario.MochilaVestida.Value) })
            {
                var a = Em(r);
                bool escolhido = vestido != Item.Nada && vestido == _equipEscolhido;
                bool arrastado = _arrastando && _apertou == Origem.Equipamento && _equipApertado == vestido;
                Ret(a, vestido != Item.Nada ? FundoDeEquipamento : new Color(0f, 0f, 0f, 0.28f));
                if (a.Contains(mouse) && !_arrastando && vestido != Item.Nada) Ret(a, new Color(1f, 1f, 1f, 0.07f));
                Moldura(a, Mathf.Max(1f, Mathf.Round((escolhido ? 2 : 1) * u)), escolhido ? Destaque : new Color(1f, 1f, 1f, vestido != Item.Nada ? 0.16f : 0.08f));
                var icone = inventario.IconeDe(vestido);
                if (icone != null)
                {
                    var antes = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, arrastado ? 0.3f : 1f);
                    GUI.DrawTexture(Encolher(a, 3 * u), icone, ScaleMode.ScaleToFit);
                    GUI.color = antes;
                }
                GUI.Label(new Rect(a.x - 10 * u, a.yMax + 1 * u, a.width + 20 * u, 16 * u), nome, _centro);
                if (a.Contains(mouse) && !_arrastando)
                    _dicaTexto = vestido != Item.Nada ? Maiuscula(Itens.Nome(vestido)) : "Sem mochila: só os bolsos";
            }
            // a barra de atalhos, embaixo dos pés
            Rotulo(Em(new Rect(AreaDoRetrato.x + 4, AtalhoY - 22, 300, 20)), "ATALHOS", _pequeno);
            for (int k = 0; k < InventarioJogador.Atalhos; k++)
            {
                var a = Atalho(k);
                bool naMao = k == inventario.Escolhido.Value;
                bool alvo = _arrastando && a.Contains(mouse);
                Ret(a, FundoDoAtalho);
                if (alvo) Ret(a, new Color(0.98f, 0.82f, 0.36f, 0.3f));
                Moldura(a, Mathf.Max(1f, Mathf.Round((naMao ? 2 : 1) * u)), naMao ? Destaque : new Color(1f, 1f, 1f, 0.1f));
                ushort id = inventario.Atalho(k);
                var item = inventario.Do(id);
                bool arrastado = _arrastando && _apertou == Origem.Atalho && _atalhoApertado == k;
                var icone = inventario.IconeDe(item);
                if (icone != null)
                {
                    var antes = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, arrastado ? 0.3f : 1f);
                    GUI.DrawTexture(Encolher(a, 6 * u), icone, ScaleMode.ScaleToFit);
                    GUI.color = antes;
                }
                PorCor(_numero, naMao ? Destaque : TextoApagado);
                GUI.Label(new Rect(a.x + 4 * u, a.y + 1 * u, 20 * u, 18 * u), (k + 1).ToString(), _numero);
                if (a.Contains(mouse) && item != Item.Nada && !_arrastando) _dicaTexto = Maiuscula(Itens.Nome(item));
            }
        }

        void Grade(Vector2 mouse)
        {
            float u = _u, c = Celula * u;
            var g = Em(AreaDaGrade);
            Ret(Encolher(g, -4 * u), Painel);
            for (int y = 0; y < Linhas; y++)
                for (int x = 0; x < Colunas; x++)
                    Ret(new Rect(g.x + x * c + 1, g.y + y * c + 1, c - 2, c - 2), CorDaCelula);
            // onde o item arrastado cairia: verde se cabe, vermelho se não (a arma que sai da alça também precisa de
            // lugar no corpo)
            if (_arrastando && _apertou == Origem.Roupa) CelulaDaRoupaArrastada(mouse);
            else if (_arrastando && _apertou == Origem.Protecao) CelulaDaProtecaoArrastada(mouse);
            else if (_arrastando && _apertou == Origem.Mochila && inventario.Achar(_idApertado, out var caixa) && Itens.EmPilha(caixa.item)
                && ItemEm(mouse, out var outra, out var ro) && outra.id != caixa.id && outra.item == caixa.item)
            {
                // juntar duas pilhas do mesmo item (as caixas, do mesmo calibre)
                Ret(ro, inventario.PodeJuntar(caixa.id, outra.id) ? new Color(0.35f, 0.85f, 0.35f, 0.4f) : new Color(0.9f, 0.25f, 0.2f, 0.35f));
            }
            // (a revisão) o pneu da estante não ocupa a grade (vai para as mãos): sem o retângulo, que com os bolsos saía da grade
            else if (_arrastando && EstanteApertada(out var daEstante) && daEstante.item != Item.Pneu
                && CelulaDoArrasto(mouse, daEstante.item, _girado, out int ex, out int ey))
            {
                // um item da estante vindo para a mochila
                Ret(RetanguloNaGrade(ex, ey, InventarioJogador.TamanhoNaGrade(daEstante.item, _girado)),
                    inventario.Cabe(daEstante.item, _girado, ex, ey) ? new Color(0.35f, 0.85f, 0.35f, 0.3f) : new Color(0.9f, 0.25f, 0.2f, 0.35f));
            }
            else if (_arrastando && _apertou == Origem.Mochila && inventario.Achar(_idApertado, out var arrastado)
                && CelulaDoArrasto(mouse, arrastado.item, _girado, out int ax, out int ay))
            {
                bool cabe = inventario.PodeMover(arrastado.id, ax, ay, _girado);
                Ret(RetanguloNaGrade(ax, ay, InventarioJogador.TamanhoNaGrade(arrastado.item, _girado)),
                    cabe ? new Color(0.35f, 0.85f, 0.35f, 0.3f) : new Color(0.9f, 0.25f, 0.2f, 0.35f));
            }
            var lista = inventario.Mochila;
            for (int i = 0; i < lista.Count; i++)
            {
                var it = lista[i];
                var p = Posicao(it);
                var r = RetanguloNaGrade(p.x, p.y, InventarioJogador.TamanhoNaGrade(it.item, p.girado));
                bool sendoArrastado = _arrastando && _apertou == Origem.Mochila && _idApertado == it.id;
                DesenharItem(it, Encolher(r, 2 * u), p.girado, sendoArrastado ? 0.3f : 1f, it.id == _escolhido, r.Contains(mouse) && !_arrastando);
                if (r.Contains(mouse) && !_arrastando)
                {
                    _sobMouse = it.id;
                    _dicaTexto = Maiuscula(Itens.Nome(it.item)) + (Itens.ComUsos(it.item) ? $" ({TextoDosUsos(Itens.UsosQueSobram(it.desgaste))})"
                        : Itens.EmPilha(it.item) ? $" ({Itens.Quantos(it.item, it.qtd)} de {Itens.Pilha(it.item)})" : Itens.ComEstado(it.item) ? $" ({it.qtd}%)"
                        : Itens.EhRoupa(it.item) && it.desgaste > 0 ? $" (molhada: {it.desgaste}%)" : "");
                }
            }
            // o tamanho da grade: os bolsos ou a mochila vestida
            var mochila = inventario.MochilaVestida.Value;
            string legenda = mochila == Item.Nada
                ? $"Bolsos ({Colunas} × {Linhas}). Ache uma mochila para levar mais."
                : $"{Maiuscula(Itens.Nome(mochila))} ({Colunas} × {Linhas})";
            GUI.Label(Em(new Rect(AreaDaGrade.x, AreaDaGrade.yMax + 6, GradeMaxW, 20)), legenda, _pequeno);
        }

        /// <summary>
        /// Embaixo da grade: as dicas (o botão direito, G e R; as armas dos atalhos vão no corpo) e o aviso do que acabou
        /// de ser feito.
        /// </summary>
        void Rodape()
        {
            var a = AreaDoRodape;
            GUI.Label(Em(new Rect(a.x + 2, a.y, a.width, 20)), "Botão direito: opções   ·   G: largar   ·   R: girar", _texto);
            GUI.Label(Em(new Rect(a.x + 2, a.y + 24, a.width, 20)), "As armas dos atalhos 1, 2 e 3 ficam penduradas no corpo.", _pequeno);
            // o desmontar de agora (09/11/2026, a sucata): a barra, como a de segurar o E, no lugar do aviso
            if (inventario != null && inventario.Desmontando)
            {
                var barra = Em(new Rect(a.x + 2, a.y + 74, Mathf.Min(260f, a.width - 4), 7));
                Ret(barra, new Color(0f, 0f, 0f, 0.55f));
                Ret(new Rect(barra.x, barra.y, barra.width * inventario.ProgressoDoDesmontar, barra.height), new Color(0.95f, 0.85f, 0.45f, 0.95f));
                var antes = _texto.normal.textColor;
                PorCor(_texto, Destaque);
                GUI.Label(Em(new Rect(a.x + 2, a.y + 50, a.width, 22)), inventario.TextoDoDesmontar + " (fechar a mochila interrompe)", _texto);
                PorCor(_texto, antes);
                return;
            }
            // (26/11/2026, a pedido do Pedro: os textos cortados) até o fim do rodapé (3 linhas): o aviso comprido, como o do
            // desmontar com o Sucateiro, quebrava e a 2ª linha saía cortada na caixa de uma linha só
            Aviso(new Rect(a.x + 2, a.y + 50, a.width, 22), 58);
        }

        bool AvisoAtivo => _aviso != null && Time.unscaledTime <= _avisoAte;

        // o aviso do que foi feito (uma receita, uma desmontagem), por uns segundos. (26/11/2026, a pedido do Pedro: os textos
        // cortados) com a altura medida, até alturaMaxima (a 720p; 0, a da caixa): o que não cabe na letra do texto vai na
        // pequena, e o que nem nela couber fica nas linhas inteiras que cabem (a de baixo não sai cortada ao meio)
        void Aviso(Rect r, float alturaMaxima = 0f)
        {
            if (!AvisoAtivo) return;
            var e = Em(r);
            float maximo = (alturaMaxima > 0f ? alturaMaxima : r.height) * _u;
            _conteudoDoAviso.text = _aviso;
            var est = _texto.CalcHeight(_conteudoDoAviso, e.width) <= maximo ? _texto : _pequeno;
            float alto = est.CalcHeight(_conteudoDoAviso, e.width);
            if (alto > maximo) alto = Mathf.Max(est.lineHeight, Mathf.Floor(maximo / est.lineHeight) * est.lineHeight);
            e.height = Mathf.Max(e.height, alto);
            if (e.height > maximo) e.height = alto;
            var antes = est.normal.textColor;
            PorCor(est, Destaque);
            GUI.Label(e, _conteudoDoAviso, est);
            PorCor(est, antes);
        }

        // um item: o fundo pela espécie (arma, comida, água), o ícone (girado 90° no sentido do relógio, se o item está
        // girado), o atalho em que ele está e o pente
        void DesenharItem(ItemNaMochila it, Rect r, bool girado, float alfa, bool escolhido, bool sobMouse, bool daEstante = false)
        {
            float u = _u;
            var fundo = FundoDo(it.item);
            fundo.a *= alfa;
            Ret(r, fundo);
            if (sobMouse) Ret(r, new Color(1f, 1f, 1f, 0.07f));
            Moldura(r, Mathf.Max(1f, Mathf.Round(u)), new Color(1f, 1f, 1f, 0.12f * alfa));
            var icone = inventario.IconeDe(it);
            if (icone != null)
            {
                var antes = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alfa);
                var area = Encolher(r, 3 * u);
                if (girado)
                {
                    // o ícone deitado, no retângulo de lados trocados, girado em volta do meio
                    var matriz = GUI.matrix;
                    GUIUtility.RotateAroundPivot(90f, area.center);
                    GUI.DrawTexture(new Rect(area.center.x - area.height / 2f, area.center.y - area.width / 2f, area.height, area.width), icone, ScaleMode.ScaleToFit);
                    GUI.matrix = matriz;
                }
                else GUI.DrawTexture(area, icone, ScaleMode.ScaleToFit);
                GUI.color = antes;
            }
            // a raridade (o Plano_Saque.md da pasta de arte, a decisão 5): um filete da cor dela no canto de baixo, à esquerda
            if (Mundo.CatalogoDoSaque.RaridadeDo((int)it.item, out var raridade))
            {
                var cor = Mundo.CatalogoDoSaque.Cores[(int)raridade];
                cor.a = alfa;
                float g = Mathf.Max(2f, Mathf.Round(3 * u)), c = Mathf.Min(14 * u, r.width / 3f);
                Ret(new Rect(r.x + u, r.yMax - u - g, c, g), cor);
                Ret(new Rect(r.x + u, r.yMax - u - c, g, c), cor);
            }
            if (alfa < 1f) return;
            int atalho = daEstante ? -1 : inventario.LugarDoAtalho(it.id);
            if (atalho >= 0)
            {
                var b = new Rect(r.xMax - 16 * u, r.y + 2 * u, 14 * u, 14 * u);
                Ret(b, new Color(0f, 0f, 0f, 0.55f));
                PorCor(_numero, Destaque);
                GUI.Label(b, (atalho + 1).ToString(), new GUIStyle(_numero) { alignment = TextAnchor.MiddleCenter });
            }
            if (Itens.EhArma(it.item))
            {
                int cap = Armas.Dados(Itens.Arma(it.item)).capacidade;
                GUI.Label(new Rect(r.x, r.yMax - 17 * u, r.width - 4 * u, 16 * u), $"{(daEstante ? it.qtd : arma.MunicaoDe(it.id, it.item))}/{cap}", _direita);
            }
            else if (Itens.EhMunicao(it.item))
            {
                // o calibre em cima (as caixas são parecidas) e as balas embaixo, com uma faixa escura para ler
                var cal = Itens.NomeDoCalibre(Itens.CalibreDa(it.item));
                Ret(new Rect(r.x, r.y, r.width, 14 * u), new Color(0f, 0f, 0f, 0.45f));
                // (26/11/2026, a pedido do Pedro: os textos cortados) o calibre numa linha só, na maior letra que cabe na caixa
                // (12, 10 ou 9): na mochila grande e nas estantes a célula é estreita, e o "parafuso" (e, nas menores, o
                // "cal. 12" e o "prego") quebrava numa 2ª linha cortada. O "parafuso" que nem assim cabe vira "paraf."; onde
                // nada cabe (a caçamba), fica a dica do mouse, que diz o nome da caixa
                var caixaDoCalibre = new Rect(r.x + 2 * u, r.y - 1 * u, r.width - 2 * u, 15 * u);
                if (CalibreQueCabe(cal == "calibre 12" ? "cal. 12" : cal, caixaDoCalibre.width, out var estiloDoCalibre))
                    GUI.Label(caixaDoCalibre, _conteudoDoCalibre, estiloDoCalibre);
                Ret(new Rect(r.x, r.yMax - 15 * u, r.width, 15 * u), new Color(0f, 0f, 0f, 0.45f));
                GUI.Label(new Rect(r.x, r.yMax - 17 * u, r.width - 4 * u, 16 * u), it.qtd.ToString(), _direita);
            }
            else if (Itens.EmPilha(it.item))
            {
                // quantos há na pilha, embaixo
                int n = Itens.Quantos(it.item, it.qtd);
                if (n > 1)
                {
                    var t = new Rect(r.xMax - 22 * u, r.yMax - 15 * u, 22 * u, 15 * u);
                    Ret(t, new Color(0f, 0f, 0f, 0.5f));
                    GUI.Label(new Rect(r.x, r.yMax - 17 * u, r.width - 4 * u, 16 * u), n.ToString(), _direita);
                }
            }
            else if (Itens.ComEstado(it.item))
            {
                // o estado da peça embaixo, na cor dele
                Ret(new Rect(r.x, r.yMax - 15 * u, r.width, 15 * u), new Color(0f, 0f, 0f, 0.45f));
                var antes = _direita.normal.textColor;
                PorCor(_direita, Vehicles.PecasDoMotor.CorDoEstado(it.qtd));
                GUI.Label(new Rect(r.x, r.yMax - 17 * u, r.width - 4 * u, 16 * u), it.qtd + "%", _direita);
                PorCor(_direita, antes);
            }
            // o estado da arma gasta: a barra fina em cima (verde, amarela, vermelha)
            // (o spray, 05/11/2026: os usos que sobram, 3 de 5 = 60%)
            if ((Itens.ComDesgaste(it.item) || Itens.EhLanterna(it.item) || Itens.EhGalao(it.item) || Itens.ComUsos(it.item) || it.item == Item.Lampiao || it.item == Item.KitFogueira || Itens.EhArmadilha(it.item)) && it.desgaste > 0)
            {
                float f = Itens.ComUsos(it.item) ? Itens.UsosQueSobram(it.desgaste) / (float)Itens.UsosDoSpray : (100 - it.desgaste) / 100f;
                Ret(new Rect(r.x + 3 * u, r.y + 3 * u, (r.width - 24 * u), 4 * u), new Color(0f, 0f, 0f, 0.5f));
                Ret(new Rect(r.x + 3 * u, r.y + 3 * u, (r.width - 24 * u) * f, 4 * u),
                    f > 0.5f ? new Color(0.45f, 0.85f, 0.4f) : f > 0.3f ? new Color(0.95f, 0.8f, 0.3f) : new Color(1f, 0.38f, 0.3f));
            }
            if (escolhido) Moldura(r, Mathf.Max(1f, Mathf.Round(2 * u)), Destaque);
        }

        // (26/11/2026) o calibre na maior das 3 letras que cabe na largura (fica no _conteudoDoCalibre); o "parafuso" que não
        // cabe tenta o "paraf.". false: nada cabe
        bool CalibreQueCabe(string texto, float largura, out GUIStyle estilo)
        {
            for (int vez = 0; vez < 2; vez++)
            {
                _conteudoDoCalibre.text = texto;
                foreach (var e in _calibres)
                    if (e.CalcSize(_conteudoDoCalibre).x <= largura)
                    {
                        estilo = e;
                        return true;
                    }
                if (texto != "parafuso") break;
                texto = "paraf.";
            }
            estilo = null;
            return false;
        }

        // o fundo de cada espécie de item: as armas, a munição, as peças e as do saque
        static Color FundoDo(Item item)
        {
            if (Itens.EhArma(item) || Itens.EhBranca(item)) return FundoDeArma;
            if (Itens.EhMunicao(item)) return FundoDeMunicao;
            if (Itens.EhPeca(item)) return FundoDePeca;
            if (Itens.EhSinuca(item)) return FundoDaSinuca;
            if (Itens.EhRoupa(item)) return FundoDeRoupa;
            var l = Itens.Loot(item);
            if (l == null) return FundoDeEquipamento;
            return l.tipo == TipoDeLoot.Comida ? FundoDeComida : l.tipo == TipoDeLoot.Bebida ? FundoDeAgua : l.tipo == TipoDeLoot.Remedio ? FundoDeRemedio
                : l.tipo == TipoDeLoot.Construcao ? FundoDeConstrucao : FundoDeMaterial;
        }

        // (embaixo da barra RECEITAS | MELHORIAS, 10/11/2026: TelaDoInventario.Melhorias.cs)
        int ReceitasNaTela => _melhorias ? 0 : Mathf.FloorToInt((AreaDasReceitas.height - BarraDaCriar) / LinhaDaReceita);

        Rect LinhaDaReceitaNaTela(int i) => Em(new Rect(AreaDasReceitas.x, AreaDasReceitas.y + BarraDaCriar + i * LinhaDaReceita, AreaDasReceitas.width, LinhaDaReceita - 4));

        Rect BotaoDeCriar(Rect linha) => new Rect(linha.xMax - 84 * _u, linha.y + (linha.height - 30 * _u) / 2f, 76 * _u, 30 * _u);

        // a receita embaixo do mouse (e se no botão de criar)
        bool ReceitaEm(Vector2 m, out int receita, out bool noBotao)
        {
            receita = -1;
            noBotao = false;
            var vis = Visiveis();
            for (int i = 0; i < ReceitasNaTela && i + _rolagem < vis.Count; i++)
            {
                var l = LinhaDaReceitaNaTela(i);
                if (!l.Contains(m)) continue;
                receita = vis[i + _rolagem];
                noBotao = BotaoDeCriar(l).Contains(m);
                return true;
            }
            return false;
        }

        /// <summary>
        /// A aba Criar: uma linha por receita (o ícone do que sai, o nome, o que gasta, verde o que tem e vermelho o que
        /// falta, a ferramenta e a bancada) e o botão de criar, aceso quando dá. Embaixo, se há uma bancada perto.
        /// </summary>
        void Criar(Vector2 mouse)
        {
            float u = _u;
            Ret(Encolher(Em(AreaDasReceitas), -4 * u), Painel);
            // a barra RECEITAS | MELHORIAS (10/11/2026) e, nas melhorias, o painel delas
            BarraDasReceitas(mouse);
            if (_melhorias)
            {
                PainelDasMelhorias(mouse);
                return;
            }
            // (25/11/2026: só as receitas aprendidas; a escolhida que sumiu, como a da habilidade tirada, sai da escolha)
            var vis = Visiveis();
            if (_receita >= 0 && !vis.Contains(_receita)) _receita = -1;
            _rolagem = Mathf.Clamp(_rolagem, 0, Mathf.Max(0, vis.Count - ReceitasNaTela));
            var linha = new GUIStyle(_pequeno) { wordWrap = false, alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            if (vis.Count == 0)
            {
                var vazio = new GUIStyle(_texto) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                PorCor(vazio, TextoApagado);
                GUI.Label(Encolher(Em(new Rect(AreaDasReceitas.x, AreaDasReceitas.y + BarraDaCriar, AreaDasReceitas.width, 90)), 12 * u),
                    Bancada.Perto(inventario.transform.position) ? "Nenhuma receita ainda. Elas são aprendidas pegando os materiais: a madeira, o pano, a sucata..."
                    : "Nenhuma receita à mão ainda. Elas são aprendidas pegando os materiais (a madeira, o pano...); as da mesa de oficina aparecem perto dela.", vazio);
            }
            for (int i = 0; i < ReceitasNaTela && i + _rolagem < vis.Count; i++)
            {
                int k = vis[i + _rolagem];
                var rec = Receitas.Todas[k];
                var l = LinhaDaReceitaNaTela(i);
                bool pode = inventario.PodeCriar(rec, out _);
                Ret(l, k == _receita ? new Color(0f, 0f, 0f, 0.32f) : l.Contains(mouse) ? new Color(0f, 0f, 0f, 0.22f) : new Color(0f, 0f, 0f, 0.14f));
                if (k == _receita) Moldura(l, Mathf.Max(1f, Mathf.Round(2 * u)), Destaque);
                var caixa = new Rect(l.x + 4 * u, l.y + 2 * u, l.height - 4 * u, l.height - 4 * u);
                Ret(caixa, FundoDo(rec.resultado));
                var icone = inventario.IconeDe(rec.resultado);
                if (icone != null) GUI.DrawTexture(Encolher(caixa, 2 * u), icone, ScaleMode.ScaleToFit);
                float x = caixa.xMax + 8 * u;
                GUI.Label(new Rect(x, l.y + 2 * u, l.width, 20 * u), Maiuscula(Itens.Nome(rec.resultado)) + (rec.qtd > 1 ? $" ×{rec.qtd}" : ""), new GUIStyle(_texto) { fontStyle = FontStyle.Bold, wordWrap = false });
                // o que pede, em miniatura (11/11/2026, como os quadrados dos detalhes): o ícone com "tem/precisa" (vermelho
                // falta, verde dá), o combustível, a ferramenta e a habilidade (o ícone com a moldura da cor) e onde, até o
                // botão (o que não couber vira "..."); o mouse em cima dá o nome
                var b = BotaoDeCriar(l);
                float y = l.y + 23 * u, limite = b.x - 8 * u, li = 20 * u;
                _miudos.Clear();
                foreach (var g in inventario.GastaDe(rec))
                {
                    int tem = inventario.Quantos(g.item);
                    _miudos.Add((inventario.IconeDe(g.item), FundoDo(g.item), $"{tem}/{g.qtd}", tem >= g.qtd, $"{Maiuscula(Itens.Nome(g.item))}: tem {tem}, gasta {g.qtd}"));
                }
                if (rec.combustivel > 0)   // (o fogo, 11/11/2026)
                {
                    int cargas = inventario.CargasDeCombustivel;
                    var qual = inventario.Quantos(Item.Desinfetante) == 0 && cargas > 0 ? Item.Galao : Item.Desinfetante;
                    _miudos.Add((inventario.IconeDe(qual), FundoDo(qual), $"{cargas}/{rec.combustivel}", cargas >= rec.combustivel,
                                 $"Combustível: 1 álcool ou {FogoDoJogador.LitrosPorCarga:0.#} L de gasolina (tem {cargas}, gasta {rec.combustivel})"));
                }
                if (rec.ferramenta != Item.Nada)
                    _miudos.Add((inventario.IconeDe(rec.ferramenta), FundoDo(rec.ferramenta), null, inventario.Quantos(rec.ferramenta) > 0, $"{Maiuscula(Itens.Nome(rec.ferramenta))}: a ferramenta (não gasta)"));
                if (rec.habilidade >= 0)
                {
                    var h = (Habilidade)rec.habilidade;
                    bool sabe = Habilidades.Pontos(rede, h) >= rec.nivel;
                    _miudos.Add((IconeDaHabilidade(h, !sabe), new Color(0f, 0f, 0f, 0.35f), null, sabe, $"Habilidade: {Habilidades.Nome(h)}{(rec.nivel > 1 ? $", nível {rec.nivel}" : "")}"));
                }
                if (rec.oficina) _miudos.Add((null, default, "oficina", Bancada.PertoDaOficina(inventario.transform.position), "Na mesa de oficina (no bunker)"));
                else if (rec.bancada) _miudos.Add((null, default, "mesa", Bancada.Perto(inventario.transform.position), "Na mesa de oficina"));
                else if (rec.fogo) _miudos.Add((null, default, "fogo", InventarioJogador.FogoPerto(inventario.transform.position), "Perto de uma fogueira acesa"));
                float reticencias = linha.CalcSize(new GUIContent("...")).x;
                for (int p = 0; p < _miudos.Count; p++)
                {
                    var m = _miudos[p];
                    float largura = (m.icone != null ? li : 0f) + (m.texto != null ? (m.icone != null ? 3 * u : 0f) + linha.CalcSize(new GUIContent(m.texto)).x : 0f);
                    bool ultima = p == _miudos.Count - 1;
                    // a última precisa caber; as outras, com lugar para as reticências depois
                    if (x + largura + (ultima ? 0f : 10 * u + reticencias) > limite && !(ultima && x + largura <= limite))
                    {
                        PorCor(linha, TextoApagado);
                        GUI.Label(new Rect(x, y, reticencias + 4 * u, li), "...", linha);
                        break;
                    }
                    var area = new Rect(x, y, largura, li);
                    if (m.icone != null)
                    {
                        // um quadradinho como os da grade (o fundo da espécie do item); a ferramenta e a habilidade, que não
                        // têm número, com a moldura da cor
                        var ri = new Rect(x, y, li, li);
                        Ret(ri, m.fundo);
                        Moldura(ri, Mathf.Max(1f, Mathf.Round(u)), m.texto == null ? (m.ok ? NumeroDa : NumeroFalta) : new Color(1f, 1f, 1f, 0.14f));
                        GUI.DrawTexture(Encolher(ri, 1 * u), m.icone, ScaleMode.ScaleToFit);
                    }
                    if (m.texto != null)
                    {
                        PorCor(linha, m.ok ? NumeroDa : NumeroFalta);
                        float xt = x + (m.icone != null ? li + 3 * u : 0f);
                        GUI.Label(new Rect(xt, y, area.xMax - xt + 2 * u, li), m.texto, linha);
                    }
                    if (area.Contains(mouse)) _dicaTexto = m.dica;
                    x += largura + 10 * u;
                }
                // o botão
                Ret(b, pode ? (b.Contains(mouse) ? new Color(0.98f, 0.82f, 0.36f, 0.9f) : new Color(0.78f, 0.62f, 0.2f, 0.85f)) : new Color(0f, 0f, 0f, 0.3f));
                Moldura(b, Mathf.Max(1f, Mathf.Round(u)), new Color(1f, 1f, 1f, pode ? 0.3f : 0.08f));
                var estilo = new GUIStyle(_titulo) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(13 * u) };
                PorCor(estilo, pode ? new Color(0.1f, 0.09f, 0.07f) : TextoApagado);
                GUI.Label(b, "CRIAR", estilo);
            }
            // embaixo: a bancada (à esquerda) e, se há mais receitas que linhas, a dica de rolar (à direita). (26/11/2026, a
            // pedido do Pedro: os textos cortados) o aviso do que foi feito fica no lugar delas enquanto aparece, com até duas
            // linhas: embaixo delas, colado no fundo da janela, ele passava da borda e a 2ª linha saía cortada
            if (AvisoAtivo)
            {
                Aviso(new Rect(AreaDasReceitas.x + 2, AreaDasReceitas.yMax + 4, AreaDasReceitas.width, 34), 34);
                return;
            }
            if (vis.Count > ReceitasNaTela)
            {
                string rolar = _rolagem + ReceitasNaTela < vis.Count ? "role para ver mais ▼" : "▲ role para voltar";
                GUI.Label(Em(new Rect(AreaDasReceitas.x, AreaDasReceitas.yMax + 6, AreaDasReceitas.width - 2, 18)), rolar,
                    new GUIStyle(_pequeno) { alignment = TextAnchor.UpperRight });
            }
            bool perto = Bancada.Perto(inventario.transform.position);
            var aviso = new GUIStyle(_pequeno) { wordWrap = false };
            PorCor(aviso, perto ? Bom : TextoApagado);
            GUI.Label(Em(new Rect(AreaDasReceitas.x + 2, AreaDasReceitas.yMax + 6, AreaDasReceitas.width - 140, 18)),
                perto ? "Mesa de oficina perto: as receitas dela vêm primeiro." : "Longe de uma mesa de oficina: só o que se faz à mão.", aviso);
        }

        // os detalhes da receita escolhida (refeitos a pedido, 11/11/2026: o resumo encavalava na linha de baixo e o
        // combustível passava por baixo do "falta"): a foto do que sai (menor), o resumo com a altura medida, o que ela pede
        // em quadrados como os da grade (o ícone, "tem/precisa" no canto: vermelho falta, verde dá; o combustível; a
        // ferramenta, que não gasta) e, embaixo, onde e a habilidade, com a marca verde ou vermelha
        void DetalhesDaReceita(Receita rec, Rect nome, Rect foto, Rect det)
        {
            float u = _u;
            var mouse = MouseNaTela;
            NomeNaFaixa(new Rect(nome.x + 10 * u, nome.y, nome.width - 20 * u, nome.height), Maiuscula(Itens.Nome(rec.resultado)) + (rec.qtd > 1 ? $" ×{rec.qtd}" : ""), CorDoTexto);
            var imagem = inventario.FotoDe(rec.resultado);
            if (imagem == null) imagem = inventario.IconeDe(rec.resultado);
            if (imagem != null) GUI.DrawTexture(Encolher(foto, 8 * u), imagem, ScaleMode.ScaleToFit);
            float x = det.x + 12 * u, w = det.width - 24 * u, y = det.y + 10 * u;

            // o resumo: até 3 linhas na letra do texto; mais que isso, na pequena. (26/11/2026, a pedido do Pedro: os textos
            // cortados) o teto é de 6 linhas inteiras: o de 4,2 mostrava a ponta da 5ª (o resumo da mesa de oficina), cortada ao
            // meio, e a coluna da receita tem lugar (6 linhas, duas fileiras de quadrados e as duas linhas de baixo cabem)
            _conteudoDaReceita.text = Itens.Resumo(rec.resultado);
            var resumo = _texto;
            float alto = resumo.CalcHeight(_conteudoDaReceita, w);
            if (alto > resumo.lineHeight * 3.2f)
            {
                resumo = _pequeno;
                alto = Mathf.Min(resumo.CalcHeight(_conteudoDaReceita, w), resumo.lineHeight * 6f);
            }
            GUI.Label(new Rect(x, y, w, alto), _conteudoDaReceita, resumo);
            y += alto + 10 * u;

            // os quadrados: o que gasta, o combustível e a ferramenta
            _pedidos.Clear();
            foreach (var g in inventario.GastaDe(rec))
            {
                int tem = inventario.Quantos(g.item);
                string n = Maiuscula(Itens.Nome(g.item));
                _pedidos.Add((inventario.IconeDe(g.item), FundoDo(g.item), $"{tem}/{g.qtd}", tem >= g.qtd, n, null,
                              $"{n}: tem {tem}, gasta {g.qtd}"));
            }
            if (rec.combustivel > 0)
            {
                int cargas = inventario.CargasDeCombustivel;
                // o ícone do álcool; só com a gasolina de um galão, o do galão
                var qual = inventario.Quantos(Item.Desinfetante) == 0 && cargas > 0 ? Item.Galao : Item.Desinfetante;
                _pedidos.Add((inventario.IconeDe(qual), FundoDo(qual), $"{cargas}/{rec.combustivel}", cargas >= rec.combustivel, "Combustível", null,
                              $"Combustível: {(rec.combustivel > 1 ? $"{rec.combustivel}, cada um " : "")}1 álcool ou {FogoDoJogador.LitrosPorCarga:0.#} L de gasolina (tem {cargas})"));
            }
            if (rec.ferramenta != Item.Nada)
            {
                bool tem = inventario.Quantos(rec.ferramenta) > 0;
                string n = Maiuscula(Itens.Nome(rec.ferramenta));
                _pedidos.Add((inventario.IconeDe(rec.ferramenta), FundoDo(rec.ferramenta), null, tem, n, "NÃO GASTA",
                              $"{n}: a ferramenta, não gasta ({(tem ? "tem" : "não tem")})"));
            }
            int quantos = _pedidos.Count;
            _quadradosDosPedidos.Clear();
            if (quantos > 0)
            {
                int porLinha = quantos <= 5 ? quantos : Mathf.CeilToInt(quantos / 2f);
                float vao = 8 * u, lado = Mathf.Min(56 * u, (w - (porLinha - 1) * vao) / porLinha), passoY = lado + 20 * u;
                for (int i = 0; i < quantos; i++)
                {
                    int col = i % porLinha, lin = i / porLinha;
                    var p = _pedidos[i];
                    var q = new Rect(x + col * (lado + vao), y + lin * passoY, lado, lado);
                    _quadradosDosPedidos.Add(q);
                    QuadradoDoPedido(q, p.icone, p.fundo, p.numero, p.ok, p.nome, p.topo, p.dica, mouse);
                }
                y += Mathf.CeilToInt(quantos / (float)porLinha) * passoY + 6 * u;
            }

            // onde e a habilidade, com a marca (verde: já dá; vermelha: falta)
            bool lugarOk = rec.oficina ? Bancada.PertoDaOficina(inventario.transform.position)
                         : rec.bancada ? Bancada.Perto(inventario.transform.position)
                         : !rec.fogo || InventarioJogador.FogoPerto(inventario.transform.position);
            string lugar = rec.bancada ? "Na mesa de oficina" : rec.fogo ? "Perto de uma fogueira acesa" : "À mão, em qualquer lugar";
            LinhaComMarca(new Rect(x, y, w, 22 * u), lugar, lugarOk, null);
            y += 24 * u;
            if (rec.habilidade >= 0)
            {
                var h = (Habilidade)rec.habilidade;
                bool sabe = Habilidades.Pontos(rede, h) >= rec.nivel;
                string texto = $"{Habilidades.Nome(h)}{(rec.nivel > 1 ? $", nível {rec.nivel}" : "")} ({Habilidades.Nome(Habilidades.RamoDe(h))})";
                var linha = new Rect(x, y, w, 22 * u);
                LinhaComMarca(linha, texto, sabe, IconeDaHabilidade(h, !sabe));
                if (linha.Contains(mouse) && !sabe) _dicaTexto = "Aprenda na aba HABILIDADES (K)";
            }
        }

        // os quadrados dos detalhes da receita (refeitos a cada desenho)
        readonly List<(Texture icone, Color fundo, string numero, bool ok, string nome, string topo, string dica)> _pedidos =
            new List<(Texture, Color, string, bool, string, string, string)>();
        readonly GUIContent _conteudoDaReceita = new GUIContent();
        readonly List<Rect> _quadradosDosPedidos = new List<Rect>();

        /// <summary>Para o teste: o meio do quadrado <paramref name="i"/> dos detalhes da receita (já desenhados); (-1, -1): não há.</summary>
        public Vector2 PontoDoPedidoDeTeste(int i) => i >= 0 && i < _quadradosDosPedidos.Count ? _quadradosDosPedidos[i].center : new Vector2(-1f, -1f);
        // as miniaturas de cada linha da lista das receitas
        readonly List<(Texture icone, Color fundo, string texto, bool ok, string dica)> _miudos = new List<(Texture, Color, string, bool, string)>();
        GUIStyle _numeroDoPedido, _nomeDoPedido, _topoDoPedido;
        // o número do que falta e do que dá: mais fortes que o Bom e o Ruim do texto (ficam numa faixa escura)
        static readonly Color NumeroFalta = new Color(1f, 0.36f, 0.3f), NumeroDa = new Color(0.46f, 0.95f, 0.42f);

        /// <summary>O mouse da tela (o de teste, se houver: <see cref="MouseDeTeste"/>).</summary>
        Vector2 MouseNaTela => MouseDeTeste.x >= 0f ? MouseDeTeste : _ultimoMouse;

        // um quadrado do que a receita pede: o fundo e o ícone como na grade, o "tem/precisa" grande no canto de baixo
        // (vermelho falta, verde dá), a moldura vermelha no que falta, a faixa de cima ("NÃO GASTA", a ferramenta) e o nome
        // curto embaixo; o mouse em cima mostra a dica com o nome inteiro
        void QuadradoDoPedido(Rect r, Texture icone, Color fundo, string numero, bool ok, string nome, string topo, string dica, Vector2 mouse)
        {
            float u = _u;
            if (_numeroDoPedido == null || _numeroDoPedido.fontSize != Mathf.RoundToInt(15 * u))
            {
                _numeroDoPedido = new GUIStyle(_titulo) { fontSize = Mathf.RoundToInt(15 * u), alignment = TextAnchor.MiddleCenter, wordWrap = false };
                _nomeDoPedido = new GUIStyle(_pequeno) { fontSize = Mathf.RoundToInt(11 * u), alignment = TextAnchor.UpperCenter, wordWrap = false, clipping = TextClipping.Overflow };
                // (26/11/2026, a pedido do Pedro: os textos cortados) a letra 8: na 9, o "NÃO GASTA" (o machado das tábuas para
                // barricada) passava do quadrado e as pontas saíam cortadas
                _topoDoPedido = new GUIStyle(_pequeno) { fontSize = Mathf.RoundToInt(8 * u), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            }
            bool sob = r.Contains(mouse);
            Ret(r, fundo);
            if (sob) Ret(r, new Color(1f, 1f, 1f, 0.08f));
            if (icone != null) GUI.DrawTexture(Encolher(r, 4 * u), icone, ScaleMode.ScaleToFit);
            if (topo != null)
            {
                var faixa = new Rect(r.x, r.y, r.width, 13 * u);
                Ret(faixa, new Color(0f, 0f, 0f, 0.55f));
                PorCor(_topoDoPedido, CorDoTexto);
                GUI.Label(faixa, topo, _topoDoPedido);
            }
            if (numero != null)
            {
                var tamanho = _numeroDoPedido.CalcSize(new GUIContent(numero));
                var faixa = new Rect(r.xMax - tamanho.x - 8 * u, r.yMax - tamanho.y - 2 * u, tamanho.x + 8 * u, tamanho.y + 2 * u);
                Ret(faixa, new Color(0f, 0f, 0f, 0.62f));
                PorCor(_numeroDoPedido, ok ? NumeroDa : NumeroFalta);
                GUI.Label(faixa, numero, _numeroDoPedido);
            }
            // a moldura: vermelha no que falta, verde na ferramenta que tem, a da grade no resto
            float b = Mathf.Max(1f, Mathf.Round((ok && topo == null ? 1 : 2) * u));
            Moldura(r, b, !ok ? new Color(NumeroFalta.r, NumeroFalta.g, NumeroFalta.b, 0.9f) : topo != null ? new Color(NumeroDa.r, NumeroDa.g, NumeroDa.b, 0.85f) : new Color(1f, 1f, 1f, 0.14f));
            if (sob) Moldura(r, Mathf.Max(1f, Mathf.Round(u)), new Color(1f, 1f, 1f, 0.35f));
            PorCor(_nomeDoPedido, TextoApagado);
            GUI.Label(new Rect(r.x - 3 * u, r.yMax + 2 * u, r.width + 6 * u, 16 * u), Cortar(nome, _nomeDoPedido, r.width + 6 * u), _nomeDoPedido);
            if (sob) _dicaTexto = dica;
        }

        // uma linha com a marca na frente (✓ verde ou ✗ vermelha, desenhadas: a letra do jogo não tem esses sinais), o
        // ícone (a habilidade) e o texto
        void LinhaComMarca(Rect r, string texto, bool ok, Texture icone)
        {
            float u = _u, lado = 14 * u;
            Marca(new Rect(r.x + 1 * u, r.y + (r.height - lado) / 2f, lado, lado), ok);
            float x = r.x + lado + 8 * u;
            if (icone != null)
            {
                float li = r.height;
                GUI.DrawTexture(new Rect(x, r.y, li, li), icone, ScaleMode.ScaleToFit);
                x += li + 5 * u;
            }
            var est = new GUIStyle(_texto) { wordWrap = false, alignment = TextAnchor.MiddleLeft };
            PorCor(est, ok ? CorDoTexto : Ruim);
            GUI.Label(new Rect(x, r.y, r.xMax - x, r.height), Cortar(texto, est, r.xMax - x), est);
        }

        /// <summary>A marca de feito (✓) ou de falta (✗), desenhada com dois traços girados, no quadrado dado.</summary>
        internal static void Marca(Rect r, bool ok)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            var cor = ok ? NumeroDa : NumeroFalta;
            float e = Mathf.Max(2f, r.width * 0.2f);
            var antes = GUI.matrix;
            if (ok)
            {
                // o traço curto (descendo para a direita) e o longo (subindo para a direita), juntos embaixo
                var baixo = new Vector2(r.x + r.width * 0.4f, r.yMax - r.height * 0.18f);
                Traco(baixo, new Vector2(r.x + r.width * 0.06f, r.y + r.height * 0.5f), e, cor);
                Traco(baixo, new Vector2(r.xMax - r.width * 0.02f, r.y + r.height * 0.08f), e, cor);
            }
            else
            {
                Traco(new Vector2(r.x + r.width * 0.12f, r.y + r.height * 0.12f), new Vector2(r.xMax - r.width * 0.12f, r.yMax - r.height * 0.12f), e, cor);
                Traco(new Vector2(r.xMax - r.width * 0.12f, r.y + r.height * 0.12f), new Vector2(r.x + r.width * 0.12f, r.yMax - r.height * 0.12f), e, cor);
            }
            GUI.matrix = antes;
        }

        // um traço de a até b, com a espessura dada (um retângulo girado)
        static void Traco(Vector2 a, Vector2 b, float espessura, Color cor)
        {
            var antes = GUI.matrix;
            var d = b - a;
            float comprimento = d.magnitude + espessura * 0.5f, angulo = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var meio = (a + b) / 2f;
            GUIUtility.RotateAroundPivot(angulo, meio);
            Ret(new Rect(meio.x - comprimento / 2f, meio.y - espessura / 2f, comprimento, espessura), cor);
            GUI.matrix = antes;
        }

        /// <summary>O texto cortado com "…" para caber na largura (no estilo dado).</summary>
        /// <remarks>
        /// (26/11/2026, a revisão dos textos cortados: agora ele corre a cada quadro por item, nas linhas apertadas dos
        /// curativos da aba Corpo e nas fichas das MELHORIAS; o de antes criava um GUIContent e uma string a cada letra tirada,
        /// dezenas por linha. Um GUIContent guardado e a busca pelo meio: o mesmo resultado, o maior pedaço que cabe, com
        /// umas 6 medidas.)
        /// </remarks>
        internal static string Cortar(string s, GUIStyle estilo, float largura)
        {
            if (string.IsNullOrEmpty(s)) return s;
            _conteudoDoCortar.text = s;
            if (estilo.CalcSize(_conteudoDoCortar).x <= largura) return s;
            // o pedaço (de 2 a s.Length - 1 letras) cresce com as letras: a largura dele também, e o maior que cabe é o de antes
            string melhor = null;
            int de = 2, ate = s.Length - 1;
            while (de <= ate)
            {
                int n = (de + ate) / 2;
                string t = s.Substring(0, n).TrimEnd() + "…";
                _conteudoDoCortar.text = t;
                if (estilo.CalcSize(_conteudoDoCortar).x <= largura)
                {
                    melhor = t;
                    de = n + 1;
                }
                else ate = n - 1;
            }
            return melhor ?? "…";
        }

        static readonly GUIContent _conteudoDoCortar = new GUIContent();

        // as melhorias postas numa arma ("silenciador de garrafa PET (12 tiros) · mira de ferro ajustada"; a legenda da foto)
        static string NomesDasMelhorias(ulong b)
        {
            var nomes = new List<string>();
            foreach (var p in Melhorias.Postas(b))
            {
                string n = Itens.Nome(Melhorias.ItemDa(p));
                if (Melhorias.Duracao(p) > 0) n += $" ({Melhorias.Duracao(p) - Melhorias.TirosDoSilenciador(b)} tiros)";
                nomes.Add(n);
            }
            return string.Join("  ·  ", nomes);
        }

        // as receitas que gastam o item ("bandagem, corda e cama"; vazio: nenhuma). Desde 25/11/2026, só as que ele sabe
        string ServePara(Item item)
        {
            var nomes = new List<string>();
            for (int k = 0; k < Receitas.Todas.Length; k++)
            {
                if (inventario == null || !inventario.ConheceAReceita(k)) continue;
                var r = Receitas.Todas[k];
                foreach (var g in r.gasta)
                    if (g.item == item && !nomes.Contains(Itens.Nome(r.resultado))) nomes.Add(Itens.Nome(r.resultado));
            }
            return nomes.Count <= 1 ? (nomes.Count == 1 ? nomes[0] : "") : string.Join(", ", nomes.GetRange(0, nomes.Count - 1)) + " e " + nomes[nomes.Count - 1];
        }

        void Detalhes()
        {
            // a aba Corpo: a parte escolhida e os curativos da mochila (TelaDoInventario.Corpo.cs)
            if (_aba == Aba.Corpo)
            {
                ColunaDoCorpo(_ultimoMouse);
                return;
            }
            // a aba Habilidades: a árvore cobre a coluna; aqui, o quadro do nó debaixo do mouse (TelaDoInventario.Habilidades.cs)
            if (_aba == Aba.Habilidades)
            {
                ColunaDasHabilidades(_ultimoMouse);
                return;
            }
            // a aba Anotações: o caderno aberto cobre a coluna (TelaDoInventario.Anotacoes.cs)
            if (_aba == Aba.Anotacoes) return;
            float u = _u;
            var nome = Em(AreaDoNome);
            var foto = Em(AreaDaFoto);
            var det = Em(AreaDosDetalhes);
            // a receita (11/11/2026): a foto menor e os detalhes maiores, para os quadrados do que ela pede
            bool daReceita = _aba == Aba.Criar && _receita >= 0 && _receita < Receitas.Todas.Length;
            bool vestida = Vestido(_equipEscolhido) || RoupaEscolhida(out _) || ProtecaoEscolhida(out _);
            if (daReceita && !vestida)
            {
                foto = Em(AreaDaFotoDaReceita);
                det = Em(AreaDosDetalhesDaReceita);
            }
            // (26/11/2026, a pedido do Pedro: os textos cortados) o item da mochila, com os detalhes medidos antes: o que não
            // cabe embaixo da foto grande (as armas que se desmontam, os curativos, o resumo de várias linhas passavam do fundo
            // da janela) sobe o começo dos detalhes e a foto encolhe só o que precisa, até o tamanho da da receita; se nem assim
            // couber, o resumo vai na letra pequena
            var estiloDoResumo = _texto;
            if (!daReceita && !vestida && inventario.Achar(_escolhido, out var medido))
            {
                float precisa = AlturaDosDetalhes(medido, _texto, det.width) + 4f * u;
                if (precisa > det.height)
                {
                    float alto = Mathf.Min(precisa, AreaDosDetalhesDaReceita.height * u);
                    det = new Rect(det.x, det.yMax - alto, det.width, alto);
                    foto.height = det.y - (AreaDosDetalhes.y - AreaDaFoto.yMax) * u - foto.y;
                    if (precisa > alto) estiloDoResumo = _pequeno;
                }
            }
            Ret(nome, Painel);
            Ret(foto, Painel);
            Ret(det, Painel);
            if (Vestido(_equipEscolhido))
            {
                DetalhesDoEquipamento(_equipEscolhido, nome, foto, det);
                return;
            }
            if (RoupaEscolhida(out var lugarEscolhido))
            {
                DetalhesDaRoupaVestida(lugarEscolhido, nome, foto, det);
                return;
            }
            if (ProtecaoEscolhida(out var protecaoEscolhida))
            {
                DetalhesDaProtecaoVestida(protecaoEscolhida, nome, foto, det);
                return;
            }
            if (_aba == Aba.Criar && _receita >= 0 && _receita < Receitas.Todas.Length)
            {
                DetalhesDaReceita(Receitas.Todas[_receita], nome, foto, det);
                return;
            }
            if (!inventario.Achar(_escolhido, out var it))
            {
                GUI.Label(Encolher(nome, 10 * u), "—", _nome);
                GUI.Label(new Rect(foto.x, foto.center.y - 12 * u, foto.width, 24 * u), "Escolha um item da mochila", _centro);
                return;
            }
            var item = it.item;
            // o nome na cor da raridade, e ela escrita à direita (o Plano_Saque.md da pasta de arte, a decisão 5)
            if (Mundo.CatalogoDoSaque.RaridadeDo((int)item, out var raridade))
            {
                var cor = Mundo.CatalogoDoSaque.Cores[(int)raridade];
                PorCor(_raridade, cor);
                NomeNaFaixa(new Rect(nome.x + 10 * u, nome.y, nome.width - 100 * u, nome.height), Maiuscula(Itens.Nome(item)), cor);
                GUI.Label(new Rect(nome.x + 10 * u, nome.y, nome.width - 20 * u, nome.height), Mundo.CatalogoDoSaque.NomesDasRaridades[(int)raridade].ToUpperInvariant(), _raridade);
            }
            else NomeNaFaixa(new Rect(nome.x + 10 * u, nome.y, nome.width - 20 * u, nome.height), Maiuscula(Itens.Nome(item)), CorDoTexto);
            var imagem = inventario.FotoDe(it);
            if (imagem == null) imagem = inventario.IconeDe(it);
            // a arma de sucata com as melhorias (10/11/2026): a foto com as peças postas por cima
            var semLegenda = Encolher(foto, 10 * u);
            semLegenda.height -= 30 * u;
            if (PecasDasMelhorias.DesenharFoto(semLegenda, item, inventario.MelhoriasDe(it.id)))
            {
                var legenda = new GUIStyle(_pequeno) { alignment = TextAnchor.LowerCenter, wordWrap = true };
                GUI.Label(Encolher(foto, 6 * u), NomesDasMelhorias(inventario.MelhoriasDe(it.id)), legenda);
            }
            else if (imagem != null) GUI.DrawTexture(Encolher(foto, 10 * u), imagem, ScaleMode.ScaleToFit);

            // (26/11/2026, a pedido do Pedro: os textos cortados) o resumo com a altura medida: a caixa de uma linha cortava a 2ª
            // ao meio (o de quase todo item passa de uma linha). As linhas descem junto
            float x = det.x + 12 * u, w = det.width - 24 * u, y = det.y + 10 * u;
            _conteudoDoResumo.text = Itens.Resumo(item);
            float altoDoResumo = Mathf.Max(20 * u, estiloDoResumo.CalcHeight(_conteudoDoResumo, w));
            GUI.Label(new Rect(x, y, w, altoDoResumo), _conteudoDoResumo, estiloDoResumo);
            LinhasDoItem(it, x, y + altoDoResumo + 10 * u, w, det.yMax, false);
        }

        // (26/11/2026, a pedido do Pedro: os textos cortados) a altura que os detalhes do item pedem na coluna de largura dada (a
        // margem de cima, o resumo na letra dada e as linhas), para a coluna escolher a foto antes de desenhar
        float AlturaDosDetalhes(ItemNaMochila it, GUIStyle estiloDoResumo, float largura)
        {
            float u = _u, w = largura - 24 * u;
            _conteudoDoResumo.text = Itens.Resumo(it.item);
            float y = 10 * u + Mathf.Max(20 * u, estiloDoResumo.CalcHeight(_conteudoDoResumo, w)) + 10 * u;
            return LinhasDoItem(it, 0f, y, w, float.MaxValue, true);
        }

        /// <summary>
        /// As linhas dos detalhes do item (o rótulo à esquerda e o valor à direita, ou, comprido, embaixo dele), a partir de
        /// <paramref name="y"/>; devolve onde elas acabam. Medindo, só a altura, sem desenhar; a linha que passaria de
        /// <paramref name="fim"/> não é desenhada (26/11/2026: não fica mais em cima da borda da janela).
        /// </summary>
        float LinhasDoItem(ItemNaMochila it, float x, float y, float w, float fim, bool medir)
        {
            float u = _u, linha = 22 * u;
            var item = it.item;
            void Linha(string rotulo, string valor)
            {
                _conteudoDaLinha.text = rotulo;
                float cabe = w - _texto.CalcSize(_conteudoDaLinha).x - 12 * u;
                bool desenhar = !medir && y + linha <= fim;
                if (desenhar) GUI.Label(new Rect(x, y, w, linha), _conteudoDaLinha, _texto);
                _conteudoDaLinha.text = valor;
                if (_valorDaLinha.CalcSize(_conteudoDaLinha).x > cabe)
                {
                    // o valor comprido vai embaixo do rótulo, quebrando as linhas
                    float altura = _valorEmbaixo.CalcHeight(_conteudoDaLinha, w);
                    if (!medir && y + linha - 2 * u + altura <= fim) GUI.Label(new Rect(x, y + linha - 2 * u, w, altura), _conteudoDaLinha, _valorEmbaixo);
                    y += altura;
                }
                else if (desenhar) GUI.Label(new Rect(x, y, w, linha), _conteudoDaLinha, _valorDaLinha);
                if (!medir && y + linha <= fim) Ret(new Rect(x, y + linha - 3 * u, w, 1), new Color(1f, 1f, 1f, 0.07f));
                y += linha;
            }
            var t = Itens.Tamanho(item);
            if (Itens.EhArma(item))
            {
                // (com as melhorias postas na de sucata, 10/11/2026: o pente, o dano e a lista delas)
                ulong postas = inventario.MelhoriasDe(it.id);
                var d = arma.DadosCom(Itens.Arma(item), postas);
                Linha("Pente", $"{arma.MunicaoDe(it.id, item)} / {d.capacidade}");
                Linha("Munição", $"{Itens.NomeDoCalibre(d.calibre)}  ·  {inventario.BalasDe(d.calibre)} nas caixas");
                Linha("Dano", d.faixas != null && d.faixas.Length > 0 ? $"{Numero(d.faixas[0].dano)} de perto" : Numero(d.dano));
                Linha("Tiros por minuto", Mathf.RoundToInt(60f / d.intervalo).ToString());
                Linha("Recarga", d.cartuchoACartucho ? $"{Numero(d.tempoRecarga)} s por cartucho" : $"{Numero(d.tempoRecarga)} s");
            }
            else if (Melhorias.EhPeca(item))
            {
                // uma melhoria das armas de sucata (10/11/2026): onde vai, o que faz e, no silenciador, quantos tiros ainda dá
                var p = Melhorias.PecaDo(item);
                // (26/11/2026, a pedido do Pedro: os textos cortados) o rótulo curto e o lugar no valor (que vai embaixo, medido,
                // quando é comprido): o "Vai na pistola e na submetralhadora de sucata" inteiro no rótulo, numa caixa de uma
                // linha, quebrava e o "sucata" saía cortado
                Linha("Serve para", p == PecaDaMelhoria.Luneta ? "o rifle de sucata" : p == PecaDaMelhoria.CarregadorLongo ? "a pistola e a submetralhadora de sucata" : "as armas de sucata");
                Linha("Faz", Melhorias.Efeito(p));
                if (Melhorias.Duracao(p) > 0)
                    Linha("Ainda dá", $"{Melhorias.Duracao(p) - Melhorias.TirosDoDesgaste(p, it.desgaste)} tiros");
                Linha("Pôr", "na bancada: Criar > Melhorias");
            }
            else if (Protecao.EhPeca(item))
            {
                // a proteção de sucata (11/11/2026): o que ela cobre, quanto corta, o peso e o barulho, e onde vestir
                var lp = Protecao.LugarDe(item);
                Linha("Cobre", $"{Protecao.QueCobre(lp)}: −{Protecao.Corte(lp) * 100f:0}% do golpe");
                if (item == Item.Colete) Linha("Pesa", $"anda {Protecao.LentidaoDoColete * 100f:0}% mais devagar");
                if (item == Item.Colete || item == Item.Caneleiras)
                    Linha("Barulho", $"passos {(item == Item.Colete ? Protecao.PassosDoColete : Protecao.PassosDasCaneleiras) * 100f:0}% mais altos");
                Linha("Vestir", "no grupo PROTEÇÃO");
            }
            else if (Itens.EhMunicao(item))
            {
                var cal = Itens.CalibreDa(item);
                Linha("Balas", $"{it.qtd} de {Itens.MaxPorCaixa}");
                Linha("Calibre", Itens.NomeDoCalibre(cal));
                Linha("Serve para", Itens.ArmasDoCalibre(cal));   // (26/11/2026: "serve em a pistola" lia errado)
                Linha("Total na mochila", inventario.BalasDe(cal).ToString());
            }
            else if (Itens.EhPeca(item))
            {
                int k = Itens.IndiceDaPeca(item);
                if (item == Item.Macaco)
                {
                    Linha("Serve para", "levantar o carro");
                    Linha("Fica", "no porta-malas, com o estepe");
                }
                else if (Itens.EhChave(item))
                {
                    Linha("Serve para", item == Item.ChaveDoCupe ? "dar a partida no cupê" : item == Item.ChaveDaFatBoy ? "dar a partida na Fat Boy"
                        : item == Item.ChaveDaCross ? "dar a partida na moto cross" : item == Item.ChaveDaCaminhonete ? "dar a partida na caminhonete" : "dar a partida na perua");
                    Linha("Sem ela", "só com a ligação direta");
                }
                else if (item == Item.Pneu)
                {
                    Linha("Estado", $"{it.qtd}%");
                    Linha("Vai em", "uma roda do carro");
                    Linha("Efeito", Vehicles.PneusDoCarro.Efeito(it.qtd));
                }
                else
                {
                    Linha("Estado", $"{it.qtd}%");
                    Linha("Vai no capô", Vehicles.PecasDoMotor.Lugares[k]);
                    Linha("Efeito", Vehicles.PecasDoMotor.Efeito(k, it.qtd));
                }
            }
            else if (Itens.EhCaixaDeBolas(item))
            {
                Linha("Bolas", item == Item.CaixaDeBolas ? "as 16" : "nenhuma (estão numa mesa)");
                Linha("Na mesa de sinuca", item == Item.CaixaDeBolas ? "E: pôr as bolas" : "E: recolher as bolas");
            }
            else if (Itens.EhTaco(item))
            {
                Linha("Serve para", "jogar sinuca");
                Linha("Na mão, na mesa", "E: jogar");
            }
            else if (Itens.EhLoot(item))
            {
                var l = Itens.Loot(item);
                if (l.pilha > 1) Linha("Na pilha", $"{Itens.Quantos(item, it.qtd)} de {l.pilha}");
                if (l.fome != 0f) Linha("Fome", (l.fome > 0f ? "+" : "") + Numero(l.fome));
                if (l.sede != 0f) Linha("Sede", (l.sede > 0f ? "+" : "") + Numero(l.sede));
                // os curativos (05/11/2026): o que tratam e quanto levam, no lugar da vida e do "usar"
                if (PartesDoCorpo.EhTratamento(item)) LinhasDoTratamento(item, Linha);
                else
                {
                    if (l.vida > 0f) Linha("Vida", "+" + Numero(l.vida));
                    if (l.verbo != null) Linha(Maiuscula(l.verbo), l.mao >= 0 ? $"{Numero(l.tempoDeUso)} s na mão" : "pelo menu");
                }
                string serve = ServePara(item);
                if (serve.Length > 0) Linha("Serve para", serve);
            }
            if (Protecao.EhPeca(item)) Linha("Estado", Protecao.Estado(item, it.desgaste));
            else if (Itens.ComDesgaste(item))
                Linha("Estado", $"{100 - it.desgaste}%" + (it.desgaste >= 100 ? " (quebrada)" : it.desgaste >= Itens.DesgasteQueEmperra && Itens.EhArma(item) ? " (emperra)" : ""));
            if (Itens.EhLanterna(item)) Linha("Pilhas", it.desgaste >= 100 ? "acabaram (troque)" : $"{100 - it.desgaste}%");
            if (Itens.ComUsos(item)) Linha("Usos", $"{Mathf.Max(0, Itens.UsosQueSobram(it.desgaste))} de {Itens.UsosDoSpray}");
            if (item == Item.Tocha) Linha("Fogo", it.qtd == Itens.TochaApagada ? "apagada pela chuva (reacenda numa fogueira acesa)" : "acesa (só queima na mão)");
            LinhasDoFogo(it, Linha);   // o combustível do lampião e a lenha do kit (11/11/2026)
            LinhasDasArmadilhas(it, Linha);   // os usos e o que fazem (11/11/2026, a etapa 5a: TelaDoInventario.Armadilhas.cs)
            LinhasDoPeixe(it, Linha);   // o peixe pescado: o tamanho, o peso, a versão e o preço (28/11/2026: TelaDoInventario.Peixe.cs)
            if (Itens.EhGalao(item)) Linha("Gasolina", it.desgaste >= 100 ? "vazio" : $"{InventarioJogador.LitrosDe(it):0.#} de {Itens.LitrosDoGalao:0} L");
            var desmonta = Receitas.DesmontagemDe(item);
            if (desmonta != null) Linha(Maiuscula(desmonta.verbo), Receitas.Lista(ViraComBonus(desmonta)));
            if (!Itens.EhLoot(item)) Linha("Tamanho", $"{t.x} × {t.y}");
            return y;
        }

        /// <summary>
        /// O nome no alto da coluna da direita (26/11/2026, a pedido do Pedro: os textos cortados): o que quebra em duas linhas
        /// vai na letra menor (duas linhas da 19 não cabem nos 40 da faixa, e o alto e o pé das letras saíam cortados).
        /// </summary>
        void NomeNaFaixa(Rect caixa, string texto, Color cor)
        {
            _conteudoDoNome.text = texto;
            var est = _nome.CalcHeight(_conteudoDoNome, caixa.width) <= caixa.height ? _nome : _nomeMenor;
            PorCor(est, cor);
            GUI.Label(caixa, _conteudoDoNome, est);
            PorCor(est, CorDoTexto);
        }

        // a mochila ou o coldre vestido: o nome, a foto, o espaço que dá e quantas armas leva
        void DetalhesDoEquipamento(Item item, Rect nome, Rect foto, Rect det)
        {
            float u = _u;
            NomeNaFaixa(new Rect(nome.x + 10 * u, nome.y, nome.width - 20 * u, nome.height), Maiuscula(Itens.Nome(item)), CorDoTexto);
            var imagem = inventario.FotoDe(item);
            if (imagem == null) imagem = inventario.IconeDe(item);
            if (imagem != null) GUI.DrawTexture(Encolher(foto, 10 * u), imagem, ScaleMode.ScaleToFit);
            float x = det.x + 12 * u, w = det.width - 24 * u, y = det.y + 10 * u, linha = 22 * u;
            GUI.Label(new Rect(x, y, w, 20 * u), Itens.Resumo(item), _texto);
            y += 30 * u;
            void Linha(string rotulo, string valor)
            {
                GUI.Label(new Rect(x, y, w, linha), rotulo, _texto);
                GUI.Label(new Rect(x, y, w, linha), valor, new GUIStyle(_texto) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold });
                Ret(new Rect(x, y + linha - 3 * u, w, 1), new Color(1f, 1f, 1f, 0.07f));
                y += linha;
            }
            var e = Itens.EspacoDa(item);
            Linha("Espaço", $"{e.x} × {e.y}  (bolsos: {Itens.Bolsos.x} × {Itens.Bolsos.y})");
            y += 6 * u;
            GUI.Label(new Rect(x, y, w, 40 * u), "Para tirar: G, ou arraste para fora da janela.", _pequeno);
        }

        void Arrasto(Vector2 mouse)
        {
            if (!_arrastando) return;
            float u = _u;
            if (_apertou == Origem.Mochila && inventario.Achar(_idApertado, out var it))
            {
                var t = InventarioJogador.TamanhoNaGrade(it.item, _girado);
                // na medida da grade embaixo do mouse (a da estante tem outras células)
                float c = (_estante >= 0 && FormaAberta != null && CelulaNaEstante(mouse, it.item, _girado, out _, out _) ? CelulaDaEstante(FormaAberta) : Celula) * u;
                var r = new Rect(mouse - PegaPara(c), new Vector2(t.x * c, t.y * c));
                DesenharItem(it, Encolher(r, 2 * u), _girado, 0.85f, false, false);
                if (!Janela.Contains(mouse)) GUI.Label(new Rect(mouse.x + 14 * u, mouse.y - 20 * u, 160 * u, 20 * u), "soltar: largar no chão", _dica);
            }
            else if (_apertou == Origem.Equipamento)
            {
                var icone = inventario.IconeDe(_equipApertado);
                if (icone != null) GUI.DrawTexture(new Rect(mouse - _pega, new Vector2(54 * u, 54 * u)), icone, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(mouse.x + 14 * u, mouse.y - 20 * u, 200 * u, 20 * u),
                    Janela.Contains(mouse) ? "solte fora da janela para tirar" : "soltar: tirar e largar no chão", _dica);
            }
            else if (_apertou == Origem.Roupa) ArrastoDaRoupa(mouse);
            else if (_apertou == Origem.Protecao) ArrastoDaProtecao(mouse);
            else if (_apertou == Origem.Estante) ArrastoDaEstante(mouse);
            else if (_apertou == Origem.Atalho)
            {
                var icone = inventario.IconeDe(inventario[_atalhoApertado]);
                if (icone != null) GUI.DrawTexture(new Rect(mouse - _pega, new Vector2(AtalhoW * u, AtalhoH * u)), icone, ScaleMode.ScaleToFit);
                if (!AtalhoEm(mouse, out _)) GUI.Label(new Rect(mouse.x + 14 * u, mouse.y - 20 * u, 160 * u, 20 * u), "soltar: tirar do atalho", _dica);
            }
        }

        string _dicaTexto;

        // o nome do que está embaixo do mouse, ao lado dele
        void Dica(Vector2 mouse)
        {
            if (string.IsNullOrEmpty(_dicaTexto) || _arrastando)
            {
                _dicaTexto = null;
                return;
            }
            float u = _u;
            var tamanho = _dica.CalcSize(new GUIContent(_dicaTexto));
            var r = new Rect(mouse.x + 16 * u, mouse.y + 18 * u, tamanho.x + 14 * u, tamanho.y + 6 * u);
            if (r.xMax > Screen.width) r.x = mouse.x - r.width - 6 * u;
            Ret(r, new Color(0.07f, 0.07f, 0.065f, 0.94f));
            Moldura(r, Mathf.Max(1f, Mathf.Round(u)), Friso);
            GUI.Label(r, _dicaTexto, _dica);
            _dicaTexto = null;
        }

        // ------------------------------------------------------------------ ajudantes

        // a cor do texto em todos os estados do estilo: o rótulo debaixo do mouse usa o "hover", que ficava com a cor
        // padrão da Unity (o texto das receitas mudava de cor ao passar o mouse)
        internal static void PorCor(GUIStyle s, Color c)
        {
            s.normal.textColor = c;
            s.hover.textColor = c;
            s.active.textColor = c;
            s.focused.textColor = c;
        }

        internal static string Maiuscula(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
        /// <summary>"1 uso", "3 usos" (o spray antisséptico, 05/11/2026).</summary>
        internal static string TextoDosUsos(int n) => n == 1 ? "1 uso" : $"{Mathf.Max(0, n)} usos";
        static string Numero(float v) => v.ToString("0.#", Br);

        internal static Rect Encolher(Rect r, float d) => new Rect(r.x + d, r.y + d, r.width - 2 * d, r.height - 2 * d);

        internal static void Ret(Rect r, Color c)
        {
            var antes = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = antes;
        }

        internal static void Moldura(Rect r, float b, Color c)
        {
            Ret(new Rect(r.x, r.y, r.width, b), c);
            Ret(new Rect(r.x, r.yMax - b, r.width, b), c);
            Ret(new Rect(r.x, r.y, b, r.height), c);
            Ret(new Rect(r.xMax - b, r.y, b, r.height), c);
        }

        void Rotulo(Rect r, string texto, GUIStyle estilo) => GUI.Label(r, texto, estilo);

        // os rebites da borda: um em cada canto e outros ao longo dela, com um brilho em cima
        internal static void Rebites(Rect janela, float u)
        {
            var circulo = Circulo();
            float raio = 3.2f * u, d = 4f * u;
            void Rebite(float x, float y)
            {
                var antes = GUI.color;
                GUI.color = new Color(0.16f, 0.16f, 0.15f);
                GUI.DrawTexture(new Rect(x - raio, y - raio + 0.8f * u, 2 * raio, 2 * raio), circulo);
                GUI.color = new Color(0.42f, 0.42f, 0.39f);
                GUI.DrawTexture(new Rect(x - raio, y - raio, 2 * raio, 2 * raio), circulo);
                GUI.color = new Color(0.62f, 0.62f, 0.58f);
                GUI.DrawTexture(new Rect(x - raio * 0.45f, y - raio * 0.6f, raio * 0.8f, raio * 0.8f), circulo);
                GUI.color = antes;
            }
            int nx = Mathf.Max(2, Mathf.RoundToInt(janela.width / (110f * u)));
            for (int i = 0; i <= nx; i++)
            {
                float x = Mathf.Lerp(janela.x + d, janela.xMax - d, i / (float)nx);
                Rebite(x, janela.y + d);
                Rebite(x, janela.yMax - d);
            }
            int ny = Mathf.Max(2, Mathf.RoundToInt(janela.height / (110f * u)));
            for (int i = 1; i < ny; i++)
            {
                float y = Mathf.Lerp(janela.y + d, janela.yMax - d, i / (float)ny);
                Rebite(janela.x + d, y);
                Rebite(janela.xMax - d, y);
            }
        }

        internal static Texture2D Circulo()
        {
            if (_circulo != null) return _circulo;
            const int n = 32;
            _circulo = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Círculo", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    _circulo.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(n / 2f - r)));
                }
            _circulo.Apply();
            return _circulo;
        }

        void Estilos()
        {
            if (_titulo != null && Mathf.Approximately(_uDosEstilos, _u)) return;
            _uDosEstilos = _u;
            float u = _u;
            GUIStyle Estilo(int tamanho, FontStyle fonte, TextAnchor ancora, Color cor)
            {
                var s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(tamanho * u), fontStyle = fonte, alignment = ancora, wordWrap = true, clipping = TextClipping.Clip };
                PorCor(s, cor);
                s.padding = new RectOffset(0, 0, 0, 0);
                return s;
            }
            _titulo = Estilo(15, FontStyle.Bold, TextAnchor.MiddleLeft, CorDoTexto);
            _nome = Estilo(19, FontStyle.Bold, TextAnchor.MiddleLeft, CorDoTexto);
            _texto = Estilo(14, FontStyle.Normal, TextAnchor.UpperLeft, CorDoTexto);
            _pequeno = Estilo(12, FontStyle.Normal, TextAnchor.UpperLeft, TextoApagado);
            _centro = Estilo(12, FontStyle.Normal, TextAnchor.UpperCenter, TextoApagado);
            _direita = Estilo(11, FontStyle.Bold, TextAnchor.LowerRight, new Color(0.92f, 0.9f, 0.82f, 0.9f));
            _numero = Estilo(12, FontStyle.Bold, TextAnchor.UpperLeft, TextoApagado);
            _dica = Estilo(13, FontStyle.Bold, TextAnchor.MiddleCenter, CorDoTexto);
            _dica.wordWrap = false;
            _fechar = Estilo(18, FontStyle.Bold, TextAnchor.MiddleCenter, CorDoTexto);
            _raridade = Estilo(12, FontStyle.Bold, TextAnchor.MiddleRight, CorDoTexto);
            _raridade.wordWrap = false;
            // (26/11/2026, a pedido do Pedro: os textos cortados) duas linhas da 16 cabem na faixa do nome (40); as da 19, não
            _nomeMenor = Estilo(16, FontStyle.Bold, TextAnchor.MiddleLeft, CorDoTexto);
            _valorDaLinha = Estilo(14, FontStyle.Bold, TextAnchor.UpperRight, CorDoTexto);
            _valorDaLinha.wordWrap = false;
            _valorEmbaixo = Estilo(14, FontStyle.Bold, TextAnchor.UpperLeft, CorDoTexto);
            GUIStyle EstiloDoCalibre(int tamanho)
            {
                var s = Estilo(tamanho, FontStyle.Normal, TextAnchor.UpperLeft, TextoApagado);
                s.wordWrap = false;
                return s;
            }
            _calibres = new[] { EstiloDoCalibre(12), EstiloDoCalibre(10), EstiloDoCalibre(9) };
        }
    }
}
