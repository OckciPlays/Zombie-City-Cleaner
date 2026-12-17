using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Salvar
{
    /// <summary>
    /// Quando o mundo salva (02/11/2026, a pedido: "as 3 opções são boas e deveriam estar no jogo"; escolhido ao criar o
    /// mundo): sozinho a cada 5 minutos e ao sair, só ao sair da partida, ou só dormindo (na cama, na casa da família).
    /// </summary>
    public enum ModoDeSalvar : byte { Automatico, AoSair, Dormindo }

    /// <summary>
    /// O modo de jogo do Lakewood (10/12/2026, o Docs/32-Os-Dois-Modos-e-o-Mapa.md, a pedido do Pedro: "Modo campanha" e "Modo
    /// sobrevivência"), escolhido no Novo jogo: a campanha é o D0, as missões e o bunker; a sobrevivência pula tudo isso e é só
    /// viver no mapa. Os saves e os personagens de antes são da campanha (o 0).
    /// </summary>
    public enum ModoDeJogo : byte { Campanha, Sobrevivencia }

    /// <summary>
    /// O mundo salvo, no computador de quem hospeda (<c>Application.persistentDataPath/Mundos/&lt;id&gt;.json</c>): o pedido
    /// (a semente, o tamanho, o nome e a versão do gerador), o modo de salvar, o dia e a hora, o clima, o que está no chão,
    /// os carros, as construções, a mobília aberta, os sustos já dados e onde cada personagem estava. O mapa sai da semente
    /// (é gerado de novo); o resto vem daqui (<see cref="Salvamento"/>). As mochilas são de cada jogador
    /// (<see cref="PersonagemSalvo"/>).
    /// </summary>
    [Serializable]
    public class MundoSalvo
    {
        public int versao = 1;
        public string id, nome;
        public int semente, tamanho, versaoDoGerador;
        /// <summary>
        /// Um jogo do Lakewood (12/11/2026, o mapa fixo: a parte 8 do "O jogo do mundo sorteado no Lakewood"): a semente é a da
        /// partida (os bichos, os grupos, o que sobrou nos carros); o tamanho e a versão do gerador não contam. O Continuar de
        /// cada cena mostra só os dela.
        /// </summary>
        public bool lakewood;
        /// <summary>
        /// As posições do Lakewood já estão no mundo com a origem no meio do mapa (16/11/2026, <c>OrigemDeLakewood</c>). Um save
        /// do Lakewood de antes vem com falso: ao ser lido, as posições dele vão para o mundo novo, uma vez
        /// (<see cref="MigrarAOrigemDoLakewood"/>). As chaves do saque, das portas e dos móveis continuam as mesmas.
        /// </summary>
        public bool origemNoMeio;
        public int modo;
        /// <summary>O fogo amigo, escolhido ao criar o mundo (03/11/2026).</summary>
        public bool fogoAmigo;
        /// <summary>
        /// A chave do cupê já foi posta no mundo (04/11/2026; marcada quando ela aparece: no mundo novo, com os carros, ou ao
        /// carregar). Falso num save de antes dela: ao carregar, ela aparece uma vez no chão da sala do bunker.
        /// </summary>
        public bool chaveDoCupe;
        /// <summary>
        /// As motos e as chaves delas já foram postas no mundo (06/11/2026). Falso num save de antes delas: ao carregar, elas
        /// aparecem uma vez perto da partida (e as chaves, no chão da sala).
        /// </summary>
        public bool motos;
        /// <summary>O caiaque já foi posto no lago (06/11/2026). Falso num save de antes dele: ao carregar, ele aparece uma vez.</summary>
        public bool caiaque;
        /// <summary>
        /// A caminhonete e a chave dela já foram postas no mundo (15/11/2026: o carro da família no mundo novo). Falso num
        /// save de antes dela: ao carregar, ela aparece uma vez numa vaga livre da garagem (ou no pátio) e a chave no chão da sala.
        /// </summary>
        public bool caminhonete;
        /// <summary>A primeira missão depois dos 5 anos (retomar a Woodcreek e consertar a caminhonete) já foi cumprida (24/11/2026).</summary>
        public bool primeiraMissao;
        /// <summary>
        /// A fase da campanha e a submissão da vez (25/11/2026, o caderno das missões: World.FaseDaCampanha). -1 num save de
        /// antes dele: a campanha sai da <see cref="primeiraMissao"/>.
        /// </summary>
        public int faseDaCampanha = -1, passoDaCampanha;
        /// <summary>A campanha começou pelo Dia 0 (25/11/2026): as anotações da mochila mostram o Dia 0 e a fuga riscados.</summary>
        public bool campanhaComDiaZero;
        /// <summary>
        /// A fase do bunker (o tutorial do Gus) aconteceu neste mundo (25/11/2026, a revisão): as anotações da mochila só a
        /// mostram então. Falso num save de antes do caderno (ele foi direto para o Capitão); num save de hoje sem ela, o
        /// <see cref="campanhaComDiaZero"/> diz que houve (World.MundoDeLakewood.RestaurarACampanha).
        /// </summary>
        public bool campanhaComOBunker;
        /// <summary>O modo de jogo (10/12/2026, o Docs/32: <see cref="ModoDeJogo"/>); 0, a campanha, num save de antes.</summary>
        public int modoDeJogo;
        /// <summary>
        /// Os veículos do mapa da sobrevivência que já nasceram neste mundo (10/12/2026, a etapa 3 do Docs/32: um bit por
        /// lugar, World.LakewoodNaCena.VeiculosDoMapa.cs); 0 num save de antes.
        /// </summary>
        public int veiculosDoMapa;
        /// <summary>
        /// (25/11/2026, o save do Dia 0: o jogo grava no Dia 0 e na fuga, e o Continuar volta neles) A carteira de cada
        /// jogador no Dia 0, pela chave do personagem (o clientId muda de uma sessão para outra). Vazia fora da época de antes
        /// e num save de antes disso. Escrita pelo DiaZeroDaPartida.ParaSalvar.
        /// </summary>
        public List<CarteiraSalva> carteirasDoDia = new List<CarteiraSalva>();
        /// <summary>(25/11/2026, o save do Dia 0) O que cada jogador comprou no Dia 0 (a conta do "Compre recursos" e os limites por jogador).</summary>
        public List<CompraSalva> comprasDoDia = new List<CompraSalva>();
        /// <summary>(25/11/2026, o save do Dia 0) A chave da caminhonete já foi posta na mesa da sala (não pôr outra).</summary>
        public bool chaveDoDiaPosta;
        /// <summary>(25/11/2026, o save do Dia 0) A fuga já passou tudo de cada um para o armazém da garagem (não passar de novo).</summary>
        public bool fugaGuardouOArmazem;
        /// <summary>(25/11/2026, o save do Dia 0) O que não coube no armazém na fuga (vai para o chão da garagem nos 5 anos).</summary>
        public List<ItemForaDoArmazem> foraDoArmazem = new List<ItemForaDoArmazem>();
        /// <summary>Onde os caiaques ficaram (06/11/2026).</summary>
        public List<CaiaqueSalvo> caiaques = new List<CaiaqueSalvo>();
        public string criadoEm, salvoEm;
        public int dia = 1;
        public float hora = 8f;
        /// <summary>Já foi salvo uma vez (tem o estado). Falso no mundo que acabou de ser criado.</summary>
        public bool temEstado;
        public TempoSalvo tempo = new TempoSalvo();
        public List<ItemNoChaoSalvo> itens = new List<ItemNoChaoSalvo>();
        public List<ConstrucaoSalva> construcoes = new List<ConstrucaoSalva>();
        public List<CarroSalvo> carros = new List<CarroSalvo>();
        public List<CarroDoMundoSalvo> carrosDoMundo = new List<CarroDoMundoSalvo>();
        public List<long> mobiliaAberta = new List<long>();
        /// <summary>As árvores cortadas pelo machado (06/11/2026; a chave da FlorestaDoMundo).</summary>
        public List<long> arvoresCortadas = new List<long>();
        /// <summary>As árvores caídas no chão, ainda sem virar toras (18/11/2026, o Lakewood).</summary>
        public List<World.TroncoNoChao> troncosNoChao = new List<World.TroncoNoChao>();
        /// <summary>A altura do toco de cada árvore cortada (05/12/2026, o Lakewood: a árvore se parte no corte do machado).</summary>
        public List<World.TocoDaArvore> tocosDasArvores = new List<World.TocoDaArvore>();
        /// <summary>Os machados cravados na madeira (05/12/2026, Docs/30, a etapa 4: o jogador largou o cabo do machado preso).</summary>
        public List<World.MachadoCravado> machadosCravados = new List<World.MachadoCravado>();
        /// <summary>Os painéis de metal desmontados (09/11/2026, a sucata; o número do PaineisDeSucata).</summary>
        public List<int> paineisDesmontados = new List<int>();
        public List<int> sustos = new List<int>();
        /// <summary>A população da fauna nas regiões caçadas (12/11/2026; as que não estão cheias: Fauna/FaunaDoMundo.Povoamento.cs).</summary>
        public List<Fauna.NivelDaFauna> fauna = new List<Fauna.NivelDaFauna>();
        /// <summary>As tocas dos castores e as árvores que eles roeram (12/11/2026, a etapa 3 da fauna: FaunaDoMundo.Castores.cs).</summary>
        public List<Fauna.TocaDoCastor> tocasDosCastores = new List<Fauna.TocaDoCastor>();
        public List<Fauna.ArvoreRoida> arvoresRoidas = new List<Fauna.ArvoreRoida>();
        /// <summary>Os lixos da cidade já revirados (23/11/2026: as chaves do lugar no mapa, FaunaDoMundo.ChaveDoLixo).</summary>
        public List<int> lixosRevirados = new List<int>();
        public long armasNaParede, pentesNaParede;
        public List<PosicaoSalva> posicoes = new List<PosicaoSalva>();
        /// <summary>Os grupos de sobreviventes de cada cidade (quem morreu continua morto).</summary>
        public List<GrupoSalvo> sobreviventes = new List<GrupoSalvo>();
        /// <summary>As mochilas no chão (dos sobreviventes mortos e dos jogadores que caíram).</summary>
        public List<MochilaSalva> mochilas = new List<MochilaSalva>();
        /// <summary>Os acampamentos: hostil, quem morreu, o estoque dos comerciantes e o dia da última reposição.</summary>
        public List<AcampamentoSalvo> acampamentos = new List<AcampamentoSalvo>();
        /// <summary>Os carros quebrados, na ordem do gerador: o estado de cada cena, quem morreu, o pneu dado e o que falta da troca.</summary>
        public List<CarroQuebradoSalvo> carrosQuebrados = new List<CarroQuebradoSalvo>();
        /// <summary>As bases militares (03/11/2026): quem morreu, a geração dos militares e o dia do reforço.</summary>
        public List<BaseMilitarSalva> basesMilitares = new List<BaseMilitarSalva>();
        /// <summary>As marcas e as anotações do mapa (03/11/2026; os pings não ficam).</summary>
        public List<MarcaSalva> marcas = new List<MarcaSalva>();
        /// <summary>O saque dos móveis já pego (as chaves: o que foi pego não volta; o Plano_Saque.md da pasta de arte).</summary>
        public List<long> saquePego = new List<long>();
        /// <summary>As portas e as janelas das casas mexidas (abertas, fechadas, destrancadas ou arrombadas; o Plano_Portas.md).</summary>
        public List<PortaSalva> portas = new List<PortaSalva>();
        /// <summary>Os itens guardados nas estantes e nas prateleiras do bunker da família.</summary>
        public List<ItemNaEstanteSalvo> estantes = new List<ItemNaEstanteSalvo>();
        /// <summary>
        /// Os moradores do bunker (o Plano_NPCs_Bunker.md da pasta de arte): as fichas, escolhidas nas cartas antes do mundo
        /// (<c>UI/TelaDosMoradores</c>). Vazia num mundo de antes deles: o Continuar abre a tela na primeira vez.
        /// </summary>
        public List<FichaDoMorador> moradores = new List<FichaDoMorador>();
        /// <summary>
        /// A vida de cada morador no bunker (a parte 6 do Plano_NPCs_Bunker.md, 06/11/2026): as barras, a cama, o que ele está
        /// fazendo e onde está (<c>Moradores/MoradoresDoBunker</c>). Pelo id da ficha; quem não tem começa no lugar da agenda.
        /// </summary>
        public List<VidaDoMorador> vidaDosMoradores = new List<VidaDoMorador>();
        /// <summary>A reserva do começo dos moradores (7 dias de comida e água na despensa) já foi posta neste mundo.</summary>
        public bool reservaDosMoradores;
        /// <summary>
        /// O registro do bunker (a parte 7 do Plano_NPCs_Bunker.md, 06/11/2026): o diário do terminal, os 100 últimos
        /// ("Dia 12, 07:14: Walter comeu a lata de feijão."), do mais velho ao mais novo.
        /// </summary>
        public List<string> registroDoBunker = new List<string>();
        /// <summary>As metas dos lugares do estoque, mudadas no terminal (na ordem do <c>TipoDoEstoque</c>; vazia: as do começo).</summary>
        public List<int> metasDosLugares = new List<int>();
        /// <summary>
        /// O lazer dos moradores (a parte 8 do Plano_NPCs_Bunker.md, a segunda fatia): os tacos, a caixa de bolas e os maços do
        /// começo já foram postos no suporte e na mesinha do fumo, e as bitucas no cinzeiro dela (de 0 a 12).
        /// </summary>
        public bool lazerDosMoradores;
        public int bitucasNoCinzeiro;
        /// <summary>
        /// Os outros NPCs do mundo (a tela das cartas, 04/11/2026): os 52 sorteados com o mundo, menos os do bunker. Eles vão
        /// estar pelo mapa (as comunidades, as bases, os que esperam resgate; a parte do mapa vem depois). Os laços dos
        /// moradores podem apontar para eles (o irmão que ficou lá fora).
        /// </summary>
        public List<FichaDoMorador> npcsDoMapa = new List<FichaDoMorador>();
        /// <summary>Os ids dos NPCs que os jogadores já conhecem (os do bunker no começo); a lista do computador mostra os outros com "?".</summary>
        public List<int> npcsDescobertos = new List<int>();
        /// <summary>O id do próximo NPC (quem for sorteado depois).</summary>
        public int proximoMorador = 1;

        // (10/12/2026, a Parte B do Docs/32: um save de antes vem com as listas vazias e o 0: sorteia e começa do 1)
        public List<AcampamentoDaMataSalvo> acampamentosDaMata = new List<AcampamentoDaMataSalvo>();
        public List<CandidatoSalvo> candidatosDoRefugio = new List<CandidatoSalvo>();
        public List<int> geracoesDosCarros = new List<int>();
        public List<RecrutadoSalvo> recrutados = new List<RecrutadoSalvo>();
        public int proximoRecrutado;
        public List<string> lugaresDescobertos = new List<string>();
        // o lugar fixo do refúgio (o núcleo a até 2 m daqui é o do refúgio; sem temRefugio, o refúgio ainda não existe)
        public Vector3 refugio;
        public bool temRefugio;

        // a Parte C (11/12/2026, o Docs/33, lote 1). Num save de antes: as listas vazias e a versão 0.
        public List<LugarSalvo> lugaresDaParteC = new List<LugarSalvo>();
        public List<int> caixasReviradas = new List<int>();   // as chaves (SaqueDoLugar.ChaveDaCaixa) abertas pelos jogadores
        public int versaoDaParteC;                            // 0: um save de antes; 1: o lote 1
        // (11/12/2026, a Parte C, lote 2) os relatórios das invasões (os mais novos) e as bases aliadas, pelo nome do lugar. Num save
        // de antes: as listas vazias (as bases nascem de fábrica)
        public List<RelatorioSalvo> relatoriosDasInvasoes = new List<RelatorioSalvo>();
        public List<BaseAliadaSalva> basesAliadas = new List<BaseAliadaSalva>();
        // (12/12/2026, a Parte C, lote 3) os moradores da cidade do clã e a arena. Num save de antes: os padrões (as casas cheias,
        // sem troféu, sem luta); o versaoDaParteC não muda
        public Lote3Salvo lote3 = new Lote3Salvo();

        /// <summary>O NPC do mundo com o id (no bunker ou no mapa), ou null.</summary>
        public FichaDoMorador NpcDoId(int id) => moradores?.Find(f => f.id == id) ?? npcsDoMapa?.Find(f => f.id == id);

        public ModoDeSalvar Modo => (ModoDeSalvar)Mathf.Clamp(modo, 0, 2);
        /// <summary>O modo de jogo (10/12/2026, o Docs/32): a campanha ou a sobrevivência; 0 (a campanha) num save de antes.</summary>
        public ModoDeJogo Jogo => (ModoDeJogo)Mathf.Clamp(modoDeJogo, 0, 1);
        public bool Sobrevivencia => lakewood && Jogo == ModoDeJogo.Sobrevivencia;
        public PedidoDoMundo Pedido => new PedidoDoMundo
        {
            semente = semente, tamanho = (TamanhoDoMundo)Mathf.Clamp(tamanho, 0, 2), nome = nome, diaZero = false, fogoAmigo = fogoAmigo,
        };

        /// <summary>Um jogo novo do Lakewood (a semente vem da partida, no primeiro salvamento).</summary>
        public static MundoSalvo NovoNoLakewood(ModoDeSalvar modo, ModoDeJogo jogo = ModoDeJogo.Campanha) => new MundoSalvo
        {
            modoDeJogo = (int)jogo,
            id = Guid.NewGuid().ToString("N"),
            nome = "Condado de Lakewood",
            lakewood = true,
            origemNoMeio = true,
            modo = (int)modo,
            criadoEm = DateTime.Now.ToString("s"),
        };

        public static MundoSalvo Novo(PedidoDoMundo pedido, ModoDeSalvar modo) => new MundoSalvo
        {
            id = Guid.NewGuid().ToString("N"),
            nome = string.IsNullOrWhiteSpace(pedido.nome) ? "Mundo novo" : pedido.nome.Trim(),
            semente = pedido.semente,
            tamanho = (int)pedido.tamanho,
            modo = (int)modo,
            fogoAmigo = pedido.fogoAmigo,
            criadoEm = DateTime.Now.ToString("s"),
        };

        public static string NomeDoModo(ModoDeSalvar m) => m switch
        {
            ModoDeSalvar.Automatico => "Automático",
            ModoDeSalvar.AoSair => "Ao sair",
            _ => "Só dormindo",
        };

        /// <summary>
        /// A linha da lista do Continuar. Um save do Dia 0 ou da fuga (25/11/2026, o save do Dia 0) mostra "Dia 0" ou "a fuga"
        /// no lugar do dia e da hora.
        /// </summary>
        public string Resumo()
        {
            string quando = DateTime.TryParse(salvoEm, out var d) ? d.ToString("dd/MM/yyyy HH:mm") : "";
            string onde = NoDiaZero ? "Dia 0" : NaFuga ? "a fuga"
                : $"dia {dia} · {Mathf.FloorToInt(hora):00}:{Mathf.FloorToInt(hora % 1f * 60f):00}";
            // (10/12/2026, o Docs/32) no Lakewood, o modo de jogo na frente
            string jogo = !lakewood ? "" : Jogo == ModoDeJogo.Sobrevivencia ? "Sobrevivência · " : "Campanha · ";
            return $"{jogo}{onde} · {NomeDoModo(Modo)} · {quando}";
        }

        /// <summary>(25/11/2026, o save do Dia 0) Um jogo do Lakewood salvo no Dia 0.</summary>
        public bool NoDiaZero => lakewood && faseDaCampanha == (int)World.FaseDaCampanha.DiaZero;
        /// <summary>(25/11/2026, o save do Dia 0) Um jogo do Lakewood salvo na fuga (a noite do colapso).</summary>
        public bool NaFuga => lakewood && faseDaCampanha == (int)World.FaseDaCampanha.Fuga;

        /// <summary>
        /// (25/11/2026, o save do Dia 0) Um save do Dia 0 ou da fuga gravado antes de os veículos do bunker da comunidade
        /// entrarem (a perua, o cupê e as motos: o LakewoodNaCena só os põe com a garagem do bunker montada, perto de alguém).
        /// Ao carregar, eles são postos como num jogo novo (<see cref="Salvamento.Carregando"/> falso); a caminhonete da
        /// família (o número 10) não conta.
        /// </summary>
        public bool SemOsVeiculosDoBunker
        {
            get
            {
                if (!NoDiaZero && !NaFuga) return false;
                if (carros != null)
                    foreach (var c in carros)
                        if (c != null && c.qual >= 0 && c.qual < World.MundoDaPartida.QualDaCaminhonete) return false;
                return true;
            }
        }

        /// <summary>Um save do Lakewood de antes da origem no meio: as posições do mundo de antes (o do mapa) vão para o de agora.</summary>
        public void MigrarAOrigemDoLakewood()
        {
            if (!lakewood || origemNoMeio) return;
            origemNoMeio = true;
            float X = ZombieCityCleaner.Mundo.OrigemDeLakewood.X, Z = ZombieCityCleaner.Mundo.OrigemDeLakewood.Z;
            var d = new Vector3(X, 0f, Z);
            if (itens != null) foreach (var x in itens) x.apoio -= d;
            if (construcoes != null) foreach (var x in construcoes) x.pos -= d;
            if (caiaques != null) foreach (var x in caiaques) x.pos -= d;
            if (carros != null) foreach (var x in carros) x.pos -= d;
            if (posicoes != null) foreach (var x in posicoes) x.pos -= d;
            if (mochilas != null) foreach (var x in mochilas) x.pos -= d;
            if (marcas != null) foreach (var x in marcas) x.pos -= d;
            if (tocasDosCastores != null)
                for (int i = 0; i < tocasDosCastores.Count; i++)
                {
                    var t = tocasDosCastores[i];
                    t.x -= X;
                    t.z -= Z;
                    if (t.noRio)
                    {
                        t.rx -= X;
                        t.rz -= Z;
                    }
                    tocasDosCastores[i] = t;
                }
            if (arvoresRoidas != null)
                for (int i = 0; i < arvoresRoidas.Count; i++)
                {
                    var a = arvoresRoidas[i];
                    a.x -= X;
                    a.z -= Z;
                    arvoresRoidas[i] = a;
                }
            // (a fauna por região, de 512 m, volta cheia onde a grade mudou: ela se refaz sozinha em um dia do jogo)
            fauna?.Clear();
            Debug.Log($"[Save] O mundo {nome} ({id}) foi para o Lakewood com a origem no meio do mapa: {itens?.Count ?? 0} itens, {construcoes?.Count ?? 0} construções, {carros?.Count ?? 0} carros, {posicoes?.Count ?? 0} jogadores.");
        }

        public PosicaoSalva PosicaoDe(ulong chave)
        {
            long c = unchecked((long)chave);
            foreach (var p in posicoes) if (p.chave == c) return p;
            return null;
        }

        /// <summary>Onde o personagem estava; 'antes': na época de antes (o Dia 0 e a fuga, na Woodcreek de antes).</summary>
        public void LembrarPosicao(ulong chave, Vector3 pos, float giro, bool antes = false)
        {
            if (chave == 0) return;
            var p = PosicaoDe(chave);
            if (p == null) posicoes.Add(p = new PosicaoSalva { chave = unchecked((long)chave) });
            p.pos = pos;
            p.giro = giro;
            p.antes = antes;
        }

        // ------------------------------------------------------------------ os arquivos

        public static string Pasta => Path.Combine(Application.persistentDataPath, "Mundos");
        string Arquivo => Path.Combine(Pasta, id + ".json");

        public void Gravar()
        {
            if (string.IsNullOrEmpty(id)) return;
            salvoEm = DateTime.Now.ToString("s");
            Directory.CreateDirectory(Pasta);
            Arquivos.Gravar(Arquivo, JsonUtility.ToJson(this));
        }

        public static MundoSalvo Ler(string id)
        {
            var arquivo = Path.Combine(Pasta, id + ".json");
            if (!File.Exists(arquivo)) return null;
            try
            {
                var m = JsonUtility.FromJson<MundoSalvo>(File.ReadAllText(arquivo));
                m?.MigrarAOrigemDoLakewood();
                return m;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] O mundo {id} não abriu: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Os mundos salvos deste computador (os jogados por último primeiro), só o cabeçalho de cada um: lê o arquivo todo,
        /// mas guarda só o que a lista mostra.
        /// </summary>
        public static List<MundoSalvo> Todos()
        {
            var lista = new List<MundoSalvo>();
            if (!Directory.Exists(Pasta)) return lista;
            foreach (var arquivo in Directory.GetFiles(Pasta, "*.json"))
            {
                try
                {
                    var m = JsonUtility.FromJson<MundoSalvo>(File.ReadAllText(arquivo));
                    if (m == null || string.IsNullOrEmpty(m.id) || !m.temEstado) continue;
                    lista.Add(new MundoSalvo
                    {
                        id = m.id, nome = m.nome, semente = m.semente, tamanho = m.tamanho, versaoDoGerador = m.versaoDoGerador, lakewood = m.lakewood,
                        modo = m.modo, fogoAmigo = m.fogoAmigo, criadoEm = m.criadoEm, salvoEm = m.salvoEm, dia = m.dia, hora = m.hora, temEstado = true,
                        // (25/11/2026, o save do Dia 0: a lista mostra "Dia 0" ou "a fuga")
                        faseDaCampanha = m.faseDaCampanha, passoDaCampanha = m.passoDaCampanha,
                        modoDeJogo = m.modoDeJogo,   // (10/12/2026, o Docs/32: a lista mostra o modo, e o menu, os personagens dele)
                    });
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Save] O mundo em {Path.GetFileName(arquivo)} não abriu: {e.Message}");
                }
            }
            lista.Sort((a, b) => string.CompareOrdinal(b.salvoEm ?? "", a.salvoEm ?? ""));
            return lista;
        }

        public static void Apagar(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            var arquivo = Path.Combine(Pasta, id + ".json");
            try { if (File.Exists(arquivo)) File.Delete(arquivo); }
            catch (Exception e) { Debug.LogWarning($"[Save] Não deu para apagar o mundo: {e.Message}"); }
        }
    }

    [Serializable]
    public class TempoSalvo
    {
        /// <summary>As horas do clima desde o começo (o relógio dele) e os eventos que ainda vêm.</summary>
        public double horas;
        public List<EventoSalvo> eventos = new List<EventoSalvo>();
    }

    [Serializable]
    public class EventoSalvo
    {
        public double inicio, fim;
        public int nivel;
        public bool tornado;
    }

    [Serializable]
    public class ItemNoChaoSalvo
    {
        public int item;
        public Vector3 apoio;
        public float giro;
        public int qtd, desgaste;
        /// <summary>As cores da roupa (0: as do catálogo).</summary>
        public long cores;
    }

    [Serializable]
    public class ConstrucaoSalva
    {
        public int tipo;
        public Vector3 pos;
        public float giro;
        /// <summary>
        /// A barricada: a vida (até 100 sem o Armadilheiro e a Fortaleza; a de tábuas, até a máxima dela). A fogueira: os segundos de fogo que faltavam. As armadilhas (11/11/2026): o alarme, os
        /// toques; o tapete, os usos; as estacas, a vida; a cerca de fogo, 0 (a acesa não vai).
        /// </summary>
        public float valor;
        /// <summary>A chave do personagem que montou (a cama dele).</summary>
        public long dono;
        /// <summary>As armadilhas (11/11/2026): o Armadilheiro do dono quando montou (um save de antes: 0). Desde a 5b, também nas barricadas.</summary>
        public int nivel;
        /// <summary>
        /// A barricada de tábuas (11/11/2026, a etapa 5b): a chave da porta ou da janela da casa (a mesma ao recarregar: as casas
        /// vêm da semente), o vão (m) e os bits (a janela, o nível 2 de quem pregou e a Fortaleza do dono; na barricada solta e
        /// nas estacas, só a Fortaleza). Um save de antes: 0.
        /// </summary>
        public long vao;
        public float largura, altura;
        public int extra;
    }

    /// <summary>Um caiaque do mundo (06/11/2026): onde ficou.</summary>
    [Serializable]
    public class CaiaqueSalvo
    {
        public Vector3 pos;
        public Quaternion giro;
    }

    [Serializable]
    public class CarroSalvo
    {
        /// <summary>0, a perua (o carro da família); 1, o cupê; 2 em diante, as motos (MundoDaPartida.motos: 2 a Fat Boy, 3 a cross).</summary>
        public int qual;
        public Vector3 pos;
        public Quaternion giro;
        public int vela, bateria, radiador;
        public int[] pneus = new int[4];
        public bool macaco;
        public int estepe;
        public float litros, carga, temperatura, carencia;
        public float[] resistenciaDoPneu = new float[4], gastoDoPneu = new float[4];
        public float resistenciaDaVela, resistenciaDoRadiador, gastoDaVela, gastoDoRadiador;
    }

    [Serializable]
    public class CarroDoMundoSalvo
    {
        public int id;
        public int vela, bateria, radiador;
        public int[] pneus = new int[4];
        public int macaco;
    }

    [Serializable]
    public class PosicaoSalva
    {
        public long chave;
        public Vector3 pos;
        public float giro;
        /// <summary>
        /// (25/11/2026, o save do Dia 0) A posição é da época de antes (o Dia 0 ou a fuga, na Woodcreek de antes): ela não
        /// vale para o mundo de depois (quem volta depois dos 5 anos nasce no bunker, e não na Woodcreek abandonada), e no Dia
        /// 0 e na fuga todos começam na casa. Falso num save de antes disso.
        /// </summary>
        public bool antes;
    }

    /// <summary>
    /// A carteira de um jogador no Dia 0 (25/11/2026, o save do Dia 0): a chave do personagem (a JogadorRede.Chave, unchecked),
    /// o dinheiro que sobrou e o que ele já gastou.
    /// </summary>
    [Serializable]
    public class CarteiraSalva
    {
        public long chave;
        public int dinheiro, gasto;
    }

    /// <summary>Uma compra de um jogador no Dia 0 (25/11/2026, o save do Dia 0): a chave do personagem, o item, a quantidade e o desgaste.</summary>
    [Serializable]
    public class CompraSalva
    {
        public long chave;
        public int item, qtd, desgaste;
    }

    /// <summary>Um item que não coube no armazém da garagem na fuga (25/11/2026, o save do Dia 0): vai para o chão da garagem nos 5 anos.</summary>
    [Serializable]
    public class ItemForaDoArmazem
    {
        public int item, qtd, desgaste;
        public long cores;
    }

    /// <summary>Um grupo de busca: a cidade, a parte dela (a cidade grande tem 6; um save antigo, 0), a geração e quem vive.</summary>
    [Serializable]
    public class GrupoSalvo
    {
        public int cidade, parte, geracao, vivos, quantos, diaDaMorte;
    }

    /// <summary>
    /// A cena de um carro quebrado (a etapa 4): o estado (0 esperando, 1 trocando, 2 ajudados, 3 hostis, 4 mortos), quem
    /// morreu (bit 0 o mecânico, bit 1 o vigia), o pneu dado (%) e os segundos que faltavam da troca.
    /// </summary>
    [Serializable]
    public class CarroQuebradoSalvo
    {
        public int estado, mortos, pneu, falta;
        /// <summary>(10/12/2026, Docs/32, a etapa 4) a vaga do carro no Lakewood mais 1 (0: um save de antes, sem vaga), o dia
        /// em que ele se resolveu (0: não resolvido) e quantos dias ele espera para dar lugar a outro.</summary>
        public int vaga;
        public float resolvido, espera;
    }

    /// <summary>Uma marca do mapa: o tipo (1 marca, 2 anotação), o ponto no mundo, a cor, o texto e quem marcou.</summary>
    [Serializable]
    public class MarcaSalva
    {
        public int tipo, cor;
        public Vector3 pos;
        public string texto, autor;
    }

    /// <summary>Uma base militar: o índice dela, um bit por militar morto (na ordem dos postos), a geração e o dia do reforço.</summary>
    [Serializable]
    public class BaseMilitarSalva
    {
        public int indice, mortos, geracao;
        public int diaDoReforco = -1;
    }

    [Serializable]
    public class AcampamentoSalvo
    {
        public int indice;
        public bool hostil;
        /// <summary>Um bit por pessoa morta (na ordem dos lugares: os guardas, os comerciantes, os moradores). Long desde
        /// 11/12/2026 (a Parte C, lote 1: até 64 pessoas, para a pedreira); o JsonUtility lê o int de um save de antes.</summary>
        public long mortos;
        public int diaDaReposicao = -1;
        /// <summary>O estoque, um número por produto: a banca (bits 16+), o produto (8 a 15) e a quantidade (0 a 7).</summary>
        public List<int> estoque = new List<int>();
    }

    /// <summary>Uma porta ou uma janela mexida: a chave dela e os bits (1 aberta, 2 destrancada).</summary>
    [Serializable]
    public class PortaSalva
    {
        public long chave;
        public int bits;
    }

    /// <summary>Um item numa estante do bunker: a estante (o índice do móvel no MoveisDoBunker), a célula e o que vai com ele.</summary>
    [Serializable]
    public class ItemNaEstanteSalvo
    {
        public int estante, item, x, y, qtd, desgaste;
        public bool girado;
        public long cores;
    }

    [Serializable]
    public class MochilaSalva
    {
        public string nome;
        public Vector3 pos;
        public float giro;
        public int mochila, dinheiro, colunas, linhas;
        /// <summary>(24/11/2026) De que é (Loot.TipoDeRecipiente: 0 a mochila; o lixo) e quem é (a chave do lixo).</summary>
        public int tipo, origem;
        public List<ItemSalvo> itens = new List<ItemSalvo>();
    }

    // (10/12/2026, a Parte B do Docs/32) os acampamentos da mata, os candidatos do convite e os recrutados (os enums em int:
    // é JsonUtility; o espaço é o do MUNDO)
    [Serializable] public class AcampamentoDaMataSalvo
    { public Vector3 centro; public float giro, desde; public int semente, tipo, pessoas, estado, mortos, saidos, pedido, item, quantos, dica, descoberto; }

    [Serializable] public class CandidatoSalvo
    { public int origem, indice, lugar, semente, estado, tentativas, dia, roupa, arma, branca, mulher; public float desde; }

    [Serializable] public class RecrutadoSalvo
    { public int id, semente, roupa, arma, branca, mulher, origem, indice, lugar, prefere, trabalho, estado, fome, cansaco, vida; public float voltaEm; }

    /// <summary>(11/12/2026, a Parte C do Docs/33, lote 1) Um lugar da Parte C: a chave é o nome (LugarDaParteC.Nome).</summary>
    [System.Serializable]
    public class LugarSalvo
    {
        public string nome;            // a chave (LugarDaParteC.Nome)
        public int estado;             // EstadoDoLugar
        public long mortos;            // as vagas mortas (até 64)
        public int diaDoReforco = -1;  // -1: nenhum marcado
        public int diaDaInvasao = -1;  // (o lote 3; -1 no lote 1)
        /// <summary>(11/12/2026, a Parte C, lote 2) Os guardas mortos do lugar (a pedreira: um bit por posto) e o dia em que voltam (−1 = nenhum).</summary>
        public int guardasMortos;
        public int diaDosGuardas = -1;
    }

    /// <summary>
    /// (11/12/2026, a Parte C, lote 2) Um relatório de invasão (o Sobreviventes.RelatorioDaInvasao, em int para o JsonUtility):
    /// os ids das fichas (0 = ninguém), o como e o fim (os enums ComoFoiAInvasao e FimDaInvasao).
    /// </summary>
    [System.Serializable]
    public class RelatorioSalvo
    {
        public int dia, hora, como, fim, invasores, mortosDeles;
        public int ferido1, ferido2, morto, heroi;
        public int comidaLevada, muroPerdido, eraPortao;
        public int semente;
    }

    /// <summary>
    /// (11/12/2026, a Parte C, lote 2) Uma base aliada: a chave é o nome do lugar (LugarDaParteC.Nome); o item do pedido pelo
    /// NOME do Item (um Item novo no meio da lista não troca o pedido); o pedido 255 = nenhum aberto.
    /// </summary>
    [System.Serializable]
    public class BaseAliadaSalva
    {
        public string nome;
        public int pedidos;
        public int pedido = 255;
        public string item;
        public int quantos, recrutou, diaDoPedido;
    }

    /// <summary>
    /// (12/12/2026, a Parte C, lote 3) O lote 3 no save (o F0 copia e restaura; o F11b e o F12 escrevem os campos deles pelo
    /// GanchosDoLote3.Preencher e leem pelo AoRestaurar). Os setores do forte, a usina e a pedreira ficam nos LugarSalvo de
    /// sempre, pelo nome; a arena e o gerador na rede não são salvos.
    /// </summary>
    [Serializable]
    public class Lote3Salvo
    {
        /// <summary>Os moradores mortos: a casa h, o posto k → o bit h * 4 + k (8 casas × até 3).</summary>
        public int mortosDasCasas;
        /// <summary>Por casa: o dia em que ela enche de novo (0 ou ausente: nenhum).</summary>
        public int[] diaDasCasas = new int[0];
        /// <summary>(onda 2) A cabeça-troféu do chefe da arena já caiu uma vez.</summary>
        public bool trofeuDaArena;
        /// <summary>(onda 2) O dia da última luta (-1: nenhuma).</summary>
        public int noiteDaUltimaLuta = -1;
        /// <summary>(onda 2) Quantas lutas já houve (a semente da próxima).</summary>
        public int lutas;
        /// <summary>(onda 2, o F11c) O estoque da feira da pedreira: banca &lt;&lt; 16 | produto &lt;&lt; 8 | qtd (vazio: ainda não feito).</summary>
        public int[] estoqueDaFeira = new int[0];
        /// <summary>(onda 2, o F11c) O dia da última reposição da feira (-1: nenhuma).</summary>
        public int diaDaFeira = -1;
    }
}
