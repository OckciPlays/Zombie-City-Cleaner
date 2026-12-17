using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.DiaZero;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O comércio da feira da pedreira (12/12/2026, a Parte C, lote 3, onda 2: o F11c, o projeto 13), o lado do
    /// AcampamentosDoMundo. O caminho escolhido (o projeto deixou o F11c escolher pelo código): <b>o comércio sem acampamento</b>
    /// (o caminho 1, com uma extensão pequena). A tela do comerciante não abria para quem não fosse de um acampamento (o
    /// Sobrevivente.Comercio pedia o grupo 1000 + a e a planta dele); o acampamento 2 (o caminho 2) mexeria no Quantos, no índice e no
    /// save dos acampamentos, num lote novo no Awake e traria gente nova, e o projeto pede os mesmos moradores. Então:
    ///  - a feira é o acampamento <see cref="AcampamentoDaFeira"/> (200: um índice sem planta, fora do Quantos, do save dos
    ///    acampamentos, das zonas seguras e do Hostil, que só vê de 0 a 30). O estoque dela fica na mesma NetworkList dos
    ///    acampamentos (as linhas com o acampamento 200), sem rede nova e sem subir a versão;
    ///  - o feirante é um morador da cidade do clã (o grupo 7100 + h) com o papel Comerciante e o índice 16 + a banca (o
    ///    <see cref="ComercioDaFeira"/>, que o Sobrevivente.Comercio pergunta primeiro: qualquer máquina, pela identidade);
    ///  - comprar e vender passam pelos Rpcs de hoje (o QuemNegocia acha o feirante; a categoria vem do <see cref="CategoriaDaBanca"/>);
    ///  - o estoque nasce pela semente (as regras de hoje: as armas e a munição reais quase nunca; o kit do muro só na serraria),
    ///    volta um pouco a cada amanhecer e vai no save do lote 3 (o Lote3Salvo.estoqueDaFeira: PedreiraDoMundo.Feira.cs).
    /// A feira vale com a Parte C ligada e a pedreira Conquistado (<see cref="FeiraAberta"/>); antes, o feirante não existe e o
    /// comércio não abre.
    /// </summary>
    public partial class AcampamentosDoMundo
    {
        /// <summary>O "acampamento" da feira: o índice do estoque e do comércio (sem planta; fora do Quantos).</summary>
        public const int AcampamentoDaFeira = 200;
        /// <summary>O índice (na identidade) do feirante da banca b é este mais b (os moradores usam 0 a 2: o posto na casa).</summary>
        public const int PrimeiraBancaNaIdentidade = 16;
        /// <summary>O nome da feira na tela do comerciante (o acampamento não tem planta).</summary>
        public const string NomeDaFeira = "A feira da pedreira (Crowley Quarry)";

        /// <summary>O que cada banca com feirante vende (e compra): a 0 os materiais (o clã é de obra), a 1 a munição.</summary>
        static readonly CategoriaDoComercio[] _categoriasDaFeira = { CategoriaDoComercio.Materiais, CategoriaDoComercio.Municao };

        /// <summary>Qualquer máquina: a feira vale (a Parte C ligada e a pedreira Conquistado).</summary>
        public static bool FeiraAberta => RegrasDaParteC.Ligada && PedreiraDoMundo.Conquistada;

        /// <summary>A categoria da banca b da feira (falso: a banca não tem feirante).</summary>
        public static bool CategoriaDaFeira(int banca, out CategoriaDoComercio c)
        {
            c = default;
            if (banca < 0 || banca >= _categoriasDaFeira.Length || !FeiraDaCidadeDoCla.ComFeirante(banca)) return false;
            c = _categoriasDaFeira[banca];
            return true;
        }

        /// <summary>
        /// Qualquer máquina (o Sobrevivente.Comercio pergunta primeiro): a identidade é de um feirante (um morador da cidade do clã
        /// com o papel Comerciante e o índice 16 + a banca) e a feira vale. O acampamento é o <see cref="AcampamentoDaFeira"/>.
        /// </summary>
        public static bool ComercioDaFeira(IdentidadeDoSobrevivente id, out int acampamento, out int banca, out CategoriaDoComercio categoria)
        {
            acampamento = AcampamentoDaFeira;
            banca = id.indice - PrimeiraBancaNaIdentidade;
            categoria = default;
            if (id.papel != PapelDoSobrevivente.Comerciante) return false;
            int g = id.grupo;
            if (g < MoradoresDaPedreira.GrupoDaPrimeiraCasa || g >= MoradoresDaPedreira.GrupoDaPrimeiraCasa + MoradoresDaPedreira.Casas) return false;
            if (!CategoriaDaFeira(banca, out categoria)) return false;
            return FeiraAberta;
        }

        /// <summary>O nome do acampamento sem planta (a tela do comerciante): a feira, ou nada.</summary>
        public static string NomeSemPlanta(int a) => a == AcampamentoDaFeira ? NomeDaFeira : "";

        /// <summary>A categoria da banca: a da feira, ou a da planta do acampamento (o ComprarRpc e o VenderRpc).</summary>
        static CategoriaDoComercio CategoriaDaBanca(PlantaDoAcampamento p, int a, int banca)
        {
            if (a == AcampamentoDaFeira) return CategoriaDaFeira(banca, out var c) ? c : default;
            return p.Bancas[banca].categoria;
        }

        /// <summary>
        /// No anfitrião (o QuemNegocia, para o acampamento da feira): o inventário de quem pede, se a feira vale e o feirante da
        /// banca está vivo a até 4,5 m dele e ninguém do clã está brigando com ele.
        /// </summary>
        InventarioJogador QuemNegociaNaFeira(RpcParams parametros, int banca)
        {
            if (!FeiraAberta || !CategoriaDaFeira(banca, out _)) return null;
            if (!NetworkManager.ConnectedClients.TryGetValue(parametros.Receive.SenderClientId, out var c) || c.PlayerObject == null) return null;
            var jogador = c.PlayerObject.transform.position;
            foreach (var s in Sobrevivente.Todos)
            {
                if (s == null || !s.IsSpawned || s.Morto || !ComercioDaFeira(s.Identidade.Value, out _, out int b, out _) || b != banca) continue;
                if ((s.transform.position - jogador).sqrMagnitude >= 4.5f * 4.5f) continue;
                // (o feirante ferido pelo jogador briga: o grupo da casa dele em combate fecha a banca até sair do combate)
                if (s.grupo != null && s.grupo.estado == EstadoDoGrupo.Combate && s.grupo.inimigo is JogadorRede) return null;
                return c.PlayerObject.GetComponent<InventarioJogador>();
            }
            return null;
        }

        // ------------------------------------------------------------------ o estoque da feira (no anfitrião)

        /// <summary>No anfitrião: a NetworkList tem as linhas da feira (a reposição da partida, o Restaurar e o OnNetworkSpawn a limpam).</summary>
        internal bool TemOEstoqueDaFeira()
        {
            foreach (var x in _estoque) if (x.acampamento == AcampamentoDaFeira) return true;
            return false;
        }

        /// <summary>
        /// No anfitrião: põe as linhas da feira na NetworkList: as do save (banca &lt;&lt; 16 | produto &lt;&lt; 8 | qtd), ou, sem elas,
        /// as da semente (a mesma regra do EncherOEstoque). As linhas que já estão lá não mudam. Devolve quantas entraram.
        /// </summary>
        internal int PorOEstoqueDaFeira(int[] salvo)
        {
            if (!IsServer) return 0;
            var tem = new HashSet<int>();
            foreach (var x in _estoque)
                if (x.acampamento == AcampamentoDaFeira) tem.Add((x.banca << 8) | x.produto);
            int n = 0;
            var doSave = new Dictionary<int, int>();
            if (salvo != null)
                foreach (int v in salvo)
                {
                    int banca = (v >> 16) & 0xFF, produto = (v >> 8) & 0xFF;
                    if (!CategoriaDaFeira(banca, out var c) || produto >= PrecosDosSobreviventes.Itens(c).Length) continue;
                    doSave[(banca << 8) | produto] = v & 0xFF;
                }
            for (int b = 0; b < _categoriasDaFeira.Length; b++)
            {
                if (!CategoriaDaFeira(b, out var categoria)) continue;
                var r = new System.Random(unchecked((Dados != null ? Dados.SementeDaPartida : 0) * 3571 + AcampamentoDaFeira * 911 + b * 37 + 5));
                var itens = PrecosDosSobreviventes.Itens(categoria);
                for (int i = 0; i < itens.Length; i++)
                {
                    // (a semente anda igual para todo produto, com ou sem o save: o produto que entrar depois no fim da lista
                    // recebe o mesmo que receberia num mundo novo)
                    int qtd = QtdNaBase(AcampamentoDaFeira, categoria, itens[i], QtdInicial(itens[i], r));
                    int chave = (b << 8) | i;
                    if (tem.Contains(chave)) continue;
                    if (doSave.TryGetValue(chave, out int salva)) qtd = salva;
                    _estoque.Add(new EstoqueDoComerciante { acampamento = AcampamentoDaFeira, banca = (byte)b, produto = (byte)i, qtd = (byte)Mathf.Clamp(qtd, 0, 255) });
                    n++;
                }
            }
            return n;
        }

        /// <summary>No anfitrião: o estoque da feira para o save (banca &lt;&lt; 16 | produto &lt;&lt; 8 | qtd); null sem as linhas.</summary>
        internal int[] CopiarOEstoqueDaFeira()
        {
            List<int> l = null;
            foreach (var x in _estoque)
            {
                if (x.acampamento != AcampamentoDaFeira) continue;
                l ??= new List<int>();
                l.Add((x.banca << 16) | (x.produto << 8) | x.qtd);
            }
            return l != null ? l.ToArray() : null;
        }

        /// <summary>No anfitrião: a reposição do amanhecer na feira (a mesma regra do Repor: até o máximo, 3 em 4 produtos, as reais não).</summary>
        internal int ReporAFeira()
        {
            if (!IsServer) return 0;
            int n = 0;
            for (int k = 0; k < _estoque.Count; k++)
            {
                var x = _estoque[k];
                if (x.acampamento != AcampamentoDaFeira || !CategoriaDaFeira(x.banca, out var categoria)) continue;
                var itens = PrecosDosSobreviventes.Itens(categoria);
                if (x.produto >= itens.Length || PrecosDosSobreviventes.SoCompra(itens[x.produto])) continue;
                int max = MaximoNaBase(AcampamentoDaFeira, categoria, itens[x.produto]);
                if (x.qtd >= max || Random.value > 0.75f) continue;
                x.qtd = (byte)Mathf.Min(max, x.qtd + Mathf.Max(1, Mathf.CeilToInt(max / 2f)));
                _estoque[k] = x;
                n++;
            }
            return n;
        }

        /// <summary>O estoque da feira no texto (a ação 220): por banca, os produtos com alguma coisa e quantos acabaram.</summary>
        internal string EstoqueDaFeiraNoTexto()
        {
            var sb = new StringBuilder();
            for (int b = 0; b < _categoriasDaFeira.Length; b++)
            {
                if (!CategoriaDaFeira(b, out var categoria)) continue;
                var itens = PrecosDosSobreviventes.Itens(categoria);
                int linhas = 0, acabaram = 0;
                var tem = new StringBuilder();
                foreach (var x in _estoque)
                {
                    if (x.acampamento != AcampamentoDaFeira || x.banca != b || x.produto >= itens.Length) continue;
                    linhas++;
                    if (x.qtd == 0) { acabaram++; continue; }
                    tem.Append(tem.Length == 0 ? "" : ", ").Append($"{Itens.Nome(itens[x.produto])} {x.qtd} ({PrecosDoDiaZero.Dinheiro(PrecoNaBase(AcampamentoDaFeira, categoria, itens[x.produto]))})");
                }
                sb.Append($"  banca {b} ({PrecosDosSobreviventes.Nome(categoria)}): {linhas} produtos, {acabaram} acabaram; {(tem.Length > 0 ? tem.ToString() : "nada")}\n");
            }
            return sb.ToString().TrimEnd('\n');
        }
    }
}
