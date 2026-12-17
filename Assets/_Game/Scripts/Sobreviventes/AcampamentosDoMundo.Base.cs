using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.DiaZero;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// As bases aliadas (11/12/2026, a Parte C, lote 2: o D7b; a North Shore e a serraria, com o estilo Cidadela), no anfitrião:
    ///  - <b>a portaria em degraus</b>: quem chega de fora a 25 m do portão ouve "Fica aí! Diz o que quer."; armado a 10 m, "Abaixa
    ///    essa arma, ou a conversa acaba aqui."; mirando num deles por 2 s, "Eu avisei." e a base fica hostil;
    ///  - <b>o fogo amigo</b> (o molde do AcampamentosDaMata.AoFerir): o primeiro acerto só avisa; o segundo em até 10 s, ou uma
    ///    morte, deixa a base hostil;
    ///  - <b>os pedidos</b> (o molde do AcampamentosDaMata.Pedidos, copiado): um aberto por vez; o primeiro no primeiro dia com a
    ///    Parte C ligada, o próximo 2 dias depois da entrega; a paga em dinheiro (1,5 × o preço de venda) e o XP da mata;
    ///  - <b>o recrutado da base</b>: um por base, para sempre (o convite é o do refúgio; aqui só a marca e o posto vazio);
    ///  - <b>o comércio</b>: a especialidade (0,8 do preço e o dobro do estoque), o ×1,25 da serraria na sobrevivência e o kit do
    ///    muro só na serraria.
    /// O estado da base fica na rede pelo SobreviventesDoMundo.Lote2 (o D0): o BaseAliadaNaRede, mudado pelo MudarABase.
    /// </summary>
    public partial class AcampamentosDoMundo
    {
        const float FicaAiACadaNaBase = 30f;        // a portaria: "Fica aí" no máximo a cada 30 s por jogador
        const float AbaixaArmaACadaNaBase = 8f;     // "Abaixa essa arma" no máximo a cada 8 s por jogador
        const float SaiDaPortariaA = 35f;           // longe disto do portão, o "Fica aí" pode voltar (na próxima chegada)
        const float MesmoDisparoNaBase = 0.25f;     // o fogo amigo: acertos mais juntos que isto são do mesmo disparo
        internal const float PertoParaFalarNaBase = 5f;   // a entrega: quem pede está a até 5 m de alguém vivo da base
        const int XpDaEntregaNaBase = 40;           // o XP da mata (AcampamentosDaMata.XpDaEntrega)

        // os pedidos de cada base (o tipo, o item, quantos), sorteados por igual (a seção 10.2 do projeto)
        static readonly (TipoDePedido tipo, Item item, int n)[] PedidosDaNorthShore =
        {
            (TipoDePedido.Comida, Item.Feijao, 4), (TipoDePedido.Comida, Item.Sopa, 3),
            (TipoDePedido.Remedio, Item.Antibiotico, 1), (TipoDePedido.Remedio, Item.Atadura, 3),
            (TipoDePedido.Item, Item.Pilhas, 4), (TipoDePedido.Item, Item.Pregos, 20),
        };
        static readonly (TipoDePedido tipo, Item item, int n)[] PedidosDaSerraria =
        {
            (TipoDePedido.Comida, Item.Comida, 6), (TipoDePedido.Remedio, Item.Atadura, 4),
            (TipoDePedido.Item, Item.Galao, 1), (TipoDePedido.Item, Item.Corda, 3),
        };

        // ------------------------------------------------------------------ o estado (estático, no anfitrião)

        // o fogo amigo: o Time.time do primeiro acerto, por acampamento
        static readonly Dictionary<int, float> _fogoAmigoNaBaseEm = new Dictionary<int, float>();
        // a portaria: por (acampamento, cliente) — quem já ouviu o "Fica aí" desta chegada e quando ouviu cada fala
        static readonly HashSet<(int, ulong)> _ficaAiNestaChegada = new HashSet<(int, ulong)>();
        static readonly Dictionary<(int, ulong), float> _ficaAiEm = new Dictionary<(int, ulong), float>();
        static readonly Dictionary<(int, ulong), float> _abaixaArmaEm = new Dictionary<(int, ulong), float>();
        // os pedidos e o recrutado: a próxima conferência (1 s) de cada acampamento
        static readonly Dictionary<int, float> _proximaConferenciaDaBase = new Dictionary<int, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAsBasesAoComecar() => ZerarAsBasesAliadas();

        // depois do SubsystemRegistration (que zera os ganchos da Parte C): a partida nova zera as bases
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void OuvirAPartidaDasBases()
        {
            GanchosDaParteC.AoComecarAPartida -= ZerarAsBasesAliadas;
            GanchosDaParteC.AoComecarAPartida += ZerarAsBasesAliadas;
        }

        static void ZerarAsBasesAliadas()
        {
            _fogoAmigoNaBaseEm.Clear();
            _ficaAiNestaChegada.Clear();
            _ficaAiEm.Clear();
            _abaixaArmaEm.Clear();
            _proximaConferenciaDaBase.Clear();
        }

        // ------------------------------------------------------------------ quem é base aliada (qualquer máquina)

        /// <summary>O lugar BaseAliada ativo do acampamento a (a North Shore, a serraria), ou null.</summary>
        internal static LugarDaParteC LugarDaBaseAliada(int a) => a >= 0 ? SobreviventesDoMundo.BaseAliadaDoAcampamento(a) : null;

        /// <summary>O acampamento a é uma base aliada com o estilo Cidadela agora (o EstiloDe do D7a).</summary>
        internal static bool CidadelaAgora(int a) => a >= 0 && EstiloDe(a) == EstiloDoAcampamento.Cidadela;

        static bool BaseEhASerraria(int a)
        {
            var l = LugarDaBaseAliada(a);
            return l != null && l.Nome == LugaresDaParteC.NomeDaSerraria;
        }

        /// <summary>A categoria é a especialidade da base aliada a (a North Shore: munição e sobrevivência; a serraria: materiais).</summary>
        internal static bool EspecialidadeDaBase(int a, CategoriaDoComercio c)
        {
            if (!CidadelaAgora(a)) return false;
            var l = LugarDaBaseAliada(a);
            if (l == null) return false;
            if (l.Nome == LugaresDaParteC.NomeDaNorthShore) return c == CategoriaDoComercio.Municao || c == CategoriaDoComercio.Sobrevivencia;
            if (l.Nome == LugaresDaParteC.NomeDaSerraria) return c == CategoriaDoComercio.Materiais;
            return false;
        }

        /// <summary>A especialidade, em palavras (o F1 e a conversa).</summary>
        internal static string NomeDaEspecialidade(int a)
        {
            var l = LugarDaBaseAliada(a);
            if (l == null) return "nenhuma";
            return l.Nome == LugaresDaParteC.NomeDaSerraria ? "materiais" : "munição e sobrevivência";
        }

        static bool KitDoMuroNaBase(Item item) => item == Item.MuroDeToras || item == Item.PortaoDeToras;

        // ------------------------------------------------------------------ o comércio (qualquer máquina: o preço; o anfitrião: o estoque)

        /// <summary>
        /// O preço de compra na banca (a categoria c) do acampamento a: o de hoje × 0,8 na especialidade da cidadela × 1,25 na
        /// serraria, só na sobrevivência. O antibiótico parte dos $100 fixos. A venda não muda. Igual nas duas máquinas.
        /// </summary>
        public static int PrecoNaBase(int a, CategoriaDoComercio c, Item item)
        {
            int preco = PrecosDosSobreviventes.PrecoDeCompra(item);
            if (!CidadelaAgora(a)) return preco;
            float f = 1f;
            if (EspecialidadeDaBase(a, c)) f *= RegrasDoLote2.EspecialidadeDesconto;
            var mundo = MundoDeLakewood.Instancia;
            if (mundo != null && mundo.NaSobrevivencia && BaseEhASerraria(a)) f *= RegrasDoLote2.PrecoDaSerrariaNaSobrevivencia;
            return Mathf.Approximately(f, 1f) ? preco : Mathf.Max(1, Mathf.RoundToInt(preco * f));
        }

        /// <summary>
        /// O estoque inicial na base (o EncherOEstoque e o CompletarOEstoque): o kit do muro só na serraria; o dobro na
        /// especialidade (menos o que é só compra: as armas e a munição reais).
        /// </summary>
        static int QtdNaBase(int a, CategoriaDoComercio c, Item item, int qtd)
        {
            if (KitDoMuroNaBase(item) && !BaseEhASerraria(a)) return 0;
            if (PrecosDosSobreviventes.SoCompra(item) || !EspecialidadeDaBase(a, c)) return qtd;
            return Mathf.Min(byte.MaxValue, qtd * RegrasDoLote2.EspecialidadeEstoque);
        }

        /// <summary>O máximo do estoque na base (o Repor): 0 para o kit do muro fora da serraria; o dobro na especialidade.</summary>
        static int MaximoNaBase(int a, CategoriaDoComercio c, Item item)
        {
            if (KitDoMuroNaBase(item) && !BaseEhASerraria(a)) return 0;
            int max = PrecosDosSobreviventes.Maximo(item);
            if (EspecialidadeDaBase(a, c)) max *= RegrasDoLote2.EspecialidadeEstoque;
            return Mathf.Min(byte.MaxValue, max);
        }

        // ------------------------------------------------------------------ o tique (do VigiarAMira, a cada 0,2 s, no anfitrião)

        // os pedidos e o recrutado (a cada 1 s) e a portaria (a cada chamada) da base aliada a
        void NaBaseAliada(int a, float passo)
        {
            if (!IsServer || a < 0 || a >= _estados.Count) return;
            var l = LugarDaBaseAliada(a);
            if (l == null) return;
            float agora = Time.time;
            if (!_proximaConferenciaDaBase.TryGetValue(a, out float proxima) || agora >= proxima)
            {
                _proximaConferenciaDaBase[a] = agora + 1f;
                try { PedidosDaBase(a, l); }
                catch (System.Exception ex) { Debug.LogException(ex); }
            }
            var e = _estados[a];
            if (e.grupo == null || Hostil(a) || !CidadelaAgora(a)) return;
            var p = Planta(a);
            if (p != null) PortariaDaBase(a, l, p, e);
        }

        // ------------------------------------------------------------------ a portaria em degraus

        void PortariaDaBase(int a, LugarDaParteC l, PlantaDoAcampamento p, Estado e)
        {
            float agora = Time.time;
            var portao = p.Mundo(p.Portao);
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.AlvoValido || !j.Criado) continue;
                var pos = j.transform.position;
                var chave = (a, j.OwnerClientId);
                float d = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(portao.x, portao.z));
                // dentro da cerca, a mira de hoje (o VigiarAMira); longe do portão, a próxima chegada ouve o "Fica aí" de novo
                if (p.Dentro(pos) || d > SaiDaPortariaA)
                {
                    _ficaAiNestaChegada.Remove(chave);
                    continue;
                }
                if (d <= RegrasDoLote2.PortariaPerto && CarrosQuebradosDoMundo.Armado(j))
                {
                    if (_abaixaArmaEm.TryGetValue(chave, out float antes) && agora - antes < AbaixaArmaACadaNaBase) continue;
                    _abaixaArmaEm[chave] = agora;
                    _ficaAiNestaChegada.Add(chave);   // (quem chegou armado já foi parado)
                    FalaDaPortaria(e, portao, Frase.AbaixaArma, "Abaixa essa arma, ou a conversa acaba aqui.");
                    Debug.Log($"[Portaria] {l.Nome}: \"Abaixa essa arma\" para {NomeNaPortaria(j)} a {d:0} m.");
                    continue;
                }
                if (d > RegrasDoLote2.PortariaLonge || _ficaAiNestaChegada.Contains(chave)) continue;
                if (_ficaAiEm.TryGetValue(chave, out float ultimo) && agora - ultimo < FicaAiACadaNaBase) continue;
                _ficaAiNestaChegada.Add(chave);
                _ficaAiEm[chave] = agora;
                FalaDaPortaria(e, portao, Frase.FicaAi, "Fica aí! Diz o que quer.");
                Debug.Log($"[Portaria] {l.Nome}: \"Fica aí\" para {NomeNaPortaria(j)} a {d:0} m.");
            }
        }

        // o guarda do portão (o vivo mais perto dele; sem guarda, quem estiver mais perto) fala, e a legenda vai para todos (o
        // LegendaRpc não tem alvo; à noite é um jogador só)
        static void FalaDaPortaria(Estado e, Vector3 portao, Frase frase, string legenda)
        {
            var quem = GuardaDoPortao(e, portao);
            if (quem == null) return;
            quem.Falar(frase, true);
            var mundo = MundoDeLakewood.Instancia;
            if (mundo != null && mundo.IsSpawned) mundo.LegendaRpc("Guarda", legenda, 4f);
        }

        static Sobrevivente GuardaDoPortao(Estado e, Vector3 portao)
        {
            if (e.grupo == null) return null;
            Sobrevivente guarda = null, qualquer = null;
            float menorGuarda = float.MaxValue, menor = float.MaxValue;
            foreach (var m in e.grupo.membros)
            {
                if (m == null || m.Morto) continue;
                float d = (m.transform.position - portao).sqrMagnitude;
                if (d < menor)
                {
                    menor = d;
                    qualquer = m;
                }
                if (m.Identidade.Value.papel == PapelDoSobrevivente.Guarda && d < menorGuarda)
                {
                    menorGuarda = d;
                    guarda = m;
                }
            }
            return guarda != null ? guarda : qualquer;
        }

        static string NomeNaPortaria(JogadorRede j) => TratarOAmigo.NomeDe(j) ?? "um jogador";

        /// <summary>
        /// Do VigiarAMira (no anfitrião), com o jogador mirando em alguém da base há 'tempo' segundos: na cidadela, a 1 s o
        /// "Abaixa essa arma"; a 2 s, "Eu avisei." e a base fica hostil (true: o VigiarAMira para). Fora da cidadela, falso (a
        /// mira de hoje).
        /// </summary>
        bool MiraNaCidadela(int a, JogadorRede j, Sobrevivente mirado, float tempo)
        {
            if (mirado == null || j == null || a < 0 || a >= _estados.Count || !CidadelaAgora(a)) return false;
            var e = _estados[a];
            float agora = Time.time;
            if (tempo < RegrasDoLote2.MiraHostil)
            {
                if (tempo >= RegrasDoLote2.MiraHostil * 0.5f && agora >= e.proximaFalaDaMira)
                {
                    e.proximaFalaDaMira = agora + 6f;
                    mirado.Falar(Frase.AbaixaArma, true);
                }
                return false;
            }
            mirado.Falar(Frase.EuAvisei, true);
            var mundo = MundoDeLakewood.Instancia;
            if (mundo != null && mundo.IsSpawned) mundo.LegendaRpc("Guarda", "Eu avisei.", 4f);
            e.mirando.Clear();
            Debug.Log($"[Portaria] {LugarDaBaseAliada(a)?.Nome}: {NomeNaPortaria(j)} mirou num deles por {tempo:0.0} s: \"Eu avisei\" (hostil).");
            TornarHostil(a, j);
            return true;
        }

        // ------------------------------------------------------------------ o fogo amigo (do Sobrevivente.FerirNaCidadela)

        /// <summary>
        /// No anfitrião: um jogador acertou alguém da cidadela. Não hostil e sem morte: o primeiro acerto só avisa; o segundo em até
        /// 10 s (fora do mesmo disparo) deixa hostil. A morte, ou a base já hostil: o TornarHostil de hoje.
        /// </summary>
        internal void FogoAmigoNaBase(int a, JogadorRede quem, bool morreu)
        {
            if (!IsServer || quem == null || a < 0) return;
            string nome = LugarDaBaseAliada(a)?.Nome ?? $"acampamento {a}";
            if (Hostil(a) || morreu)
            {
                if (!Hostil(a)) Debug.Log($"[Portaria] {nome}: {NomeNaPortaria(quem)} matou alguém da base (hostil).");
                _fogoAmigoNaBaseEm.Remove(a);
                TornarHostil(a, quem);
                return;
            }
            float agora = Time.time;
            bool avisado = _fogoAmigoNaBaseEm.TryGetValue(a, out float antes);
            if (avisado && agora - antes < MesmoDisparoNaBase) return;
            if (avisado && agora - antes <= RegrasDoLote2.TempoDoFogoAmigo)
            {
                Debug.Log($"[Portaria] {nome}: fogo amigo de {NomeNaPortaria(quem)} (segundo acerto: hostil).");
                _fogoAmigoNaBaseEm.Remove(a);
                TornarHostil(a, quem);
                return;
            }
            _fogoAmigoNaBaseEm[a] = agora;
            // quem reclama: a pessoa da base mais perto de quem atirou (o Ferir não diz quem foi ferido)
            var ferido = MaisPertoNaBase(a, quem.transform.position);
            if (ferido != null) ferido.Falar(Frase.CuidadoComAMira, true);
            quem.Inventario?.AvisarDono("Cuidado com a mira: eles estão do seu lado.");
            Debug.Log($"[Portaria] {nome}: fogo amigo de {NomeNaPortaria(quem)} (aviso).");
        }

        Sobrevivente MaisPertoNaBase(int a, Vector3 p)
        {
            var g = Grupo(a);
            if (g == null) return null;
            Sobrevivente melhor = null;
            float menor = float.MaxValue;
            foreach (var m in g.membros)
            {
                if (m == null || m.Morto) continue;
                float d = (m.transform.position - p).sqrMagnitude;
                if (d >= menor) continue;
                menor = d;
                melhor = m;
            }
            return melhor;
        }

        // ------------------------------------------------------------------ os pedidos (no anfitrião)

        // a cada 1 s por base: o recrutado que saiu e o pedido novo (o primeiro no primeiro dia ligado; depois, 2 dias depois da
        // entrega). Só depois do save do lote 2 aplicado (antes, o MudarABase ignora)
        void PedidosDaBase(int a, LugarDaParteC l)
        {
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null || !sdm.IsServer || !sdm.Lote2Aplicado || !RegrasDaParteC.Ligada) return;
            if (!SobreviventesDoMundo.BaseAliada(l.Indice, out var b)) return;
            bool mudou = false;
            ConferirORecrutadoDaBase(a, l, ref b, ref mudou);
            if (!b.TemPedido && !Hostil(a))
            {
                int hoje = RegrasDaParteB.Hoje;
                // (fechado, o diaDoPedido é o dia da entrega; o relógio que voltou não trava o próximo)
                int entregue = Mathf.Min(b.diaDoPedido, hoje);
                if (b.pedidos == 0 || hoje >= entregue + RegrasDoLote2.DiasEntrePedidos)
                {
                    SortearOPedidoDaBase(l, ref b, hoje);
                    mudou = true;
                    Debug.Log($"[Pedidos da base] {l.Nome}: aberto {(Item)b.item} × {b.quantos} (dia {hoje}).");
                }
            }
            if (mudou) sdm.MudarABase(b);
        }

        void SortearOPedidoDaBase(LugarDaParteC l, ref BaseAliadaNaRede b, int hoje)
        {
            var tabela = l.Nome == LugaresDaParteC.NomeDaSerraria ? PedidosDaSerraria : PedidosDaNorthShore;
            int semente = Dados != null ? Dados.SementeDaPartida : 0;
            var r = new System.Random(unchecked(semente * 7349 + l.Indice * 104729 + b.pedidos * 613 + hoje * 31 + 11));
            var (tipo, item, n) = tabela[r.Next(tabela.Length)];
            b.pedido = (byte)tipo;
            b.item = (ushort)item;
            b.quantos = (byte)n;
            b.diaDoPedido = (ushort)Mathf.Clamp(hoje, 0, ushort.MaxValue);
        }

        /// <summary>A paga do pedido: 1,5 × o preço de venda de quantos itens novos ele pediu.</summary>
        static int PagaDoPedidoDaBase(Item item, int quantos)
        {
            int venda = Mathf.Max(1, Mathf.FloorToInt(PrecosDosSobreviventes.PrecoDeCompra(item) * PrecosDosSobreviventes.FracaoDaVenda));
            return Mathf.Max(1, Mathf.RoundToInt(RegrasDoLote2.PagaDoPedido * venda * quantos));
        }

        /// <summary>
        /// No anfitrião (o EntregarNaBase do Rpc, e o F1 com 'doF1': sem tirar do inventário): quem está perto entrega o pedido
        /// aberto da base. O que está na mão não conta. Devolve a resposta (para o Responder).
        /// </summary>
        internal string EntregarNaBaseAliada(LugarDaParteC l, JogadorRede j, InventarioJogador inv, Sobrevivente quemOuve, bool doF1)
        {
            var sdm = SobreviventesDoMundo.Instancia;
            if (!IsServer || l == null || sdm == null || !sdm.Lote2Aplicado) return "Agora não.";
            int a = l.Acampamento;
            if (Hostil(a) || !SobreviventesDoMundo.BaseAliada(l.Indice, out var b)) return "Agora não.";
            var item = (Item)b.item;
            if (!b.TemPedido || item == Item.Nada || b.quantos == 0) return "Está tudo certo por agora. Volta daqui a uns dias.";
            if (!doF1)
            {
                if (inv == null) return "Agora não.";
                int total = inv.Quantos(item);
                int naMao = 0;
                if (inv.NaMao == item && inv.Achar(inv.IdNaMao, out var it)) naMao = Itens.Quantos(item, it.qtd);
                int n = Mathf.Max(0, total - naMao);
                if (n < b.quantos)
                    return total >= b.quantos
                        ? "Esse aí na sua mão você está usando. Guarda na mochila e me passa."
                        : $"Ainda não. A gente precisa de {Itens.ComNumero(item, b.quantos)}, e você tem {n}.";
                if (!inv.GastarItem(item, b.quantos)) return "Agora não.";
            }
            int quantos = b.quantos;
            int paga = PagaDoPedidoDaBase(item, quantos);
            if (inv != null)
            {
                inv.Pagar(paga);
                inv.GanharXp(XpDaEntregaNaBase, "base aliada ajudada");
                inv.AvisarDono($"Pedido entregue: {PrecosDoDiaZero.Dinheiro(paga)}.");
            }
            b.pedidos = (byte)Mathf.Min(RegrasDoLote2.PedidosNoMaximo, b.pedidos + 1);
            b.pedido = RegrasDoLote2.SemPedido;
            b.item = 0;
            b.quantos = 0;
            b.diaDoPedido = (ushort)Mathf.Clamp(RegrasDaParteB.Hoje, 0, ushort.MaxValue);   // (fechado: o dia da entrega)
            sdm.MudarABase(b);
            if (quemOuve != null) quemOuve.Falar(Frase.Agradecido, true);
            Debug.Log($"[Pedidos da base] {l.Nome}: entregue {Itens.ComNumero(item, quantos)} por {(j != null ? NomeNaPortaria(j) : "ninguém")} "
                      + $"({b.pedidos}º; ${paga}){(doF1 ? " (F1: sem tirar do inventário)" : "")}.");
            return "Isso vai ajudar muito. Toma, é justo.";
        }

        // ------------------------------------------------------------------ o recrutado da base (no anfitrião)

        /// <summary>Do ConvidarDaBase (o Rpc, depois do convite do refúgio): confere agora se alguém da base saiu.</summary>
        internal void ConferirOConviteDaBase(int a)
        {
            var sdm = SobreviventesDoMundo.Instancia;
            var l = LugarDaBaseAliada(a);
            if (!IsServer || l == null || sdm == null || !sdm.Lote2Aplicado || a >= _estados.Count) return;
            if (!SobreviventesDoMundo.BaseAliada(l.Indice, out var b)) return;
            bool mudou = false;
            ConferirORecrutadoDaBase(a, l, ref b, ref mudou);
            if (mudou) sdm.MudarABase(b);
        }

        // o candidato da base que saiu para o refúgio (o convite de hoje, ou a vaga que abriu): recrutou = 1 e o posto dele fica
        // vazio (o bit dos mortos: a mesma pessoa não nasce de novo na base). Com o recrutado fora, quem ainda esperava vaga na
        // mesma base perde a chance (um por base, para sempre)
        void ConferirORecrutadoDaBase(int a, LugarDaParteC l, ref BaseAliadaNaRede b, ref bool mudou)
        {
            var sdm = SobreviventesDoMundo.Instancia;
            var lista = sdm != null ? sdm.Candidatos : null;
            if (lista == null || a < 0 || a >= _estados.Count) return;
            var e = _estados[a];
            for (int k = 0; k < lista.Count; k++)
            {
                var c = lista[k];
                if (c.chave.origem != OrigemDoNpc.Base || c.chave.lugar != a || c.estado != (byte)EstadoDoCandidato.Saiu) continue;
                long bit = 1L << Mathf.Clamp(c.chave.indice, 0, 63);
                if ((e.mortos & bit) == 0) e.mortos |= bit;
                if (b.recrutou != 0) continue;
                b.recrutou = 1;
                mudou = true;
                Debug.Log($"[Pedidos da base] {l.Nome}: o recrutado saiu: {RefugioDoMundo.NomeDe(c)}.");
            }
            if (b.recrutou == 0) return;
            for (int k = 0; k < lista.Count; k++)
            {
                var c = lista[k];
                if (c.chave.origem != OrigemDoNpc.Base || c.chave.lugar != a || c.estado != (byte)EstadoDoCandidato.Esperando) continue;
                c.estado = (byte)EstadoDoCandidato.Perdido;
                lista[k] = c;
                Debug.Log($"[Pedidos da base] {l.Nome}: {RefugioDoMundo.NomeDe(c)} esperava vaga, mas a base já mandou o recrutado dela: candidato perdido.");
            }
        }

        // ------------------------------------------------------------------ o F1 (as ações 123 e 124; MenuDoDesenvolvedor.Lugares.D7b.cs)

        /// <summary>A base aliada (o acampamento) mais perto do ponto, a distância ao meio dela e o lugar; -1 sem nenhuma.</summary>
        internal int BaseAliadaMaisPerto(Vector3 ponto, out float distancia, out LugarDaParteC lugar)
        {
            distancia = float.MaxValue;
            lugar = null;
            int melhor = -1;
            for (int a = 0; a < Quantos; a++)
            {
                var l = LugarDaBaseAliada(a);
                var p = l != null ? Planta(a) : null;
                if (p == null) continue;
                float d = Vector2.Distance(new Vector2(ponto.x, ponto.z), p.Lugar.Centro);
                if (d >= distancia) continue;
                distancia = d;
                melhor = a;
                lugar = l;
            }
            return melhor;
        }

        /// <summary>No anfitrião (a ação 123): entrega o pedido aberto da base (sem tirar do inventário); sem pedido, abre um agora.</summary>
        internal string PedidoPeloF1(int a, LugarDaParteC l, JogadorRede quem)
        {
            var sdm = SobreviventesDoMundo.Instancia;
            if (!IsServer || l == null || sdm == null) return "Sem a base.";
            if (!sdm.Lote2Aplicado) return "O save do lote 2 ainda não entrou (a Parte C desligada?).";
            if (!SobreviventesDoMundo.BaseAliada(l.Indice, out var b)) return $"{l.Nome}: fora da lista das bases.";
            if (!b.TemPedido)
            {
                SortearOPedidoDaBase(l, ref b, RegrasDaParteB.Hoje);
                sdm.MudarABase(b);
                Debug.Log($"[Pedidos da base] {l.Nome}: aberto {(Item)b.item} × {b.quantos} (dia {RegrasDaParteB.Hoje}; F1).");
                return $"{l.Nome}: não havia pedido; aberto {Itens.ComNumero((Item)b.item, b.quantos)}. A ação de novo entrega.";
            }
            string fala = EntregarNaBaseAliada(l, quem, quem != null ? quem.Inventario : null, MaisPertoNaBase(a, quem != null ? quem.transform.position : Vector3.zero), true);
            return $"{l.Nome}: {fala}";
        }

        /// <summary>A linha do F1 (qualquer máquina): a base mais perto do ponto.</summary>
        internal string LinhaDaBaseAliada(Vector3 ponto)
        {
            int a = BaseAliadaMaisPerto(ponto, out float d, out var l);
            if (a < 0) return "D7b: nenhuma base aliada no mundo.";
            string pedido = "fora da rede";
            if (SobreviventesDoMundo.BaseAliada(l.Indice, out var b))
                pedido = (b.TemPedido ? $"aberto {Itens.ComNumero((Item)b.item, b.quantos)} (dia {b.diaDoPedido})" : $"nenhum (o último no dia {b.diaDoPedido})")
                         + $", {b.pedidos} entregue(s){(b.recrutou != 0 ? ", recrutou" : "")}";
            return $"D7b: {l.Nome} a {d:0} m: {(CidadelaAgora(a) ? "cidadela" : "comum")}, {(Hostil(a) ? "hostil" : "amiga")}; "
                   + $"especialidade {NomeDaEspecialidade(a)}; pedido {pedido}.";
        }
    }

    public partial class SobreviventesDoMundo
    {
        // (11/12/2026, a Parte C, lote 2: o D7b) os corpos dos 2 Rpcs da conversa das bases (o D0 declara; o AcampamentosDoMundo.Base
        // faz). Toda saída responde: o cliente nunca fica no "...".

        partial void EntregarNaBase(int lugar, ulong quem)
        {
            var acampamentos = AcampamentosDoMundo.Instancia;
            var l = LugarDoRegistroDaBase(lugar);
            if (acampamentos == null || l == null)
            {
                Responder(quem, "Agora não.");
                return;
            }
            var inv = QuemFalaNaBase(quem, l.Acampamento, out var j, out var perto);
            if (inv == null)
            {
                Responder(quem, "Chega mais perto para conversar.");
                return;
            }
            Responder(quem, acampamentos.EntregarNaBaseAliada(l, j, inv, perto, false));
        }

        partial void ConvidarDaBase(int lugar, int semente, ulong quem)
        {
            // (o convite em si é o do refúgio, ConviteRpc, que chega antes; aqui só a marca do recrutado da base)
            var l = LugarDoRegistroDaBase(lugar);
            if (l != null) AcampamentosDoMundo.Instancia?.ConferirOConviteDaBase(l.Acampamento);
        }

        static LugarDaParteC LugarDoRegistroDaBase(int lugar)
        {
            var reg = RegistroDosLugares;
            if (reg == null || lugar < 0 || lugar >= reg.Count) return null;
            var l = reg[lugar];
            return l != null && l.Ativo && l.Tipo == TipoDoLugarC.BaseAliada && l.Acampamento >= 0 ? l : null;
        }

        // quem pede: o inventário dele, se está a até 5 m de uma pessoa viva da base (o molde do QuemFalaNaMata)
        InventarioJogador QuemFalaNaBase(ulong clienteId, int a, out JogadorRede jogador, out Sobrevivente maisPerto)
        {
            jogador = null;
            maisPerto = null;
            var m = AcampamentosDoMundo.Instancia;
            if (m == null || NetworkManager == null) return null;
            if (!NetworkManager.ConnectedClients.TryGetValue(clienteId, out var cliente) || cliente.PlayerObject == null) return null;
            var g = m.Grupo(a);
            if (g == null) return null;
            var onde = cliente.PlayerObject.transform.position;
            float menor = AcampamentosDoMundo.PertoParaFalarNaBase;
            foreach (var s in g.membros)
            {
                if (s == null || s.Morto) continue;
                float d = Vector3.Distance(s.transform.position, onde);
                if (d >= menor) continue;
                menor = d;
                maisPerto = s;
            }
            if (maisPerto == null) return null;
            jogador = cliente.PlayerObject.GetComponent<JogadorRede>();
            return cliente.PlayerObject.GetComponent<InventarioJogador>();
        }
    }

    public partial class Sobrevivente
    {
        // (11/12/2026, a Parte C, lote 2: o D7b) o fogo amigo na cidadela (o D6a declara e chama do Ferir): com o estilo Cidadela,
        // o AcampamentosDoMundo.FogoAmigoNaBase decide (o aviso, ou hostil) e o Ferir não deixa hostil na hora. No acampamento
        // comum, tratado fica falso (o hostil de hoje).
        partial void FerirNaCidadela(JogadorRede autor, bool morreu, ref bool tratado)
        {
            if (autor == null || acampamento < 0 || !AcampamentosDoMundo.CidadelaAgora(acampamento)) return;
            var m = AcampamentosDoMundo.Instancia;
            if (m == null) return;
            tratado = true;
            m.FogoAmigoNaBase(acampamento, autor, morreu);
        }
    }
}
