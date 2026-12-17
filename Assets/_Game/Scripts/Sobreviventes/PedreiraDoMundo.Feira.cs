using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Salvar;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// Os feirantes da cidade do clã (12/12/2026, a Parte C, lote 3, onda 2: o F11c, o projeto 13), o lado do
    /// MoradoresDaPedreira (só no anfitrião; os ganchos são os métodos parciais que o F11c pôs no PedreiraDoMundo.Moradores.cs):
    ///  - <b>quem vende</b>: 2 dos moradores que sobraram (os bits vivos), não gente nova: os vivos de todas as casas (menos a do
    ///    chefe) numa ordem pela semente da partida; o 1º vende na banca 0 e o 2º na banca 1. Quem morre sai da conta: o próximo vivo
    ///    assume no dia em que nascer (a escolha não é salva: os mesmos vivos dão os mesmos feirantes);
    ///  - <b>quando</b>: com a feira aberta (a Parte C ligada e a pedreira Conquistado), das 8h às 18h. Nessas horas o feirante não
    ///    nasce em casa: nasce ao lado da banca (o "de fora" do F11b, com um jogador a 250 m da praça e ninguém vendo a banca a
    ///    120 m), de pé, com o papel Comerciante e o índice 16 + a banca (a identidade: o E e o comércio nas duas máquinas), sem a
    ///    agenda da casa (o casaDoMorador -1: o FicarNoPosto de hoje). Se às 8h ele estiver em casa, sai quando ninguém o vê nem
    ///    vê a banca, e nasce na banca no próximo tique; às 18h (ou sem ninguém a 300 m da praça por 20 s) sai quando ninguém o vê,
    ///    e volta a ser um morador de dentro como os outros;
    ///  - o "de fora" de posto 1 ou 2 (só o feirante nasce fora com esses postos) sai pela mesma regra do de fora do F11b.
    /// O estoque, a reposição e o save ficam no <see cref="FeiraDaPedreira"/>; o comércio, no AcampamentosDoMundo.Feira.cs.
    /// </summary>
    public sealed partial class MoradoresDaPedreira
    {
        public const string NomeDoFeirante = "Feirante do clã";

        // a escolha dos feirantes (refeita no máximo uma vez por quadro): o h * 4 + k de cada banca com feirante (-1: ninguém)
        readonly int[] _feirantes = new int[FeiraDaCidadeDoCla.BancasComFeirante];
        int _quadroDosFeirantes = -1;
        // desde quando ninguém está a 300 m da praça (o feirante de posto 1 ou 2; o de posto 0 é o de fora do F11b)
        readonly float[] _feiranteLongeDesde = new float[Casas * 4];
        // (a ação 221 do F1) até quando o feirante nasce mesmo com alguém vendo a banca
        float _feiraSemVistaAte = -1f;

        /// <summary>A hora é de feira (8h–18h).</summary>
        public static bool HoraDaFeira(float hora) => hora >= FeiraDaCidadeDoCla.AbreAs && hora < FeiraDaCidadeDoCla.FechaAs;

        /// <summary>Qualquer máquina: a feira aberta e na hora (os feirantes nas bancas).</summary>
        public static bool FeiraDeDia => AcampamentosDoMundo.FeiraAberta && HoraDaFeira(CicloDoDia.Hora);

        // a ordem dos vivos pela semente da partida (o mesmo mundo, os mesmos vivos: os mesmos feirantes)
        static int OrdemDoFeirante(int h, int k)
        {
            var mundo = MundoDoJogo.Pronto;
            unchecked
            {
                int x = (mundo != null ? mundo.SementeDaPartida : 0) * 92821 + (h * 4 + k) * 68917 + 0x7C1A;
                x ^= x >> 13;
                x *= 0x5bd1e995;
                return x ^ (x >> 15);
            }
        }

        void EscolherOsFeirantes()
        {
            if (_quadroDosFeirantes == Time.frameCount) return;
            _quadroDosFeirantes = Time.frameCount;
            for (int b = 0; b < _feirantes.Length; b++) _feirantes[b] = -1;
            if (!_casasProntas) return;
            var vivos = new List<(int ordem, int chave)>();
            foreach (var c in _casas)
            {
                if (c == null || c.moram <= 0 || c.h == LotesDaCidadeDoCla.CasaDoChefe) continue;
                for (int k = 0; k < c.moram; k++)
                    if (!Morto(c.h, k)) vivos.Add((OrdemDoFeirante(c.h, k), c.h * 4 + k));
            }
            vivos.Sort((a, b) => a.ordem != b.ordem ? a.ordem.CompareTo(b.ordem) : a.chave.CompareTo(b.chave));
            for (int b = 0; b < _feirantes.Length && b < vivos.Count; b++) _feirantes[b] = vivos[b].chave;
        }

        /// <summary>No anfitrião: o morador (h, k) é o feirante de uma banca (a feira aberta ou não: só a escolha).</summary>
        internal bool Feirante(int h, int k, out int banca)
        {
            EscolherOsFeirantes();
            int chave = h * 4 + k;
            for (banca = 0; banca < _feirantes.Length; banca++)
                if (_feirantes[banca] == chave) return true;
            banca = -1;
            return false;
        }

        /// <summary>No anfitrião: o lugar do feirante da banca (ao lado do balcão, no NavMesh se houver) e o giro (de frente para a rua).</summary>
        internal static bool PontoDaBanca(int banca, out Vector3 ponto, out float giro)
        {
            ponto = default;
            giro = 0f;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null || !FeiraDaCidadeDoCla.ComFeirante(banca)) return false;
            var uv = FeiraDaCidadeDoCla.FeiranteNoQuadro(banca);
            var q = FeiraDaCidadeDoCla.NoMapa(uv);
            ponto = OrigemDeLakewood.NoMundo(new Vector3(q.x, chao.Altura(q.x, q.y), q.y));
            if (NavMesh.SamplePosition(ponto, out var hit, 0.6f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - ponto.y) < 0.8f) ponto = hit.position;
            var f = FeiraDaCidadeDoCla.NoMapa(uv + FeiraDaCidadeDoCla.Frente(banca)) - q;
            giro = Mathf.Atan2(f.x, f.y) * Mathf.Rad2Deg;
            return true;
        }

        // ------------------------------------------------------------------ os ganchos do PedreiraDoMundo.Moradores.cs

        // o Zerar (o começo de cada partida): a escolha, os "longe desde" e a ação 221 de volta (o componente fica entre as
        // partidas, e o Time.time não volta a zero: um "longe desde" da partida de antes tirava o feirante de posto 1 ou 2 na hora)
        partial void ZerarAFeira()
        {
            for (int b = 0; b < _feirantes.Length; b++) _feirantes[b] = -1;
            _quadroDosFeirantes = -1;
            for (int i = 0; i < _feiranteLongeDesde.Length; i++) _feiranteLongeDesde[i] = -1f;
            _feiraSemVistaAte = -1f;
        }

        // o Povoar: na hora da feira, o feirante (h, k) não nasce em casa; nasce na banca (com a fila do de fora)
        partial void PovoarAFeira(Casa c, int k, float pracaPerto, ref bool naFeira, ref int teto)
        {
            if (!FeiraDeDia || !Feirante(c.h, k, out int banca)) return;
            naFeira = true;
            if (teto <= 0 || pracaPerto > RegrasDoLote3.OsDeForaAte) return;
            if (!PontoDaBanca(banca, out var p, out _)) return;
            if (Time.time >= _feiraSemVistaAte && AlguemVe(p + Vector3.up * 1.2f, RegrasDoLote3.VistaDosDeFora)) return;
            _fila.Add(new ANascer { h = c.h, k = k, fora = true });
            teto--;
        }

        // o Nascer (o de fora): o feirante nasce ao lado da banca dele, e não no quintal
        partial void PontoNaFeira(Casa c, int k, ref bool naFeira, ref Vector3 ponto, ref float giro)
        {
            if (!FeiraDeDia || !Feirante(c.h, k, out int banca) || !PontoDaBanca(banca, out var p, out float g)) return;
            ponto = p;
            giro = g;
            naFeira = true;
        }

        // o Nascer, antes do Preparar: o feirante com o papel Comerciante e o índice da banca (o E e o comércio, nas duas máquinas)
        partial void ParaAFeira(Casa c, ANascer a, ref IdentidadeDoSobrevivente quem)
        {
            if (!a.fora || !FeiraDeDia || !Feirante(c.h, a.k, out int banca)) return;
            quem.papel = PapelDoSobrevivente.Comerciante;
            quem.indice = (byte)(AcampamentosDoMundo.PrimeiraBancaNaIdentidade + banca);
        }

        // o Nascer, depois dos campos do morador: o feirante sem a agenda da casa (o casaDoMorador -1: o FicarNoPosto de hoje, de pé
        // ao lado da banca, virado para a rua); o nome e a primeira saudação
        partial void NaFeira(Casa c, ANascer a, Sobrevivente sob)
        {
            // (a mesma conta do ParaAFeira, no mesmo quadro: a identidade só entra na rede no Spawn)
            if (sob == null || !a.fora || !FeiraDeDia || !Feirante(c.h, a.k, out int banca)) return;
            sob.casaDoMorador = -1;
            sob.moradorDeFora = true;
            sob.nome = NomeDoFeirante;
            sob.proximaSaudacao = Time.time + 5f;
            _feiranteLongeDesde[c.h * 4 + a.k] = -1f;
            AcampamentosDoMundo.CategoriaDaFeira(banca, out var categoria);
            Debug.Log($"[Feira] casa {c.h + 1}, posto {a.k}: o feirante da banca {banca} ({PrecosDosSobreviventes.Nome(categoria)}) nasceu ao lado dela.");
        }

        // o Sair (cada casa, depois do de fora do F11b): o feirante que não é mais da banca (18h, a escolha mudou), o de fora de
        // posto 1 ou 2 longe da praça, e o morador de dentro que é o feirante da hora (vai para a banca)
        partial void SairDaFeira(Casa c, float agora, float pracaPerto, bool diaDeFora)
        {
            bool combate = c.grupo != null && c.grupo.estado == EstadoDoGrupo.Combate;
            bool feiraDeDia = FeiraDeDia;
            bool longe = pracaPerto > RegrasDoLote3.OsDeForaSaemAlem;
            for (int k = 0; k < c.gente.Length; k++)
            {
                var s = c.gente[k];
                if (s == null || s.Morto) continue;
                int chave = c.h * 4 + k;
                int banca = -1;
                bool quer = feiraDeDia && Feirante(c.h, k, out banca);
                var id = s.Identidade.Value;
                bool naBanca = id.papel == PapelDoSobrevivente.Comerciante;
                int b = id.indice - AcampamentosDoMundo.PrimeiraBancaNaIdentidade;
                string porque = null;
                if (naBanca)
                {
                    if (!quer || b != banca) porque = !feiraDeDia ? "a feira fechou (a hora)" : "a banca é de outro agora";
                }
                else if (s.moradorDeFora)
                {
                    // (o de posto 0 é do F11b; os de posto 1 e 2 só nascem fora como feirantes, mas se a escolha mudou no meio do caminho)
                    if (k == 0) continue;
                    if (!diaDeFora) porque = "entrou em casa";
                }
                else if (quer)
                {
                    // o feirante da hora está em casa: vai para a banca (sai quando ninguém o vê nem vê a banca; nasce lá no próximo tique)
                    // (16/12/2026, o conserto do Play, D1 da feira) na janela da ação 221 (o teste), sem olhar a vista: o feirante que já
                    // estava em casa também vai (antes, a 221 só valia para quem ainda ia nascer)
                    bool semVista = Time.time < _feiraSemVistaAte;
                    if (combate || (!semVista && AlguemVe(s.transform.position + Vector3.up * 1.2f, 999f))) continue;
                    if (!semVista && PontoDaBanca(banca, out var pb, out _) && AlguemVe(pb + Vector3.up * 1.2f, RegrasDoLote3.VistaDosDeFora)) continue;
                    Tirar(s);
                    c.gente[k] = null;
                    Debug.Log($"[Feira] casa {c.h + 1}, posto {k}: saiu de casa para a banca {banca} (a hora da feira).");
                    continue;
                }
                else continue;
                // longe da praça por 20 s (o de posto 0 já sai pelo de fora do F11b)
                if (porque == null && k > 0)
                {
                    if (!longe) _feiranteLongeDesde[chave] = -1f;
                    else if (_feiranteLongeDesde[chave] < 0f) _feiranteLongeDesde[chave] = agora;
                    else if (agora - _feiranteLongeDesde[chave] >= RegrasDoLote3.SegundosParaSair) porque = $"ninguém a {RegrasDoLote3.OsDeForaSaemAlem:0} m da praça";
                }
                if (porque == null || combate || AlguemVe(s.transform.position + Vector3.up * 1.2f, 999f)) continue;
                Tirar(s);
                c.gente[k] = null;
                _feiranteLongeDesde[chave] = -1f;
                Debug.Log($"[Feira] casa {c.h + 1}, posto {k}: {(naBanca ? "o feirante" : "o de fora")} saiu ({porque}).");
            }
        }

        // ------------------------------------------------------------------ o F1 (as ações 220 e 221)

        /// <summary>No anfitrião (a ação 221): os feirantes nascem nos próximos 5 s mesmo com alguém vendo a banca (o teste).</summary>
        internal void FeiraSemVista(float segundos) => _feiraSemVistaAte = Time.time + segundos;

        /// <summary>No anfitrião (a ação 220): os feirantes de cada banca, no texto (quem, de que casa, onde, a que distância).</summary>
        internal string FeirantesNoTexto()
        {
            if (!_casasProntas) return "  as casas ainda não estão prontas (ninguém perto da pedreira?)";
            var sb = new StringBuilder();
            for (int b = 0; b < FeiraDaCidadeDoCla.BancasComFeirante; b++)
            {
                EscolherOsFeirantes();
                int chave = _feirantes[b];
                AcampamentosDoMundo.CategoriaDaFeira(b, out var categoria);
                sb.Append($"  banca {b} ({PrecosDosSobreviventes.Nome(categoria)}): ");
                if (chave < 0)
                {
                    sb.Append("ninguém (sem vivos)\n");
                    continue;
                }
                int h = chave / 4, k = chave % 4;
                var s = _casas[h] != null ? _casas[h].gente[k] : null;
                sb.Append($"o morador da casa {h + 1}, posto {k}");
                PontoDaBanca(b, out var pb, out _);
                if (s == null) sb.Append(" (não está na cena)");
                else
                {
                    var id = s.Identidade.Value;
                    bool comercio = s.Comercio(out int a, out int banca, out _);
                    float d = Vector3.Distance(s.transform.position, pb);
                    sb.Append($": {(id.papel == PapelDoSobrevivente.Comerciante ? "na banca" : s.moradorDeFora ? "fora" : "em casa")}, a {d:0.0} m do lugar da banca, "
                        + $"o papel {id.papel}, o índice {id.indice}, o comércio {(comercio ? $"abre (acampamento {a}, banca {banca})" : "não abre")}, o lado {s.Lado}, "
                        + $"{(s.agente != null && s.agente.enabled ? "com o agente" : "sem o agente")}, {s.Atividade}");
                }
                sb.Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }
    }

    /// <summary>
    /// O estoque da feira da pedreira (12/12/2026, a Parte C, lote 3, onda 2: o F11c). Um MonoBehaviour comum (fora da rede),
    /// no objeto do SobreviventesDoMundo, posto no começo de cada partida (como o MoradoresDaPedreira). Só o anfitrião age, a cada
    /// 0,5 s, com o save do lote 3 já aplicado e a feira aberta: as linhas da feira na NetworkList do comércio (do save ou da
    /// semente; de novo se a partida as limpar), a reposição a cada amanhecer (6h), o "Precisa de alguma coisa?" do feirante a
    /// 4,5 m (a cada 40 s, como nos acampamentos) e o save (o Lote3Salvo.estoqueDaFeira e o diaDaFeira, pelo Preencher).
    /// </summary>
    public sealed class FeiraDaPedreira : MonoBehaviour
    {
        public static FeiraDaPedreira Instancia { get; private set; }
        const float Tique = 0.5f, SaudacaoACada = 40f, SaudacaoAte = 4.5f;

        int[] _estoque;          // a última cópia das linhas da feira (o save; e para pôr de volta se a partida as limpar)
        int _dia = -1;           // o dia da última reposição
        bool _aberta, _abertaVista;
        float _proximoTique;

        static bool Servidor => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkManager.Singleton.IsServer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAInstancia() => Instancia = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Inscrever()
        {
            GanchosDaParteC.AoComecarAPartida -= AoComecarAPartida;
            GanchosDaParteC.AoComecarAPartida += AoComecarAPartida;
        }

        static void AoComecarAPartida()
        {
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null) return;
            var f = sdm.GetComponent<FeiraDaPedreira>();
            if (f == null) f = sdm.gameObject.AddComponent<FeiraDaPedreira>();
            f.Zerar();
        }

        void Awake() => Instancia = this;

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        void OnEnable()
        {
            Instancia = this;
            GanchosDoLote3.Preencher -= Preencher;
            GanchosDoLote3.Preencher += Preencher;
            GanchosDoLote3.AoRestaurar -= AoRestaurar;
            GanchosDoLote3.AoRestaurar += AoRestaurar;
        }

        void OnDisable()
        {
            GanchosDoLote3.Preencher -= Preencher;
            GanchosDoLote3.AoRestaurar -= AoRestaurar;
        }

        void Zerar()
        {
            _estoque = null;
            _dia = -1;
            _aberta = _abertaVista = false;
            _proximoTique = 0f;
        }

        // ------------------------------------------------------------------ o save (só no anfitrião)

        void Preencher(Lote3Salvo s)
        {
            if (s == null) return;
            var ac = AcampamentosDoMundo.Instancia;
            var agora = ac != null && ac.IsSpawned ? ac.CopiarOEstoqueDaFeira() : null;
            if (agora != null) _estoque = agora;
            s.estoqueDaFeira = _estoque != null ? (int[])_estoque.Clone() : new int[0];
            s.diaDaFeira = _dia;
        }

        void AoRestaurar(Lote3Salvo s)
        {
            if (s == null) return;
            _estoque = s.estoqueDaFeira != null && s.estoqueDaFeira.Length > 0 ? (int[])s.estoqueDaFeira.Clone() : null;
            _dia = s.diaDaFeira;
            if (_estoque != null) Debug.Log($"[Feira] Do save: {_estoque.Length} produtos no estoque da feira (a última reposição no dia {_dia}).");
        }

        // ------------------------------------------------------------------ o tique (só no anfitrião)

        void Update()
        {
            if (!Servidor || Time.time < _proximoTique) return;
            _proximoTique = Time.time + Tique;
            try { Tiquetaque(); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        void Tiquetaque()
        {
            var ac = AcampamentosDoMundo.Instancia;
            var sdm = SobreviventesDoMundo.Instancia;
            if (ac == null || !ac.IsSpawned || sdm == null || !sdm.IsSpawned || !sdm.Lote3Aplicado) return;
            bool aberta = AcampamentosDoMundo.FeiraAberta;
            if (!_abertaVista || aberta != _aberta)
            {
                if (_abertaVista || aberta) Debug.Log(aberta ? "[Feira] aberta (a pedreira Conquistado): as bancas abertas, os feirantes de dia." : "[Feira] fechada.");
                _aberta = aberta;
                _abertaVista = true;
            }
            if (!aberta) return;
            if (!ac.TemOEstoqueDaFeira())
            {
                bool doSave = _estoque != null;
                int n = ac.PorOEstoqueDaFeira(_estoque);
                if (_dia < 0) _dia = CicloDoDia.Dia;
                Debug.Log($"[Feira] {n} produtos no estoque ({(doSave ? "o de antes" : "pela semente")}).");
            }
            _estoque = ac.CopiarOEstoqueDaFeira();
            if (CicloDoDia.Dia > _dia && CicloDoDia.Hora >= 6f)
            {
                _dia = CicloDoDia.Dia;
                int n = ac.ReporAFeira();
                Debug.Log($"[Feira] O estoque da feira foi reposto (dia {_dia}: {n} produtos).");
            }
            Saudar();
        }

        // o feirante na banca, com um jogador a 4,5 m: "Precisa de alguma coisa?" (a cada 40 s, como o dos acampamentos)
        static void Saudar()
        {
            float agora = Time.time;
            foreach (var s in Sobrevivente.Todos)
            {
                if (s == null || !s.IsSpawned || s.Morto || agora < s.proximaSaudacao) continue;
                if (!AcampamentosDoMundo.ComercioDaFeira(s.Identidade.Value, out _, out _, out _)) continue;
                if (s.grupo != null && s.grupo.estado == EstadoDoGrupo.Combate) continue;
                foreach (var j in JogadorRede.Todos)
                {
                    if (j == null || !j.IsSpawned || (j.transform.position - s.transform.position).sqrMagnitude > SaudacaoAte * SaudacaoAte) continue;
                    s.proximaSaudacao = agora + SaudacaoACada;
                    s.Falar(Frase.Ola);
                    break;
                }
            }
        }

        /// <summary>No anfitrião (a ação 222): as linhas da feira de volta (se faltarem) e a reposição agora.</summary>
        internal string ReporAgora()
        {
            var ac = AcampamentosDoMundo.Instancia;
            if (ac == null || !ac.IsSpawned) return "Sem o AcampamentosDoMundo.";
            if (!AcampamentosDoMundo.FeiraAberta) return "A feira está fechada (a pedreira não é Conquistado, ou a Parte C desligada).";
            int novos = ac.TemOEstoqueDaFeira() ? 0 : ac.PorOEstoqueDaFeira(_estoque);
            int n = ac.ReporAFeira();
            _dia = CicloDoDia.Dia;
            _estoque = ac.CopiarOEstoqueDaFeira();
            Debug.Log($"[Feira] F1: {novos} linhas novas, {n} produtos repostos (dia {_dia}).");
            return $"A feira reposta: {novos} linhas novas, {n} produtos.";
        }

        /// <summary>A linha do estado (a ação 220 e o painel).</summary>
        internal string Estado() => $"o estoque {(_estoque != null ? $"com {_estoque.Length} linhas" : "ainda não feito")}, a última reposição no dia {_dia}";
    }
}
