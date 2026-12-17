using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Vehicles;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Salvar
{
    /// <summary>
    /// O save (02/11/2026, a pedido: "e já vamos fazer o sistema de save"), no objeto "Mundo" (com o
    /// <see cref="MundoDaPartida"/>):
    ///  - o mundo fica com quem hospeda (<see cref="MundoSalvo"/>, posto pelo menu em <see cref="Atual"/> antes de
    ///    hospedar: um novo, ou o do Continuar); cada jogador guarda o próprio personagem (<see cref="PersonagemSalvo"/>);
    ///  - os modos (<see cref="ModoDeSalvar"/>, escolhido ao criar o mundo): a cada 5 minutos e ao sair; só ao sair; só
    ///    dormindo (E na própria cama, ou numa cama da casa da família). Dormir salva em qualquer modo;
    ///  - quando o anfitrião salva, ele grava o mundo e pede a todos que gravem o próprio personagem
    ///    (<see cref="SalvarPersonagensRpc"/>);
    ///  - carregando um mundo salvo, quando ele fica pronto: a hora, o dia, o clima, o chão, as construções, os carros do
    ///    mundo mexidos, a mobília aberta, o saque já pego, as portas e as janelas das casas, as estantes do bunker, os
    ///    sustos, o painel de armas e os dois carros (no lugar dos do começo, que o <see cref="MundoDaPartida"/> não cria);
    ///    cada personagem que entra vai para onde estava (<see cref="AoCarregarPersonagem"/>);
    ///  - no Dia 0 do mundo sorteado, o personagem salvo de quem entra espera a porta do abrigo (<see cref="GuardarParaDepois"/>).
    /// Sem <see cref="Atual"/> (os testes, a linha de comando, o robô), a partida não salva.
    /// <para>
    /// O Dia 0 e a fuga do Lakewood (25/11/2026, o save do Dia 0, a pedido do Pedro: "Sim, salvar o Dia 0") gravam como o
    /// resto: sozinhos a cada 5 minutos e ao sair, só com a rua pronta e fora das passagens (<see cref="MundoJogavel"/>), com
    /// as carteiras e as compras do dia, a chave da caminhonete, o armazém da fuga e o que não coube nele. O Continuar volta
    /// na casa da família (o MundoDeLakewood retoma o Dia 0 ou a fuga já no spawn).
    /// </para>
    /// <para>
    /// No Lakewood (12/11/2026, a parte 8 do "O jogo do mundo sorteado no Lakewood"), no "Mundo (Lakewood)", com o
    /// <see cref="MundoDeLakewood"/>: o mesmo save, com a semente da partida, as árvores, os painéis e as marcas de lá, e os
    /// veículos da casa da partida pela vaga deles; o mapa é sempre o mesmo, e o arquivo é marcado
    /// (<see cref="MundoSalvo.lakewood"/>).
    /// </para>
    /// </summary>
    public class Salvamento : NetworkBehaviour
    {
        public const float MinutosEntreSalvamentos = 5f;

        public static Salvamento Instancia { get; private set; }

        /// <summary>O mundo salvo desta partida (no anfitrião; posto pelo menu antes de hospedar). Null: não salva.</summary>
        public static MundoSalvo Atual
        {
            get => _atual;
            set
            {
                _atual = value;
                // (25/11/2026, o save do Dia 0) o "veio do save" fica o de quando o menu pôs o mundo: antes, ele era lido ao
                // vivo, e o primeiro save de um mundo novo (agora já no Dia 0) fazia a partida de agora parecer carregada
                _veioDoSave = value != null && value.temEstado;
                _carregando = _veioDoSave && !(value.lakewood && value.SemOsVeiculosDoBunker);
                _jaRestaurou = false;
            }
        }
        static MundoSalvo _atual;
        static bool _veioDoSave, _carregando, _jaRestaurou;

        /// <summary>
        /// A partida veio do save (o mundo já tinha estado quando o menu o pôs): os carros e a chave do começo não são criados.
        /// Não muda no meio da partida (25/11/2026). Um save do Dia 0 ou da fuga gravado antes de os veículos do bunker
        /// entrarem não conta aqui: eles entram como num jogo novo (<see cref="MundoSalvo.SemOsVeiculosDoBunker"/>).
        /// </summary>
        public static bool Carregando => _atual != null && _carregando;

        /// <summary>A partida veio de um save, que o <see cref="Restaurar"/> põe no lugar quando o mundo fica pronto (25/11/2026).</summary>
        public static bool VeioDoSave => _atual != null && _veioDoSave;

        /// <summary>
        /// (25/11/2026, o save do Dia 0) O que veio do save já está no mundo: verdadeiro quando o <see cref="Restaurar"/> desta
        /// partida acabou, ou logo de cara numa partida sem save (o jogo novo, quem entrou num mundo de outro, os testes).
        /// Falso enquanto um save ainda vai ser restaurado. Zera a cada partida.
        /// </summary>
        public static bool JaRestaurou => !VeioDoSave || _jaRestaurou;

        // sem o Domain Reload, o mundo de um Play ficava para o próximo
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() => Atual = null;

        // o modo, para todos (255: esta partida não salva)
        readonly NetworkVariable<byte> _modo = new(255);

        /// <summary>Esta partida salva (o anfitrião tem um mundo salvo).</summary>
        public bool Salva => IsSpawned && _modo.Value != 255;
        public ModoDeSalvar Modo => (ModoDeSalvar)Mathf.Min(_modo.Value, (byte)2);
        /// <summary>Quando salvou por último (o relógio desta máquina; -1, ainda não).</summary>
        public float SalvouEm { get; private set; } = -1f;

        MundoDaPartida _mundo;
        // (12/11/2026) o Lakewood: a rede dele, e se ele já ficou pronto nesta partida
        MundoDeLakewood _lakewood;
        bool _viuOLakewoodPronto;
        float _proximo;
        bool _restaurado, _saindo;
        readonly Dictionary<ulong, PacoteDoPersonagem> _depois = new Dictionary<ulong, PacoteDoPersonagem>();

        void Awake()
        {
            Instancia = this;
            _mundo = GetComponent<MundoDaPartida>();
            _lakewood = GetComponent<MundoDeLakewood>();
        }

        // o mundo está jogável: o sorteado pronto e fora do Dia 0, ou o Lakewood com a partida começada. Na época de antes
        // (25/11/2026, o save do Dia 0), só no Dia 0 com a rua pronta e fora da passagem, ou na fuga depois da tela dos 30 dias,
        // fora da falha e da chegada; fora disso (a porta fechando, as telas, os 1,8 s até a época de depois), não
        bool MundoJogavel => _mundo != null ? _mundo.Pronto && !_mundo.NoDiaZero
            : _lakewood != null && _lakewood.Pronto && (!_lakewood.Antes || LakewoodNoAntesPodeSalvar);

        bool LakewoodNoAntesPodeSalvar => _lakewood.NoDiaZero ? DiaZero.DiaZeroDaPartida.PodeSalvarODia : _lakewood.PodeSalvarAFuga;

        /// <summary>
        /// No anfitrião: o mundo pode ser salvo agora (pronto, e fora do Dia 0 do mundo sorteado e das passagens do Dia 0 e da
        /// fuga do Lakewood). O menu de pausa avisa quando não (25/11/2026).
        /// </summary>
        public bool PodeSalvarAgora => IsSpawned && IsServer && Atual != null && MundoJogavel;

        public override void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            base.OnDestroy();
        }

        public override void OnNetworkSpawn()
        {
            Instancia = this;
            if (_mundo == null) _mundo = MundoDaPartida.Instancia;
            if (_mundo == null && _lakewood == null) _lakewood = MundoDeLakewood.Instancia;
            _viuOLakewoodPronto = false;
            _restaurado = false;
            _jaRestaurou = false;   // (25/11/2026: o Salvamento.JaRestaurou zera a cada partida)
            _saindo = false;
            _depois.Clear();
            SalvouEm = -1f;
            _primeiroEm = -1f;
            if (IsServer) _modo.Value = Atual != null ? (byte)Atual.Modo : (byte)255;
            if (_mundo != null) _mundo.FicouPronto += AoFicarPronto;
        }

        public override void OnNetworkDespawn()
        {
            if (_mundo != null) _mundo.FicouPronto -= AoFicarPronto;
        }

        // o mundo ficou pronto nesta máquina: no anfitrião, o que veio do save, e os personagens que esperavam o Dia 0
        void AoFicarPronto(DadosDoMundo dados)
        {
            if (!IsServer) return;
            _proximo = Time.unscaledTime + MinutosEntreSalvamentos * 60f;
            if (VeioDoSave && !_restaurado)
            {
                // (25/11/2026) o JaRestaurou fica verdadeiro mesmo se algo der errado no meio: quem espera por ele (a
                // caminhonete do Dia 0) não fica parado para sempre
                try { Restaurar(); }
                finally { _jaRestaurou = true; }
            }
            // quem esperou o Dia 0 passou os 5 anos no abrigo: o corpo sara e a vida volta cheia (05/11/2026)
            foreach (var (cliente, p) in _depois)
            {
                var q = p;
                q.corpo = default;
                q.vida = 1000f;   // (o Aplicar limita à máxima)
                InventarioDe(cliente)?.Aplicar(q);
            }
            _depois.Clear();
        }

        void Update()
        {
            // o Lakewood não tem o aviso do pronto do mundo sorteado: a primeira vez que ele fica pronto, aqui
            if (IsServer && _mundo == null && _lakewood != null && !_viuOLakewoodPronto && _lakewood.Pronto)
            {
                _viuOLakewoodPronto = true;
                AoFicarPronto(null);
            }
            if (!IsServer || !Salva) return;
            if (!MundoJogavel)
            {
                // (25/11/2026) o primeiro salvamento conta os segundos de novo quando o mundo volta a ficar jogável
                if (Atual != null && !Atual.temEstado) _primeiroEm = -1f;
                return;
            }
            // o primeiro salvamento (12/11/2026, a pedido: "tenho o personagem, tenho o mundo, porém não consigo ir em
            // continuar"): o mundo só entra no Continuar depois de salvo, e saindo no Dia 0, no modo "só dormindo" sem dormir,
            // ou fechando antes do primeiro automático, ele nunca era. Agora, em qualquer modo, um mundo que ainda não foi
            // salvo salva uma vez logo que fica jogável (pronto e fora do Dia 0 do mundo sorteado: o abrigo abriu, ou o mundo
            // carregou; no Lakewood, desde 25/11/2026, já no Dia 0, com a rua pronta)
            if (Atual != null && !Atual.temEstado)
            {
                if (_primeiroEm < 0f) _primeiroEm = Time.unscaledTime + SegundosAntesDoPrimeiro;
                else if (Time.unscaledTime >= _primeiroEm)
                {
                    _primeiroEm = Time.unscaledTime + 30f;   // (se não deu agora, tenta de novo daqui a pouco)
                    Salvar("o mundo novo");
                }
                return;
            }
            if (Modo == ModoDeSalvar.Automatico && Time.unscaledTime >= _proximo) Salvar("automático");
        }

        /// <summary>O mundo novo salva pela primeira vez tantos segundos depois de ficar jogável (os jogadores já no lugar).</summary>
        const float SegundosAntesDoPrimeiro = 4f;
        float _primeiroEm = -1f;

        InventarioJogador InventarioDe(ulong cliente) =>
            NetworkManager.ConnectedClients.TryGetValue(cliente, out var c) && c.PlayerObject != null ? c.PlayerObject.GetComponent<InventarioJogador>() : null;

        // ------------------------------------------------------------------ salvar

        /// <summary>
        /// No anfitrião: grava o mundo e pede a cada jogador que grave o próprio personagem. Não salva sem um mundo salvo,
        /// antes de o mundo ficar pronto, nem no Dia 0 do mundo sorteado; no Lakewood, o Dia 0 e a fuga salvam fora das
        /// passagens (25/11/2026, <see cref="MundoJogavel"/>).
        /// </summary>
        public bool Salvar(string motivo)
        {
            if (!IsServer || Atual == null || !MundoJogavel) return false;
            _proximo = Time.unscaledTime + MinutosEntreSalvamentos * 60f;
            var m = Atual;
            if (_mundo != null)
            {
                m.versaoDoGerador = GeradorDoMundo.Versao;
                m.semente = _mundo.Semente;
                m.tamanho = (int)_mundo.Tamanho;
                m.nome = _mundo.Nome;
            }
            else
            {
                m.lakewood = true;
                m.origemNoMeio = true;   // (16/11/2026: as posições no mundo com a origem no meio do mapa)
                m.semente = _lakewood.Semente;
                if (string.IsNullOrEmpty(m.nome)) m.nome = "Condado de Lakewood";
            }
            m.hora = CicloDoDia.Hora;
            m.dia = CicloDoDia.Dia;
            if (CicloDoDia.Instancia != null) m.tempo = CicloDoDia.Instancia.CopiaDoTempo();

            m.itens.Clear();
            if (ItensNoMundo.Instancia != null)
                foreach (var it in ItensNoMundo.Instancia.Copia())
                    m.itens.Add(new ItemNoChaoSalvo { item = (int)it.item, apoio = it.apoio, giro = it.giro, qtd = it.qtd, desgaste = it.desgaste, cores = unchecked((long)it.cores) });
            // (05/12/2026, a revisão do Docs/29) o pneu que um golpe forte derrubou e ainda rola (até 7 s) não é item do chão
            // ainda: vai no save onde está agora (ele continua rolando; quando parar, vira o item do chão do save seguinte)
            foreach (var (apoio, giro, estado) in PneuRolando.ParaSalvar())
                m.itens.Add(new ItemNoChaoSalvo { item = (int)Item.Pneu, apoio = apoio, giro = giro, qtd = estado });
            // (05/12/2026, Docs/30) o machado cravado num zumbi vivo: os zumbis não voltam do save, e ele fica no chão, no pé dele
            if (Zombies.ZombieManager.Instancia != null)
                foreach (var (item, apoio, giro, desgaste, cores) in Zombies.ZombieManager.Instancia.MachadosParaOSave())
                    m.itens.Add(new ItemNoChaoSalvo { item = (int)item, apoio = apoio, giro = giro, qtd = Itens.QuantidadePadrao(item), desgaste = desgaste, cores = unchecked((long)cores) });

            m.construcoes.Clear();
            if (ConstrucoesNoMundo.Instancia != null)
                foreach (var c in ConstrucoesNoMundo.Instancia.Copia())
                    if (!ConstrucoesNoMundo.DosRebeldes(c))   // (28/11/2026: as armadilhas do ataque dos rebeldes não ficam no save)
                    m.construcoes.Add(new ConstrucaoSalva { tipo = (int)c.tipo, pos = c.pos, giro = c.giro, valor = c.valor, dono = unchecked((long)c.dono), nivel = c.nivel, vao = unchecked((long)c.vao), largura = c.largura, altura = c.altura, extra = c.extra });

            // os caiaques (06/11/2026)
            m.caiaques.Clear();
            foreach (var k in Caiaque.Todos)
                if (k != null && k.IsSpawned) m.caiaques.Add(new CaiaqueSalvo { pos = k.transform.position, giro = k.transform.rotation });
            m.carros.Clear();
            // (10/12/2026, a etapa 3 do Docs/32) os veículos do mapa que já nasceram (a sobrevivência)
            if (_mundo == null && LakewoodNaCena.Instancia != null) m.veiculosDoMapa = LakewoodNaCena.Instancia.VeiculosDoMapaPostos;
            foreach (var carro in Carro.Todos)
            {
                if (carro == null || !carro.IsSpawned) continue;
                int qual = QualDoCarro(carro);   // 0 a perua, 1 o cupê, 2 em diante as motos, 10 a caminhonete
                if (qual < 0) continue;   // (no Lakewood, os do F3)
                var s = carro.ParaSalvar();
                s.qual = qual;
                m.carros.Add(s);
            }

            m.carrosDoMundo.Clear();
            if (PecasDosCarrosDoMundo.Instancia != null)
                foreach (var e in PecasDosCarrosDoMundo.Instancia.Copia())
                {
                    var s = new CarroDoMundoSalvo { id = e.id, vela = e.pecas.vela, bateria = e.pecas.bateria, radiador = e.pecas.radiador, macaco = e.macaco };
                    for (int i = 0; i < PneusDoCarro.Quantas; i++) s.pneus[i] = e.pneus[i];
                    m.carrosDoMundo.Add(s);
                }

            m.arvoresCortadas = _mundo != null ? _mundo.ArvoresCortadas() : _lakewood.ArvoresCortadas();   // (06/11/2026)
            m.troncosNoChao = _lakewood != null ? _lakewood.TroncosNoChao() : new List<World.TroncoNoChao>();   // (18/11/2026)
            m.tocosDasArvores = _lakewood != null ? _lakewood.TocosDasArvores() : new List<World.TocoDaArvore>();   // (05/12/2026)
            m.machadosCravados = _lakewood != null ? _lakewood.MachadosCravados() : new List<World.MachadoCravado>();   // (05/12/2026, Docs/30)
            if (_lakewood != null)
            {
                m.primeiraMissao = m.primeiraMissao || _lakewood.PrimeiraMissaoCumprida;   // (24/11/2026, a primeira missão)
                _lakewood.CampanhaParaSalvar(out m.faseDaCampanha, out m.passoDaCampanha);   // (25/11/2026, o caderno das missões)
                m.campanhaComDiaZero = _lakewood.ComDiaZero;
                m.campanhaComOBunker = _lakewood.ComOBunker;   // (25/11/2026, a revisão: o tutorial do Gus aconteceu aqui)
            }
            // (25/11/2026, o save do Dia 0) na época de antes, o que é só do Dia 0 e da fuga: as carteiras e as compras de cada
            // um (pela chave do personagem), a chave da caminhonete posta, o armazém da fuga feito e o que não coube nele. Fora
            // dela, nada disso (um Dia 0 de novo pelo F1 não herda o de antes)
            if (_lakewood != null && _lakewood.Antes)
            {
                try
                {
                    DiaZero.DiaZeroDaPartida.Instancia?.ParaSalvar(m);
                    LakewoodNaCena.Instancia?.ParaSalvarODiaZero(m);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[Save] O Dia 0 não deu para salvar agora (o mundo fica como estava no arquivo): {e}");
                    return false;
                }
            }
            else
            {
                m.carteirasDoDia?.Clear();
                m.comprasDoDia?.Clear();
                m.chaveDoDiaPosta = false;
                m.fugaGuardouOArmazem = false;
                m.foraDoArmazem?.Clear();
            }
            m.paineisDesmontados = _mundo != null ? _mundo.PaineisDesmontados() : _lakewood.PaineisDesmontados();   // (09/11/2026, a sucata)
            m.fauna = Fauna.FaunaDoMundo.NiveisParaSalvar();   // a população das regiões caçadas (12/11/2026)
            Fauna.FaunaDoMundo.CastoresParaSalvar(out m.tocasDosCastores, out m.arvoresRoidas);   // as tocas e os tocos roídos (12/11/2026)
            m.lixosRevirados = Fauna.FaunaDoMundo.LixosParaSalvar();   // os lixos da cidade revirados (23/11/2026)
            m.mobiliaAberta.Clear();
            if (MobiliaNovaDoMundo.Instancia != null)
                foreach (var k in MobiliaNovaDoMundo.Instancia.Copia()) m.mobiliaAberta.Add(unchecked((long)k));

            m.saquePego.Clear();
            if (MobiliaNovaDoMundo.Instancia != null)
                foreach (var k in MobiliaNovaDoMundo.Instancia.CopiaDoSaque()) m.saquePego.Add(unchecked((long)k));

            m.portas.Clear();
            if (PortasDoMundo.Instancia != null)
                foreach (var p in PortasDoMundo.Instancia.Copia()) m.portas.Add(new PortaSalva { chave = unchecked((long)p.chave), bits = p.bits });

            m.estantes.Clear();
            if (EstantesDoBunker.Instancia != null)
                foreach (var it in EstantesDoBunker.Instancia.Copia())
                    m.estantes.Add(new ItemNaEstanteSalvo
                    {
                        estante = it.estante, item = (int)it.item, x = it.x, y = it.y, girado = it.girado, qtd = it.qtd, desgaste = it.desgaste,
                        cores = unchecked((long)it.cores),
                    });

            // os moradores do bunker (a parte 6 do Plano_NPCs_Bunker.md): a vida de cada um (as fichas já estão no mundo)
            if (Moradores.MoradoresDoBunker.Instancia != null && Moradores.MoradoresDoBunker.Instancia.Todos.Count > 0)
                m.vidaDosMoradores = Moradores.MoradoresDoBunker.Instancia.Copia();
            // o registro do terminal e as metas dos lugares (a parte 7)
            if (Moradores.MoradoresDoBunker.Instancia != null && Moradores.MoradoresDoBunker.Instancia.Carregado)
            {
                m.registroDoBunker = new List<string>(Moradores.MoradoresDoBunker.Instancia.Registro);
                m.metasDosLugares = new List<int>(Moradores.EstoqueDoBunker.Metas);
            }
            // as bitucas do cinzeiro da mesinha do fumo (a parte 8)
            if (BunkerDoMundo.Instancia != null && BunkerDoMundo.Instancia.IsSpawned) m.bitucasNoCinzeiro = BunkerDoMundo.Instancia.Bitucas;

            m.sustos = ZombieManager.Instancia != null ? ZombieManager.Instancia.Sustos() : new List<int>();
            if (ParedeDeArmas.Instancia != null) ParedeDeArmas.Instancia.Copia(out m.armasNaParede, out m.pentesNaParede);

            m.sobreviventes.Clear();
            if (Sobreviventes.SobreviventesDoMundo.Instancia != null)
                foreach (var (cidade, parte, geracao, vivos, quantos, diaDaMorte) in Sobreviventes.SobreviventesDoMundo.Instancia.Copia())
                    m.sobreviventes.Add(new GrupoSalvo { cidade = cidade, parte = parte, geracao = geracao, vivos = vivos, quantos = quantos, diaDaMorte = diaDaMorte });

            m.acampamentos.Clear();
            if (Sobreviventes.AcampamentosDoMundo.Instancia != null)
                foreach (var (acampamento, hostil, mortos, dia, estoque) in Sobreviventes.AcampamentosDoMundo.Instancia.Copia())
                    m.acampamentos.Add(new AcampamentoSalvo { indice = acampamento, hostil = hostil, mortos = mortos, diaDaReposicao = dia, estoque = estoque });

            m.carrosQuebrados.Clear();
            if (Sobreviventes.CarrosQuebradosDoMundo.Instancia != null)
            {
                var vagas = Sobreviventes.CarrosQuebradosDoMundo.Instancia.CopiaDasVagas();
                foreach (var c in Sobreviventes.CarrosQuebradosDoMundo.Instancia.Copia())
                {
                    var salvo = new CarroQuebradoSalvo { estado = (int)c.estado, mortos = c.mortos, pneu = c.pneu, falta = c.falta };
                    int q = m.carrosQuebrados.Count;
                    if (q < vagas.Count) (salvo.vaga, salvo.resolvido, salvo.espera) = (vagas[q].vaga + 1, vagas[q].resolvido, vagas[q].espera);
                    m.carrosQuebrados.Add(salvo);
                }
            }

            m.basesMilitares.Clear();
            if (Sobreviventes.BasesMilitaresDoMundo.Instancia != null)
                foreach (var (indice, mortos, geracao, dia) in Sobreviventes.BasesMilitaresDoMundo.Instancia.Copia())
                    m.basesMilitares.Add(new BaseMilitarSalva { indice = indice, mortos = mortos, geracao = geracao, diaDoReforco = dia });
            Sobreviventes.SobreviventesDoMundo.Instancia?.CopiarAParteB(m);   // (10/12/2026, a Parte B do Docs/32)
            Sobreviventes.SobreviventesDoMundo.Instancia?.CopiarAParteC(m);   // (11/12/2026, a Parte C, lote 1)

            m.marcas.Clear();
            var marcasDoMundo = _mundo != null ? _mundo.CopiaDasMarcas() : _lakewood != null ? _lakewood.CopiaDasMarcas() : null;
            if (marcasDoMundo != null)
                foreach (var (tipo, pos, cor, texto, autor) in marcasDoMundo)
                {
                    // (25/11/2026, o save do Dia 0) a marca "Bunker" da fuga não vai: a tentativa põe de novo, e ela sai sozinha
                    if (_lakewood != null && tipo == UI.TipoDeMarca.Anotacao && texto == MundoDeLakewood.MarcaDoBunker &&
                        autor == MundoDeLakewood.AutorDaMarcaDoBunker) continue;
                    m.marcas.Add(new MarcaSalva { tipo = (int)tipo, pos = pos, cor = cor, texto = texto, autor = autor });
                }

            m.mochilas.Clear();
            if (MochilasNoChao.Instancia != null)
                foreach (var (mc, itensDela) in MochilasNoChao.Instancia.Copia())
                {
                    var s = new MochilaSalva
                    {
                        nome = mc.nome.ToString(), pos = mc.pos, giro = mc.giro, mochila = (int)mc.mochila, dinheiro = mc.dinheiro,
                        colunas = mc.colunas, linhas = mc.linhas, tipo = (int)mc.tipo, origem = mc.origem,   // (24/11/2026: o lixo)
                    };
                    foreach (var it in itensDela)
                        s.itens.Add(new ItemSalvo { item = (int)it.item, x = it.x, y = it.y, girado = it.girado, qtd = it.qtd, desgaste = it.desgaste, cores = unchecked((long)it.cores) });
                    m.mochilas.Add(s);
                }

            // (25/11/2026: a posição da época de antes fica marcada; ela não vale nos 5 anos depois)
            bool antes = _lakewood != null && _lakewood.Antes;
            foreach (var j in JogadorRede.Todos)
                if (j != null && j.Criado) m.LembrarPosicao(j.Chave.Value, j.transform.position, j.transform.eulerAngles.y, antes);

            m.temEstado = true;
            try
            {
                m.Gravar();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Save] Não deu para gravar o mundo: {e.Message}");
                return false;
            }
            SalvarPersonagensRpc(motivo == "dormindo");
            string noAntes = m.NoDiaZero ? $" no Dia 0 (a submissão {m.passoDaCampanha}, {m.carteirasDoDia?.Count ?? 0} carteiras, {m.comprasDoDia?.Count ?? 0} compras)"
                : m.NaFuga ? $" na fuga (o armazém {(m.fugaGuardouOArmazem ? "já guardado" : "ainda não guardado")}, {m.foraDoArmazem?.Count ?? 0} fora dele)" : "";
            Debug.Log($"[Save] O mundo \"{m.nome}\" foi salvo{noAntes} ({motivo}): dia {m.dia}, {CicloDoDia.Relogio()}, {m.itens.Count} itens no chão, " +
                      $"{m.construcoes.Count} construções, {m.carros.Count} carros, {m.carrosDoMundo.Count} carros do mundo mexidos, {m.saquePego.Count} itens do saque pegos, " +
                      $"{m.portas.Count} portas e janelas mexidas, {m.estantes.Count} itens nas estantes, {m.posicoes.Count} posições.");
            return true;
        }

        /// <summary>Anfitrião → todos: o mundo salvou; cada um grava o próprio personagem.</summary>
        [Rpc(SendTo.Everyone)]
        void SalvarPersonagensRpc(bool dormindo)
        {
            SalvouEm = Time.unscaledTime;
            SalvarOPersonagemDaqui();
            InventarioJogador.AvisoLocal(dormindo ? "Você descansou. Jogo salvo." : "Jogo salvo.");
        }

        /// <summary>Nesta máquina: grava o personagem do jogador local com o que está na rede agora.</summary>
        public static void SalvarOPersonagemDaqui()
        {
            var p = EscolhaDoPersonagem.Atual;
            var j = JogadorRede.Local;
            if (p == null || j == null || !j.Criado || j.Inventario == null || UI.MenuOnline.Bot) return;
            j.Inventario.Encher(p);
            p.jogou = true;
            if (MundoDaPartida.Instancia != null) p.ultimoMundo = MundoDaPartida.Instancia.Nome;
            else if (MundoDeLakewood.Instancia != null) p.ultimoMundo = "Condado de Lakewood";
            p.Gravar();
        }

        /// <summary>
        /// "Sair da partida" (o menu): nos modos automático e ao sair, salva antes. O anfitrião salva o mundo e todos, e só
        /// sai depois de um instante (para o pedido chegar aos outros); quem entrou num mundo grava o próprio personagem.
        /// Devolve se vai sair depois (o anfitrião), e então chama <paramref name="sair"/> sozinho.
        /// </summary>
        public static bool AoSairDaPartida(System.Action sair)
        {
            var s = Instancia;
            if (s == null || !s.IsSpawned || !s.Salva || s.Modo == ModoDeSalvar.Dormindo || s._saindo) return false;
            if (!s.IsServer)
            {
                SalvarOPersonagemDaqui();
                return false;
            }
            if (!s.Salvar("saindo")) return false;
            s._saindo = true;
            s.StartCoroutine(s.SairDepois(sair));
            return true;
        }

        IEnumerator SairDepois(System.Action sair)
        {
            yield return new WaitForSecondsRealtime(0.6f);
            sair?.Invoke();
        }

        void OnApplicationQuit()
        {
            // o jogo fechou no meio da partida (nos modos automático e ao sair): o que der para salvar agora
            if (!IsSpawned || !Salva || Modo == ModoDeSalvar.Dormindo) return;
            if (IsServer) Salvar("o jogo fechou");
            else SalvarOPersonagemDaqui();
        }

        // ------------------------------------------------------------------ dormir

        /// <summary>O jogador local dorme (na própria cama, ou numa cama da casa da família): o anfitrião salva.</summary>
        public static void PedirDormir()
        {
            if (Instancia != null && Instancia.IsSpawned) Instancia.DormirRpc();
        }

        [Rpc(SendTo.Server)]
        void DormirRpc(RpcParams parametros = default)
        {
            ulong quem = parametros.Receive.SenderClientId;
            if (Atual == null) AvisoRpc("Esta partida não salva (ela não veio do menu).", RpcTarget.Single(quem, RpcTargetUse.Temp));
            else if (!Salvar("dormindo")) AvisoRpc("Agora não dá para dormir.", RpcTarget.Single(quem, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AvisoRpc(string texto, RpcParams parametros = default) => InventarioJogador.AvisoLocal(texto);

        // ------------------------------------------------------------------ carregar

        /// <summary>No anfitrião: quem saiu (ou o anfitrião, ao fechar) fica lembrado onde estava, para o próximo save.</summary>
        public static void LembrarPosicao(JogadorRede j)
        {
            if (Atual == null || j == null || !j.Criado || j.Chave.Value == 0) return;
            var lakewood = MundoDeLakewood.Instancia;
            Atual.LembrarPosicao(j.Chave.Value, j.transform.position, j.transform.eulerAngles.y, lakewood != null && lakewood.Antes);
        }

        /// <summary>No anfitrião: o personagem salvo de quem entra no Dia 0 espera a porta do abrigo.</summary>
        public void GuardarParaDepois(InventarioJogador inventario, PacoteDoPersonagem p)
        {
            if (IsServer && inventario != null) _depois[inventario.OwnerClientId] = p;
        }

        /// <summary>
        /// No anfitrião: o personagem salvo entrou; se ele já esteve neste mundo, vai para onde estava. Na época de antes
        /// (25/11/2026, o save do Dia 0), não: no Dia 0 e na fuga todos começam na casa da família (o palco põe os nascimentos
        /// na sala, e o Dia 0 e a fuga levam para lá); e a posição gravada na época de antes não vale nos 5 anos depois.
        /// </summary>
        public void AoCarregarPersonagem(JogadorRede j)
        {
            if (!IsServer || j == null || Atual == null) return;
            if (_lakewood != null && _lakewood.Antes) return;
            var pos = Atual.PosicaoDe(j.Chave.Value);
            if (pos == null || pos.antes) return;
            IrParaRpc(pos.pos, pos.giro, RpcTarget.Single(j.OwnerClientId, RpcTargetUse.Temp));
        }

        /// <summary>
        /// No anfitrião (05/12/2026, a revisão do Docs/29): onde o personagem que está entrando vai aparecer (a mesma regra do
        /// <see cref="AoCarregarPersonagem"/>), ou null se ele fica onde nasceu. O que não coube na mochila dele (e os pneus a
        /// mais de um save antigo) cai lá, aos pés dele, e não no nascimento.
        /// </summary>
        public Vector3? OndeVaiAparecer(JogadorRede j)
        {
            if (!IsServer || j == null || Atual == null) return null;
            if (_lakewood != null && _lakewood.Antes) return null;
            var pos = Atual.PosicaoDe(j.Chave.Value);
            return pos == null || pos.antes ? (Vector3?)null : pos.pos;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void IrParaRpc(Vector3 pos, float giro, RpcParams parametros = default) => StartCoroutine(IrPara(pos, giro));

        // os jogadores, os braços, os zumbis, os corpos, o retrato e o Ignore Raycast não contam como chão
        const int MascaraDoChao = ~((1 << 2) | (1 << 6) | (1 << 7) | (1 << 8) | (1 << 9) | (1 << 10));

        /// <summary>
        /// No dono: vai já para onde o personagem estava e fica parado lá (<see cref="MovimentoPrimeiraPessoa.Esperando"/>:
        /// sem cair) até o chão de lá ter colisão, com as casas, e até haver chão embaixo dos pés (o andar do prédio, que só
        /// carrega perto de alguém); depois, solta. Antes (03/11/2026, a pedido: "saiu da partida, entrou de novo e deu
        /// spawn no bunker ao invés de onde ele estava"), ele esperava no bunker até 20 s e ia mesmo sem a colisão: longe,
        /// no mapa grande, ele chegava antes do chão, caía abaixo de y = −20 e o movimento o devolvia ao nascimento, no
        /// bunker. Indo já, o chão, as casas e os andares carregam em volta dele, como os de quem está lá.
        /// </summary>
        IEnumerator IrPara(Vector3 pos, float giro)
        {
            var j = JogadorRede.Local;
            var mov = j != null ? j.GetComponent<MovimentoPrimeiraPessoa>() : null;
            if (mov == null) yield break;
            var terreno = _mundo != null ? _mundo.terreno : null;
            Vector3 onde = pos + Vector3.up * 0.1f;
            float comecou = Time.unscaledTime;
            mov.Teleportar(onde, giro);
            if (terreno != null)
            {
                mov.Esperando = true;
                terreno.Pedir(this, pos, 40f, true);
                bool avisou = false;
                float ate = comecou + 60f;
                while (!terreno.Pronto(pos, 12f) && Time.unscaledTime < ate)
                {
                    if (!avisou && Time.unscaledTime - comecou > 0.5f)
                    {
                        avisou = true;
                        InventarioJogador.AvisoLocal("Carregando o lugar onde você estava...");
                    }
                    yield return null;
                }
                // o piso embaixo dos pés (o de um prédio vem depois do chão); sem nada (no ar, quando salvou), até 8 s
                float ateOPiso = Time.unscaledTime + 8f;
                while (!Physics.Raycast(pos + Vector3.up * 1f, Vector3.down, 2.6f, MascaraDoChao, QueryTriggerInteraction.Ignore)
                       && Time.unscaledTime < ateOPiso)
                    yield return null;
                if (mov != null)
                {
                    mov.Teleportar(onde, mov.transform.eulerAngles.y);   // o olhar de enquanto esperava fica
                    mov.Esperando = false;
                }
            }
            else if (MundoDoJogo.Atual is LakewoodNaCena lakewood)
            {
                // (12/11/2026) no Lakewood: parado lá até os blocos do chão de perto terem a colisão e as obras estarem montadas
                mov.Esperando = true;
                bool avisou = false;
                float ate = comecou + 60f;
                IChaoDosZumbis chao = lakewood;
                while (!chao.Pronto(pos, 12f) && Time.unscaledTime < ate)
                {
                    if (!avisou && Time.unscaledTime - comecou > 0.5f)
                    {
                        avisou = true;
                        InventarioJogador.AvisoLocal("Carregando o lugar onde você estava...");
                    }
                    yield return null;
                }
                float ateOPiso = Time.unscaledTime + 8f;
                while (!Physics.Raycast(pos + Vector3.up * 1f, Vector3.down, 2.6f, MascaraDoChao, QueryTriggerInteraction.Ignore)
                       && Time.unscaledTime < ateOPiso)
                    yield return null;
                if (mov != null)
                {
                    mov.Teleportar(onde, mov.transform.eulerAngles.y);
                    mov.Esperando = false;
                }
            }
            Debug.Log($"[Save] O personagem voltou para onde estava, ({pos.x:F0}, {pos.y:F1}, {pos.z:F0}), depois de " +
                      $"{Time.unscaledTime - comecou:F1} s esperando o chão{(terreno != null && !terreno.Pronto(pos, 12f) ? " (sem ele: passou do tempo)" : "")}.");
            yield return new WaitForSeconds(2f);
            terreno?.Esquecer(this);
        }

        // o mundo salvo no lugar do novo (no anfitrião, quando o mundo fica pronto)
        void Restaurar()
        {
            _restaurado = true;
            var m = Atual;
            var ciclo = CicloDoDia.Instancia;
            if (ciclo != null)
            {
                ciclo.Definir(m.hora, m.dia);
                ciclo.RestaurarTempo(m.tempo);
            }

            var itens = new List<ItemNoChao>(m.itens.Count);
            foreach (var it in m.itens)
                itens.Add(new ItemNoChao
                {
                    item = (Item)it.item, apoio = it.apoio, giro = it.giro, qtd = (ushort)Mathf.Clamp(it.qtd, 0, ushort.MaxValue), desgaste = (byte)Mathf.Clamp(it.desgaste, 0, 100),
                    cores = unchecked((ulong)it.cores),
                });
            ItensNoMundo.Instancia?.Restaurar(itens);

            var construcoes = new List<Construcao>(m.construcoes.Count);
            foreach (var c in m.construcoes)
                construcoes.Add(new Construcao { tipo = (Item)c.tipo, pos = c.pos, giro = c.giro, valor = c.valor, dono = unchecked((ulong)c.dono), nivel = (byte)Mathf.Clamp(c.nivel, 0, 2),
                                                    vao = unchecked((ulong)c.vao), largura = c.largura, altura = c.altura, extra = (byte)Mathf.Clamp(c.extra, 0, 255) });
            ConstrucoesNoMundo.Instancia?.Restaurar(construcoes);

            var mexidos = new List<CarroMexido>(m.carrosDoMundo.Count);
            foreach (var s in m.carrosDoMundo)
            {
                var e = new CarroMexido { id = s.id, macaco = (byte)Mathf.Clamp(s.macaco, 0, 255) };
                e.pecas = new PecasDoMotor { vela = (byte)s.vela, bateria = (byte)s.bateria, radiador = (byte)s.radiador };
                for (int i = 0; i < PneusDoCarro.Quantas && i < s.pneus.Length; i++) e.pneus[i] = (byte)Mathf.Clamp(s.pneus[i], 0, 255);
                mexidos.Add(e);
            }
            PecasDosCarrosDoMundo.Instancia?.Restaurar(mexidos);

            // as árvores cortadas (06/11/2026) e os painéis de metal desmontados (09/11/2026), no mundo sorteado ou no Lakewood
            if (_mundo != null)
            {
                _mundo.RestaurarArvores(m.arvoresCortadas);
                _mundo.RestaurarPaineis(m.paineisDesmontados);
            }
            else if (_lakewood != null)
            {
                _lakewood.RestaurarTocos(m.tocosDasArvores);   // as alturas dos tocos, antes das cortadas (05/12/2026)
                _lakewood.RestaurarArvores(m.arvoresCortadas);
                _lakewood.RestaurarTroncos(m.troncosNoChao);   // as árvores caídas (18/11/2026)
                _lakewood.RestaurarMachados(m.machadosCravados);   // os machados cravados na madeira (05/12/2026: depois das árvores e dos troncos)
                _lakewood.RestaurarACampanha(m.faseDaCampanha, m.passoDaCampanha, m.primeiraMissao, m.campanhaComDiaZero, m.campanhaComOBunker);   // o caderno das missões (25/11/2026)
                _lakewood.RestaurarPaineis(m.paineisDesmontados);
            }
            Fauna.FaunaDoMundo.Restaurar(m.fauna);   // a população das regiões caçadas (12/11/2026)
            Fauna.FaunaDoMundo.RestaurarCastores(m.tocasDosCastores, m.arvoresRoidas);   // as tocas e os tocos roídos (12/11/2026)
            Fauna.FaunaDoMundo.RestaurarLixos(m.lixosRevirados);   // os lixos da cidade revirados (23/11/2026)
            var abertas = new List<ulong>(m.mobiliaAberta.Count);
            foreach (long k in m.mobiliaAberta) abertas.Add(unchecked((ulong)k));
            MobiliaNovaDoMundo.Instancia?.Restaurar(abertas);

            var pegos = new List<ulong>(m.saquePego.Count);
            foreach (long k in m.saquePego) pegos.Add(unchecked((ulong)k));
            MobiliaNovaDoMundo.Instancia?.RestaurarOSaque(pegos);

            var portas = new List<PortasDoMundo.Mudanca>(m.portas.Count);
            foreach (var p in m.portas) portas.Add(new PortasDoMundo.Mudanca { chave = unchecked((ulong)p.chave), bits = (byte)(p.bits & 3) });
            PortasDoMundo.Instancia?.Restaurar(portas);

            var estantes = new List<ItemNaEstante>(m.estantes.Count);
            foreach (var it in m.estantes)
                estantes.Add(new ItemNaEstante
                {
                    estante = (ushort)Mathf.Clamp(it.estante, 0, ushort.MaxValue), item = (Item)it.item, x = (byte)Mathf.Clamp(it.x, 0, 255),
                    y = (byte)Mathf.Clamp(it.y, 0, 255), girado = it.girado, qtd = (ushort)Mathf.Clamp(it.qtd, 0, ushort.MaxValue),
                    desgaste = (byte)Mathf.Clamp(it.desgaste, 0, 100), cores = unchecked((ulong)it.cores),
                });
            EstantesDoBunker.Instancia?.Restaurar(estantes);
            BunkerDoMundo.Instancia?.PorAsBitucas(m.bitucasNoCinzeiro);

            ZombieManager.Instancia?.RestaurarSustos(m.sustos);
            if (m.armasNaParede != 0 || m.pentesNaParede != 0) ParedeDeArmas.Instancia?.Restaurar(m.armasNaParede, m.pentesNaParede);

            var grupos = new List<(int, int, int, int, int, int)>(m.sobreviventes.Count);
            foreach (var g in m.sobreviventes) grupos.Add((g.cidade, g.parte, g.geracao, g.vivos, g.quantos, g.diaDaMorte));
            Sobreviventes.SobreviventesDoMundo.Instancia?.Restaurar(grupos);

            var acampamentos = new List<(int, bool, long, int, List<int>)>(m.acampamentos.Count);   // (11/12/2026, a Parte C: os mortos em long)
            foreach (var a in m.acampamentos) acampamentos.Add((a.indice, a.hostil, a.mortos, a.diaDaReposicao, a.estoque));
            Sobreviventes.AcampamentosDoMundo.Instancia?.Restaurar(acampamentos);

            if (m.carrosQuebrados != null && m.carrosQuebrados.Count > 0)
            {
                var quebrados = new List<Sobreviventes.CenaDoCarroQuebrado>(m.carrosQuebrados.Count);
                foreach (var c in m.carrosQuebrados)
                    quebrados.Add(new Sobreviventes.CenaDoCarroQuebrado
                    {
                        estado = (Sobreviventes.EstadoDoCarroQuebrado)Mathf.Clamp(c.estado, 0, 4), mortos = (byte)(c.mortos & 3),
                        pneu = (byte)Mathf.Clamp(c.pneu, 0, 100), falta = (byte)Mathf.Clamp(c.falta, 0, 250),
                    });
                Sobreviventes.CarrosQuebradosDoMundo.Instancia?.Restaurar(quebrados);
                // (10/12/2026) as vagas do Lakewood: só com todas no save (um save de antes não tem; as cenas recomeçam)
                if (m.carrosQuebrados.TrueForAll(c => c.vaga > 0))
                {
                    var vagas = new List<(int, float, float)>(m.carrosQuebrados.Count);
                    foreach (var c in m.carrosQuebrados) vagas.Add((c.vaga - 1, c.resolvido, c.espera));
                    Sobreviventes.CarrosQuebradosDoMundo.Instancia?.RestaurarAsVagas(vagas);
                }
            }

            if (m.marcas != null && m.marcas.Count > 0 && (_mundo != null || _lakewood != null))
            {
                var marcas = new List<(UI.TipoDeMarca, Vector3, byte, string, string)>(m.marcas.Count);
                foreach (var x in m.marcas) marcas.Add(((UI.TipoDeMarca)Mathf.Clamp(x.tipo, 1, 2), x.pos, (byte)Mathf.Clamp(x.cor, 0, 4), x.texto, x.autor));
                if (_mundo != null) _mundo.RestaurarMarcas(marcas);
                else _lakewood.RestaurarMarcas(marcas);
            }

            if (m.basesMilitares != null && m.basesMilitares.Count > 0)
            {
                var bases = new List<(int, int, int, int)>(m.basesMilitares.Count);
                foreach (var b in m.basesMilitares) bases.Add((b.indice, b.mortos, b.geracao, b.diaDoReforco));
                Sobreviventes.BasesMilitaresDoMundo.Instancia?.Restaurar(bases);
            }
            Sobreviventes.SobreviventesDoMundo.Instancia?.RestaurarAParteB(m);   // (10/12/2026, a Parte B do Docs/32)
            Sobreviventes.SobreviventesDoMundo.Instancia?.RestaurarAParteC(m);   // (11/12/2026, a Parte C, lote 1)

            var mochilas = new List<(MochilaNoChao, List<ItemNaMochila>)>(m.mochilas.Count);
            foreach (var s in m.mochilas)
            {
                var mc = new MochilaNoChao
                {
                    pos = s.pos, giro = s.giro, mochila = (Item)s.mochila, dinheiro = s.dinheiro,
                    colunas = (byte)Mathf.Clamp(s.colunas, 1, 255), linhas = (byte)Mathf.Clamp(s.linhas, 1, 255),
                    nome = new Unity.Collections.FixedString32Bytes(MochilasNoChao.Curto(s.nome)),
                    tipo = (TipoDeRecipiente)Mathf.Clamp(s.tipo, 0, 255), origem = s.origem,   // (24/11/2026: o lixo)
                };
                var itensDela = new List<ItemNaMochila>(s.itens.Count);
                foreach (var it in s.itens)
                    itensDela.Add(new ItemNaMochila
                    {
                        item = (Item)it.item, x = (byte)Mathf.Clamp(it.x, 0, 255), y = (byte)Mathf.Clamp(it.y, 0, 255), girado = it.girado,
                        qtd = (ushort)Mathf.Clamp(it.qtd, 0, ushort.MaxValue), desgaste = (byte)Mathf.Clamp(it.desgaste, 0, 100),
                        cores = unchecked((ulong)it.cores),
                    });
                mochilas.Add((mc, itensDela));
            }
            MochilasNoChao.Instancia?.Restaurar(mochilas);

            foreach (var c in m.carros) CriarCarro(c);
            if (_mundo == null)
            {
                // os caiaques do Lakewood (17/11/2026: os do F3 > Veículos; o mapa fixo não põe um sozinho)
                if (m.caiaques != null) foreach (var k in m.caiaques) Caiaque.Criar(k.pos, k.giro);
                string noAntes = m.NoDiaZero ? $" no Dia 0 (a submissão {m.passoDaCampanha})" : m.NaFuga ? " na fuga" : "";
                Debug.Log($"[Save] O Lakewood voltou{noAntes} (a partida {m.semente}): dia {m.dia}, {CicloDoDia.Relogio()}, {itens.Count} itens no chão, {construcoes.Count} construções, " +
                          $"{m.carros.Count} veículos, {m.caiaques?.Count ?? 0} caiaques, {mexidos.Count} carros do mundo mexidos, {m.arvoresCortadas.Count} árvores cortadas, {pegos.Count} itens do saque pegos, " +
                          $"{portas.Count} portas e janelas mexidas.");
                return;
            }
            // um save de antes da chave do cupê: ela aparece uma vez no chão da sala do bunker (a marca vai no próximo salvar)
            if (!m.chaveDoCupe && _mundo.PorAChaveDoCupe())
            {
                m.chaveDoCupe = true;
                Debug.Log("[Save] Um save de antes da chave do cupê: a chave apareceu no chão da sala do bunker.");
            }
            // os caiaques (06/11/2026): os do save; num save de antes deles, um na beira do lago
            if (m.caiaques != null)
                foreach (var k in m.caiaques) _mundo.CriarCaiaque(k.pos, k.giro);
            if (m.caiaques != null && m.caiaques.Count > 0) m.caiaque = true;
            else if (!m.caiaque && _mundo.PorOCaiaque())
            {
                m.caiaque = true;
                Debug.Log("[Save] Um save de antes do caiaque: ele apareceu na beira do lago.");
            }
            // um save de antes das motos (06/11/2026): elas aparecem uma vez perto da partida, e as chaves no chão da sala
            if (!m.motos && _mundo.PorAsMotos())
            {
                m.motos = true;
                Debug.Log("[Save] Um save de antes das motos: as motos apareceram perto da partida, e as chaves no chão da sala.");
            }
            // um save de antes da caminhonete (15/11/2026): ela aparece uma vez numa vaga livre, e a chave no chão da sala
            if (!m.caminhonete && _mundo.PorACaminhonete())
            {
                m.caminhonete = true;
                Debug.Log("[Save] Um save de antes da caminhonete: ela apareceu numa vaga livre (ou no pátio do bunker), e a chave no chão da sala.");
            }
            Debug.Log($"[Save] O mundo \"{m.nome}\" voltou: dia {m.dia}, {CicloDoDia.Relogio()}, {itens.Count} itens no chão, {construcoes.Count} construções, " +
                      $"{m.carros.Count} carros, {mexidos.Count} carros do mundo mexidos, {pegos.Count} itens do saque pegos, {portas.Count} portas e janelas mexidas, " +
                      $"{estantes.Count} itens nas estantes.");
        }

        // o número do veículo para o save (o sorteado: a perua, o cupê e as motos; o Lakewood: a vaga dele no terreiro, -1 os outros)
        int QualDoCarro(Carro c) => _mundo != null ? _mundo.QualDoCarro(c) : LakewoodNaCena.Instancia != null ? LakewoodNaCena.Instancia.QualDoCarro(c) : -1;

        // um carro do save: nasce parado (sem a física) e fica assim até alguém chegar perto e o chão de lá ter colisão
        // (Carro.Parado.cs; antes, o NetworkRigidbody soltava o corpo ao nascer, e o terreno pronto não queria dizer o piso
        // do bunker pronto). O que caiu do mundo num save de antes volta para a vaga dele.
        void CriarCarro(CarroSalvo c)
        {
            var prefab = _mundo != null ? _mundo.PrefabDoCarro(c.qual) : LakewoodNaCena.Instancia != null ? LakewoodNaCena.Instancia.PrefabDoCarro(c.qual) : null;
            if (prefab == null) return;
            var novo = Instantiate(prefab, c.pos + Vector3.up * 0.15f, c.giro);
            novo.name = c.qual >= 1 ? prefab.name : "Carro";
            var corpo = novo.GetComponent<Rigidbody>();
            if (corpo != null) corpo.isKinematic = true;
            novo.GetComponent<NetworkObject>().Spawn(true);
            novo.GetComponent<Carro>()?.Restaurar(c);
        }
    }
}
