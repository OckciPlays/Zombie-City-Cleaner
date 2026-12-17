using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O refúgio dos recrutados (10/12/2026, a Parte B do Docs/32: a etapa 6), no objeto Mundo, posto pelo PorORefugio
    /// (SobreviventesDoMundo.Recrutamento.cs). Um MonoBehaviour: o que vai pela rede são as listas do SobreviventesDoMundo (os
    /// candidatos e as fichas), e só o anfitrião escreve nelas. Aqui ficam:
    ///  - o lugar fixo do refúgio: o primeiro núcleo da base em que alguém chegou a ter um morador (o save guarda; não pula de
    ///    um núcleo para outro);
    ///  - as vagas (o nível do núcleo do refúgio: 3, 5, 8, 12 e 16) e quantas estão ocupadas (as fichas vivas; as Indo contam);
    ///  - a espera: quem aceitou sem vaga espera no lugar dele até 5 dias; abrindo vaga, o mais antigo sai (a cada 2 s);
    ///  - a conferência dos candidatos (a cada 5 s): a origem perdida, a espera vencida e o relógio que voltou;
    ///  - os ganchos para a mata (M5), as construções (M7) e o caderno;
    ///  - a comida do depósito (a regra da seção 8.3, que o convite e os recrutados usam).
    /// O tique dos recrutados (as chegadas, as horas, os corpos) é do M8, pelo método parcial TiqueDosRecrutados.
    /// </summary>
    public partial class RefugioDoMundo : MonoBehaviour
    {
        public static RefugioDoMundo Instancia { get; private set; }

        SobreviventesDoMundo _s;
        NetworkList<CandidatoNaRede> Candidatos => _s != null ? _s.Candidatos : null;
        NetworkList<FichaNaRede> Fichas => _s != null ? _s.Fichas : null;

        /// <summary>No anfitrião (o save): a geração de cada carro quebrado (sobe a cada mudança de lugar: as pessoas novas são outras).</summary>
        internal readonly List<int> geracoesDosCarros = new List<int>();
        /// <summary>No anfitrião: o próximo id de ficha (1 a 999, gira pulando os ids em uso; o M8 restaura do save).</summary>
        internal ushort proximoRecrutado = 1;

        // o lugar fixo do refúgio (no anfitrião; o save guarda; os clientes não precisam: a lotação vai pelas fichas)
        internal bool temRefugio;
        internal Vector3 refugio;

        // o anfitrião está rodando (ao sair da rede, o fim da partida, tudo volta ao começo)
        bool _rodando;
        float _proximaEspera, _proximaConferencia;

        void Awake()
        {
            Instancia = this;
            _s = GetComponent<SobreviventesDoMundo>();
            GanchosDoRefugio.PerguntasDeConvite = ConversaDeRecrutar.Perguntas;
            GanchosDoRefugio.DicaDaPreferencia = ConversaDeRecrutar.Dica;
            GanchosDoRefugio.AvisarTodos = AvisarTodos;
            GanchosDoRefugio.Lotacao = Lotacao;
            GanchosDoRefugio.TemMoradorNoNucleo = TemMoradorNoNucleo;
        }

        void OnDestroy()
        {
            if (Instancia != this) return;
            Instancia = null;
            GanchosDoRefugio.PerguntasDeConvite = null;
            GanchosDoRefugio.DicaDaPreferencia = null;
            GanchosDoRefugio.AvisarTodos = null;
            GanchosDoRefugio.Lotacao = null;
            GanchosDoRefugio.TemMoradorNoNucleo = null;
            ConstrucoesNoMundo.PontoDoRefugio = null;
        }

        (int moradores, int limite) Lotacao() => (Ocupadas, Vagas);

        // (lido no anfitrião, no DesmontarDaBaseRpc) o núcleo nesta posição é o do refúgio e tem morador. (A revisão do fluxo:
        // o núcleo de agora, pela regra do NucleoDoRefugio, e não só o ponto fixado: com o núcleo fixado apagado quando não
        // havia ninguém, o refúgio passa ao de maior nível, e esse também fica preso enquanto houver morador)
        bool TemMoradorNoNucleo(Vector3 p) => Ocupadas > 0 && ConstrucoesNoMundo.NucleoDoRefugio(out var n) && (p - n.pos).sqrMagnitude < 2f * 2f;

        // ------------------------------------------------------------------ as vagas (em qualquer máquina)

        /// <summary>As fichas vivas (as Indo contam: a vaga já é delas). Em qualquer máquina (a lista é de rede).</summary>
        public int Ocupadas
        {
            get
            {
                var fichas = Fichas;
                if (fichas == null) return 0;
                int n = 0;
                for (int i = 0; i < fichas.Count; i++)
                    if (fichas[i].estado != (byte)EstadoDoRecrutado.Morto) n++;
                return n;
            }
        }

        /// <summary>O limite de moradores, pelo nível do núcleo do refúgio (0 sem núcleo).</summary>
        public int Vagas => ConstrucoesNoMundo.VagasDoRefugio();
        public bool TemVaga => Vagas > Ocupadas;

        /// <summary>No anfitrião: um aviso na tela de todos os jogadores.</summary>
        public static void AvisarTodos(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return;
            foreach (var j in JogadorRede.Todos)
                if (j != null && j.IsSpawned && j.Inventario != null) j.Inventario.AvisarDono(texto);   // (o AvisarDono só manda no anfitrião)
        }

        /// <summary>Anfitrião: no primeiro morador, o refúgio fica preso ao núcleo de agora (o de maior nível).</summary>
        internal void FixarORefugio()
        {
            if (temRefugio || !ConstrucoesNoMundo.NucleoDoRefugio(out var n)) return;
            temRefugio = true;
            refugio = n.pos;
            ConstrucoesNoMundo.PontoDoRefugio = refugio;
            Debug.Log($"[Recrutamento] O refúgio ficou no núcleo em {refugio} (nível {ConstrucoesNoMundo.NivelDoNucleo(n)}).");
        }

        // ------------------------------------------------------------------ o ciclo (só no anfitrião)

        void Update()
        {
            bool rodando = _s != null && _s.IsSpawned && _s.IsServer;
            if (!rodando)
            {
                if (_rodando) Parar();
                _rodando = false;
                return;
            }
            _rodando = true;
            // o save vai para a lista assim que o anfitrião está na rede, mesmo desligado: os ganchos do carro quebrado (a
            // geração, quem saiu, quem segura, a mudança de lugar) rodam sem esperar o Ligada (e sempre antes da espera)
            if (_doSave != null) AplicarOSave();
            if (!RegrasDaParteB.Ligada) return;
            // (10/12/2026, a revisão integrada da rede e do save) as fichas do save (M8) entram antes da espera: o save aplicado
            // antes de ligar deixava a lista das fichas vazia no primeiro quadro ligado, e o ConferirAEspera via vaga num
            // refúgio cheio (quem esperava saía na hora, e o refúgio passava do limite)
            if (_recrutadosDoSave != null) AplicarOsRecrutados();
            float agora = Time.time;
            if (agora >= _proximaConferencia)
            {
                _proximaConferencia = agora + 5f;
                ConferirOsCandidatos();
            }
            if (agora >= _proximaEspera)
            {
                _proximaEspera = agora + 2f;
                ConferirAEspera();
            }
            TiqueDosRecrutados(agora);
        }

        /// <summary>M8 (RefugioDoMundo.Fichas.cs): as chegadas, o tique horário e os corpos. No anfitrião, a cada quadro, ligado.</summary>
        partial void TiqueDosRecrutados(float agora);

        // o anfitrião saiu da rede (o fim da partida): tudo do começo na próxima
        void Parar()
        {
            temRefugio = false;
            refugio = Vector3.zero;
            ConstrucoesNoMundo.PontoDoRefugio = null;
            geracoesDosCarros.Clear();
            proximoRecrutado = 1;
            ChanceForcada = -1;
            _doSave = null;
            _copiaDosCarrosEm = -1;
            _copiaDosCarros = null;
        }

        // ------------------------------------------------------------------ a espera e a conferência (no anfitrião)

        // com vaga, o candidato Esperando mais antigo (o menor desde) vira ficha e sai para o refúgio
        void ConferirAEspera()
        {
            var lista = Candidatos;
            if (lista == null || !TemVaga) return;
            // (10/12/2026, a revisão integrada) a mata ainda sem a lista (o save dela entra no Comecar, que espera o chão do
            // Lakewood): quem espera num acampamento fica para depois (o MarcarSaida se perdia, e ele nascia de novo lá)
            var mata = AcampamentosDaMata.Instancia;
            bool mataPendente = mata != null && mata.Quantos == 0;
            int melhor = -1;
            float menor = float.MaxValue;
            for (int k = 0; k < lista.Count; k++)
            {
                var c = lista[k];
                if (c.estado != (byte)EstadoDoCandidato.Esperando || c.desde >= menor) continue;
                if (mataPendente && c.chave.origem == OrigemDoNpc.Mata) continue;
                menor = c.desde;
                melhor = k;
            }
            if (melhor < 0) return;
            var cand = lista[melhor];
            var corpo = CorpoDe(cand.chave);
            string nome = corpo != null ? corpo.Nome : NomeDe(cand);
            if (!OrigemViva(cand.chave, corpo))
            {
                cand.estado = (byte)EstadoDoCandidato.Perdido;
                lista[melhor] = cand;
                Debug.Log($"[Recrutamento] {nome} ({Origem(cand.chave)}) não pode mais vir (a origem morreu ou ficou hostil): candidato perdido.");
                return;
            }
            FixarORefugio();
            if (corpo != null) CopiarAIdentidade(ref cand, corpo);
            cand.estado = (byte)EstadoDoCandidato.Saiu;
            Vector3 de = corpo != null ? corpo.transform.position : LugarDaOrigem(cand.chave);
            if (!NovaFicha(cand, HorasDeViagem(de), corpo))
            {
                cand.estado = (byte)EstadoDoCandidato.Perdido;
                lista[melhor] = cand;
                return;
            }
            lista[melhor] = cand;
            if (corpo != null)
            {
                corpo.Falar(Frase.Partindo, true);
                corpo.ComecarAPartir(PontoDeSaida(corpo));
            }
            if (cand.chave.origem == OrigemDoNpc.Mata) AcampamentosDaMata.Instancia?.MarcarSaida(cand.chave.lugar, cand.chave.indice);
            AvisarTodos($"{nome} soube que abriu uma vaga e está a caminho do refúgio.");
            Debug.Log($"[Recrutamento] Vaga aberta: {nome} saiu da espera ({Origem(cand.chave)}; {(corpo != null ? "partindo do lugar" : "sem corpo no mundo")}; vagas {Ocupadas}/{Vagas}).");
        }

        // a cada 5 s: a origem perdida (morreu, ficou hostil, o lugar sumiu), a espera vencida e o relógio que voltou
        void ConferirOsCandidatos()
        {
            var lista = Candidatos;
            if (lista == null) return;
            float agora = RegrasDaParteB.HorasAgora;
            int hoje = RegrasDaParteB.Hoje;
            for (int k = 0; k < lista.Count; k++)
            {
                var c = lista[k];
                var estado = (EstadoDoCandidato)c.estado;
                if (estado != EstadoDoCandidato.Recusou && estado != EstadoDoCandidato.Esperando) continue;
                bool mudou = false;
                // o relógio que voltou (outro save, o F1): ninguém espera para sempre, e a recusa de um dia "futuro" não
                // trava a conversa nem segura o carro por dias
                if (c.desde > agora + 1f)
                {
                    c.desde = agora;
                    mudou = true;
                }
                if (c.dia > hoje)
                {
                    c.dia = hoje;
                    mudou = true;
                }
                if (!OrigemViva(c.chave, CorpoDe(c.chave)))
                {
                    c.estado = (byte)EstadoDoCandidato.Perdido;
                    lista[k] = c;
                    Debug.Log($"[Recrutamento] {NomeDe(c)} ({Origem(c.chave)}) não pode mais ser convidado (a origem morreu ou ficou hostil): candidato perdido.");
                    continue;
                }
                if (estado == EstadoDoCandidato.Esperando && agora - c.desde > 24f * RegrasDaParteB.DiasDeEspera)
                {
                    c.estado = (byte)EstadoDoCandidato.Recusou;
                    c.dia = hoje;   // (pode ser convidado de novo amanhã)
                    mudou = true;
                    Debug.Log($"[Recrutamento] {NomeDe(c)} cansou de esperar a vaga ({Origem(c.chave)}).");
                }
                if (mudou) lista[k] = c;
            }
        }

        // ------------------------------------------------------------------ os candidatos e as fichas (no anfitrião)

        /// <summary>O índice do candidato com esta chave (a chave inteira), ou -1. Em qualquer máquina.</summary>
        internal int IndiceDoCandidato(ChaveDoNpc chave)
        {
            var lista = Candidatos;
            if (lista == null) return -1;
            for (int k = 0; k < lista.Count; k++)
                if (lista[k].chave.Equals(chave)) return k;
            return -1;
        }

        /// <summary>O candidato com esta chave (falso: Livre, nunca ouviu o convite). Em qualquer máquina.</summary>
        internal bool CandidatoDe(ChaveDoNpc chave, out CandidatoNaRede candidato)
        {
            int k = IndiceDoCandidato(chave);
            var lista = Candidatos;
            candidato = k >= 0 ? lista[k] : default;
            return k >= 0;
        }

        /// <summary>O corpo vivo no mundo com esta chave (nesta máquina), ou null.</summary>
        internal static Sobrevivente CorpoDe(ChaveDoNpc chave)
        {
            if (chave.origem == OrigemDoNpc.Nenhuma) return null;
            foreach (var s in Sobrevivente.Todos)
                if (s != null && s.IsSpawned && !s.Morto && s.Chave.Equals(chave)) return s;
            return null;
        }

        /// <summary>O nome de quem só existe no papel (o mesmo do corpo: a semente e o corpo de mulher ou de homem).</summary>
        internal static string NomeDe(CandidatoNaRede c) => NomesDosNpcs.Nome(c.chave.semente, c.mulher != 0);

        /// <summary>"carro 4, pessoa 1" ou "mata 3, pessoa 2" (para os logs).</summary>
        internal static string Origem(ChaveDoNpc chave) => chave.origem switch
        {
            OrigemDoNpc.Carro => $"carro {chave.lugar}, pessoa {chave.indice}",
            OrigemDoNpc.Mata => $"mata {chave.lugar}, pessoa {chave.indice}",
            OrigemDoNpc.Base => $"base aliada {chave.lugar}, pessoa {chave.indice}",   // (11/12/2026, a Parte C, lote 2)
            _ => "sem origem",
        };

        static void CopiarAIdentidade(ref CandidatoNaRede c, Sobrevivente s)
        {
            var id = s.Identidade.Value;
            c.roupa = id.roupa;
            c.arma = id.arma;
            c.branca = id.branca;
            c.mulher = (byte)(s.Mulher ? 1 : 0);
        }

        /// <summary>
        /// No anfitrião: a origem da pessoa ainda vale (viva e o lugar dela não hostil). O carro: nem Hostis nem Mortos, e o bit
        /// dela fora dos mortos da cena; a mata: o acampamento existe, não está Hostis e o bit dela fora dos mortos.
        /// </summary>
        internal bool OrigemViva(ChaveDoNpc chave, Sobrevivente corpo)
        {
            if (corpo != null && (!corpo.IsSpawned || corpo.Morto)) return false;
            int bit = 1 << Mathf.Clamp(chave.indice, 0, 7);
            switch (chave.origem)
            {
                case OrigemDoNpc.Mata:
                {
                    var m = AcampamentosDaMata.Instancia;
                    if (m == null || m.Quantos == 0) return true;   // (sem a mata, ou antes do sorteio e do save dela: nada a conferir)
                    if (chave.lugar >= m.Quantos) return false;   // (o F1 sorteou de novo: o lugar sumiu)
                    var d = m.Dados(chave.lugar);
                    return d.estado != (byte)EstadoDaMata.Hostis && (d.mortos & bit) == 0;
                }
                case OrigemDoNpc.Carro:
                {
                    var c = CarrosQuebradosDoMundo.Instancia;
                    if (c == null) return true;
                    var e = c.Estado(chave.lugar);
                    if (e == EstadoDoCarroQuebrado.Hostis || e == EstadoDoCarroQuebrado.Mortos) return false;
                    return (MortosDoCarro(c, chave.lugar) & bit) == 0;
                }
                case OrigemDoNpc.Base:
                {
                    // (11/12/2026, a Parte C, lote 2) a base aliada: o acampamento não hostil (o corpo vivo já foi conferido em
                    // cima); SEM o bit do posto: a cidadela tem até 17 postos, e o bit de cima só vê 8
                    var a = AcampamentosDoMundo.Instancia;
                    return a == null || !a.Hostil(chave.lugar);
                }
                default:
                    return corpo != null;
            }
        }

        // os mortos de cada cena do carro (a cópia do save, refeita no máximo uma vez por quadro: o bit não é público)
        List<CenaDoCarroQuebrado> _copiaDosCarros;
        int _copiaDosCarrosEm = -1;

        byte MortosDoCarro(CarrosQuebradosDoMundo c, int q)
        {
            if (_copiaDosCarros == null || _copiaDosCarrosEm != Time.frameCount)
            {
                _copiaDosCarros = c.IsSpawned ? c.Copia() : null;
                _copiaDosCarrosEm = Time.frameCount;
            }
            return _copiaDosCarros != null && q >= 0 && q < _copiaDosCarros.Count ? _copiaDosCarros[q].mortos : (byte)0;
        }

        // onde fica a origem de quem não tem corpo no mundo (a viagem sai de lá)
        static Vector3 LugarDaOrigem(ChaveDoNpc chave)
        {
            if (chave.origem == OrigemDoNpc.Mata && AcampamentosDaMata.Instancia != null && chave.lugar < AcampamentosDaMata.Instancia.Quantos)
                return AcampamentosDaMata.Instancia.Dados(chave.lugar).centro;
            if (chave.origem == OrigemDoNpc.Carro && CarrosQuebradosDoMundo.Instancia != null
                && CarrosQuebradosDoMundo.Instancia.Pose(chave.lugar, out var carro, out _, out _)) return carro;
            if (chave.origem == OrigemDoNpc.Base && AcampamentosDoMundo.Instancia != null)
            {
                // (11/12/2026, a Parte C, lote 2) o meio da planta da base aliada
                var p = AcampamentosDoMundo.Instancia.Planta(chave.lugar);
                if (p != null) return new Vector3(p.Lugar.Centro.x, p.Lugar.Altura, p.Lugar.Centro.y);
            }
            return ConstrucoesNoMundo.NucleoDoRefugio(out var n) ? n.pos : Vector3.zero;
        }

        /// <summary>As horas da viagem até o núcleo do refúgio: 0,6 h por km, de 15 min a 4 h.</summary>
        internal static float HorasDeViagem(Vector3 de)
        {
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n)) return 2f;
            float km = new Vector2(n.pos.x - de.x, n.pos.z - de.z).magnitude / 1000f;
            return Mathf.Clamp(km * 0.6f, 0.25f, 4f);
        }

        /// <summary>
        /// No anfitrião: a ficha nova, Indo (chega em HorasAgora + horas). Antes, a origem viva; senão, nada é criado (quem
        /// chama põe o candidato em Perdido). Falso: não criou.
        /// </summary>
        internal bool NovaFicha(CandidatoNaRede cand, float horas, Sobrevivente corpo)
        {
            var fichas = Fichas;
            if (fichas == null) return false;
            if (!OrigemViva(cand.chave, corpo))
            {
                Debug.Log($"[Recrutamento] {NomeDe(cand)} ({Origem(cand.chave)}): a origem não vale mais; nenhuma ficha criada.");
                return false;
            }
            ushort id = ProximoId();
            if (id == 0)
            {
                Debug.LogError("[Recrutamento] Sem id livre para a ficha (1 a 999 em uso).");
                return false;
            }
            int semente = cand.chave.semente;
            fichas.Add(new FichaNaRede
            {
                id = id, chave = cand.chave, semente = semente, roupa = cand.roupa, arma = cand.arma, branca = cand.branca,
                mulher = cand.mulher, origem = (byte)cand.chave.origem, prefere = (byte)RegrasDaParteB.PreferenciaDe(semente),
                trabalho = (byte)TrabalhoDoRecrutado.Descanso, estado = (byte)EstadoDoRecrutado.Indo,
                fome = 70, cansaco = 20, vida = 100, voltaEm = RegrasDaParteB.HorasAgora + horas,
            });
            return true;
        }

        // o próximo id livre (gira de 1 a 999 pulando os em uso; 0: nenhum livre)
        ushort ProximoId()
        {
            var fichas = Fichas;
            for (int tentativa = 0; tentativa < 999; tentativa++)
            {
                int id = proximoRecrutado < 1 || proximoRecrutado > 999 ? 1 : proximoRecrutado;
                proximoRecrutado = (ushort)(id >= 999 ? 1 : id + 1);
                bool usado = false;
                for (int i = 0; fichas != null && i < fichas.Count; i++)
                    if (fichas[i].id == id)
                    {
                        usado = true;
                        break;
                    }
                if (!usado) return (ushort)id;
            }
            return 0;
        }

        /// <summary>
        /// Para onde quem aceitou anda antes de sumir: até 60 m para o lado do núcleo do refúgio (sem núcleo, para trás), pelo
        /// NavMesh. (10/12/2026, o teste C6: o ponto a 60 m na altura dele ficava, num morro, a mais de 5 m do NavMesh; o
        /// SetDestination falhava e ele ficava parado ao lado do jogador, sem sumir. Agora o ponto sai de um raio pelo NavMesh
        /// na direção, até a borda; se der menos de 40 m, tenta 45° e 90° para cada lado e fica com o mais longe.)
        /// </summary>
        internal static Vector3 PontoDeSaida(Sobrevivente s)
        {
            var p = s.transform.position;
            Vector3 dir = ConstrucoesNoMundo.NucleoDoRefugio(out var n) ? n.pos - p : -s.transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = -s.transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            dir.Normalize();
            if (SaidaPeloNavMesh(p, dir, 60f, 40f, out var melhor)) return melhor;
            var alvo = p + dir * 60f;
            if (UnityEngine.AI.NavMesh.SamplePosition(alvo, out var hit, 5f, UnityEngine.AI.NavMesh.AllAreas)) alvo = hit.position;
            return alvo;
        }
        static readonly float[] GirosDaSaida = { 0f, 45f, -45f, 90f, -90f };

        /// <summary>
        /// O ponto de saída pelo NavMesh (o PontoDeSaida e, desde o conserto de 10/12/2026, o PontoDeSaidaDoRefugio): de p posto
        /// no NavMesh (a 3 m), um raio pelo NavMesh na direção (no plano, até "longe" ou a borda), com a altura do fim ajustada a
        /// 20 m; se der menos de "bastante", tenta 45° e 90° para cada lado e fica com o mais longe. Falso: p fora do NavMesh,
        /// ou menos de 8 m em todas as direções.
        /// </summary>
        internal static bool SaidaPeloNavMesh(Vector3 p, Vector3 dir, float longe, float bastante, out Vector3 melhor)
        {
            melhor = p;
            if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var aqui, 3f, UnityEngine.AI.NavMesh.AllAreas)) return false;
            melhor = aqui.position;
            float maior = 0f;
            for (int k = 0; k < GirosDaSaida.Length; k++)
            {
                var fim = aqui.position + Quaternion.Euler(0f, GirosDaSaida[k], 0f) * dir * longe;
                UnityEngine.AI.NavMesh.Raycast(aqui.position, fim, out var borda, UnityEngine.AI.NavMesh.AllAreas);
                // (a altura do fim do raio: o NavMesh embaixo dele)
                NaAlturaDoNavMesh(borda.position, out var ponto);
                float dx = ponto.x - aqui.position.x, dz = ponto.z - aqui.position.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > maior) { maior = d; melhor = ponto; }
                if (d >= bastante) break;
            }
            return maior >= 8f;
        }

        /// <summary>
        /// O NavMesh embaixo (ou em cima) de um ponto dado no plano, a até 20 m na vertical. (10/12/2026, o conserto do posto:
        /// o mais perto em 3D de um ponto no ar sobre um morro fica morro acima, alguns metros para o lado; por isso, de novo a
        /// partir da altura achada, a 4 m.) Falso, sem NavMesh: fica o próprio ponto.
        /// </summary>
        internal static bool NaAlturaDoNavMesh(Vector3 ponto, out Vector3 noNavMesh)
        {
            noNavMesh = ponto;
            if (!UnityEngine.AI.NavMesh.SamplePosition(ponto, out var a, 20f, UnityEngine.AI.NavMesh.AllAreas)) return false;
            var q = new Vector3(ponto.x, a.position.y, ponto.z);
            noNavMesh = UnityEngine.AI.NavMesh.SamplePosition(q, out var b, 4f, UnityEngine.AI.NavMesh.AllAreas) ? b.position : a.position;
            return true;
        }

        // ------------------------------------------------------------------ a comida do depósito (seção 8.3; o M8 também usa)

        /// <summary>
        /// É comida para os moradores: a comida e a bebida do jogo com fome (Itens.Loot(i).fome &gt; 0), menos o cru (o peixe
        /// cru, a carne crua e os cogumelos crus, que fazem mal) e a amanita. As iscas não entram (são material, sem fome).
        /// </summary>
        public static bool EhComidaDoRefugio(Item i)
        {
            var l = Itens.Loot(i);
            if (l == null || l.fome <= 0f || (l.tipo != TipoDeLoot.Comida && l.tipo != TipoDeLoot.Bebida)) return false;
            return !Itens.EhPeixeCru(i) && i != Item.CarneCrua && i != Item.Cogumelos && i != Item.Amanita;
        }

        static readonly List<int> _depositos = new List<int>();

        /// <summary>As unidades de comida nos depósitos do refúgio (as estantes 63000+; EstantesDoBunker.Guardados é de rede).</summary>
        public static int ComidaNoDeposito()
        {
            var estantes = EstantesDoBunker.Instancia;
            if (estantes == null || !estantes.IsSpawned) return 0;
            ConstrucoesNoMundo.DepositosDoRefugio(_depositos);
            if (_depositos.Count == 0) return 0;
            var guardados = estantes.Guardados;
            int n = 0;
            for (int k = 0; k < guardados.Count; k++)
            {
                var g = guardados[k];
                if (g.estante < ConstrucoesNoMundo.BaseDosDepositos || !_depositos.Contains(g.estante) || !EhComidaDoRefugio(g.item)) continue;
                n += Itens.Quantos(g.item, g.qtd);
            }
            return n;
        }

        // ------------------------------------------------------------------ o save (no anfitrião)

        sealed class DoSave
        {
            public readonly List<CandidatoNaRede> candidatos = new List<CandidatoNaRede>();
            public readonly List<int> geracoes = new List<int>();
            public bool temRefugio;
            public Vector3 refugio;
        }

        DoSave _doSave;

        /// <summary>No anfitrião (o SobreviventesDoMundo.CopiarOsCandidatos): os candidatos, as gerações e o refúgio.</summary>
        internal void CopiarParaOSave(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            // o save ainda não aplicado (a Parte B não ligou nesta sessão): o que veio do arquivo fica como está
            if (_doSave != null) return;
            if (m.candidatosDoRefugio == null) m.candidatosDoRefugio = new List<Salvar.CandidatoSalvo>();
            if (m.geracoesDosCarros == null) m.geracoesDosCarros = new List<int>();
            m.candidatosDoRefugio.Clear();
            var lista = Candidatos;
            for (int k = 0; lista != null && k < lista.Count; k++)
            {
                var c = lista[k];
                m.candidatosDoRefugio.Add(new Salvar.CandidatoSalvo
                {
                    origem = (int)c.chave.origem, indice = c.chave.indice, lugar = c.chave.lugar, semente = c.chave.semente,
                    estado = c.estado, tentativas = c.tentativas, dia = c.dia, roupa = c.roupa, arma = (int)c.arma,
                    branca = (int)c.branca, mulher = c.mulher, desde = c.desde,
                });
            }
            m.geracoesDosCarros.Clear();
            m.geracoesDosCarros.AddRange(geracoesDosCarros);
            m.refugio = refugio;
            m.temRefugio = temRefugio;
            m.proximoRecrutado = proximoRecrutado;   // (as fichas vão pelo M8; o número fica aqui)
        }

        /// <summary>No anfitrião (o SobreviventesDoMundo.RestaurarOsCandidatos): guarda; aplica no primeiro Update ligado.</summary>
        internal void GuardarDoSave(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            var d = new DoSave { temRefugio = m.temRefugio, refugio = m.refugio };
            if (m.candidatosDoRefugio != null)
                foreach (var s in m.candidatosDoRefugio)
                {
                    if (s == null || s.origem <= 0 || s.origem > (int)OrigemDoNpc.Base) continue;   // (11/12/2026, a Parte C, lote 2: até a Base)
                    d.candidatos.Add(new CandidatoNaRede
                    {
                        chave = new ChaveDoNpc
                        {
                            origem = (OrigemDoNpc)s.origem, indice = (byte)Mathf.Clamp(s.indice, 0, 255),
                            lugar = (ushort)Mathf.Clamp(s.lugar, 0, ushort.MaxValue), semente = s.semente,
                        },
                        estado = (byte)Mathf.Clamp(s.estado, 0, (int)EstadoDoCandidato.Perdido),
                        tentativas = (byte)Mathf.Clamp(s.tentativas, 0, 255),
                        dia = s.dia,
                        desde = s.desde,
                        roupa = (byte)Mathf.Clamp(s.roupa, 0, 255),
                        arma = (Combat.TipoDeArma)s.arma,
                        branca = (Item)Mathf.Clamp(s.branca, 0, 255),
                        mulher = (byte)(s.mulher != 0 ? 1 : 0),
                    });
                }
            if (m.geracoesDosCarros != null)
                foreach (int g in m.geracoesDosCarros) d.geracoes.Add(Mathf.Max(0, g));
            _doSave = d;
        }

        /// <summary>
        /// No anfitrião, dos ganchos do carro quebrado: o save guardado vai para a lista antes da resposta (o Update do carro
        /// pode rodar no quadro do save, antes deste; sem isso, a geração saía 0 e a mudança de lugar se perdia no save).
        /// </summary>
        void AplicarOSavePendente()
        {
            if (_doSave != null && _s != null && _s.IsSpawned && _s.IsServer) AplicarOSave();
        }

        void AplicarOSave()
        {
            var d = _doSave;
            _doSave = null;
            var lista = Candidatos;
            if (d == null || lista == null) return;
            lista.Clear();
            int esperando = 0, saiu = 0;
            foreach (var c in d.candidatos)
            {
                lista.Add(c);
                if (c.estado == (byte)EstadoDoCandidato.Esperando) esperando++;
                else if (c.estado == (byte)EstadoDoCandidato.Saiu) saiu++;
            }
            geracoesDosCarros.Clear();
            geracoesDosCarros.AddRange(d.geracoes);
            temRefugio = d.temRefugio;
            refugio = d.refugio;
            ConstrucoesNoMundo.PontoDoRefugio = temRefugio ? refugio : (Vector3?)null;
            Debug.Log($"[Recrutamento] {d.candidatos.Count} candidatos do save ({esperando} esperando vaga, {saiu} já saíram); "
                      + (temRefugio ? $"o refúgio fica no núcleo em {refugio}." : "ainda sem refúgio."));
        }
    }
}
