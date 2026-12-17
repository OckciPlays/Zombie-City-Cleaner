using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// Os acampamentos da mata (10/12/2026, a Parte B do Docs/32: a etapa 5). De 8 a 12 grupos pequenos (2 a 4 pessoas, uma
    /// fogueira, 2 a 4 barracas) nas Matas do norte e do sul, sorteados uma vez por partida no anfitrião e guardados na
    /// lista de rede do SobreviventesDoMundo (o ListaDaMata). Cada um pede alguma coisa (comida, remédio, um item ou
    /// limpar os zumbis em volta); quem atende vira amigo, quem fere vira inimigo.
    ///  - em todas as máquinas: as peças (locais, sem rede: AcampamentosDaMata.Construcao.cs) e a fumaça de longe
    ///    (<see cref="FumacaDaMata"/>);
    ///  - só no anfitrião: o sorteio (espalhado em vários quadros), descobrir (a marca no mapa), a âncora do NavMesh, as
    ///    pessoas (uma por quadro, como no acampamento grande), a zona segura, o pedido "Limpar" e o fogo amigo
    ///    (AcampamentosDaMata.Pedidos.cs).
    /// Tudo o que fica guardado está no espaço do MUNDO; o sorteio é no espaço do MAPA (OrigemDeLakewood).
    /// </summary>
    public partial class AcampamentosDaMata : MonoBehaviour
    {
        public static AcampamentosDaMata Instancia { get; private set; }

        // a ordem importa: a âncora do NavMesh fica pronta antes de alguém chegar à distância de povoar (o NavMesh leva uns
        // segundos para assar), e quem recolhe fica bem depois de quem povoa (sem piscar na borda)
        const float Montar = 160f, Desmontar = 210f, Ancorar = 140f, Soltar = 180f, Povoar = 110f, Recolher = 170f;
        const float LadoDoNavMesh = 90f, ZonaSegura = 22f, Raio = 9f, DescobrirA = 120f;
        // quem nasce na mata fica a pelo menos isto de um acampamento
        const float NascerLonge = 80f;
        // a âncora sem NavMesh no centro por este tempo: povoa mesmo assim (o agente liga sozinho quando o NavMesh chegar)
        const float EsperaDoNavMesh = 15f;

        SobreviventesDoMundo _s;
        NetworkList<AcampamentoDaMata> Lista => _s != null ? _s.ListaDaMata : null;

        bool _comecou, _rodando, _ligadoAntes;
        List<AcampamentoDaMata> _doSave;   // o save (guardado; aplicado no Comecar)
        Sorteio _sorteio;

        // no anfitrião: o grupo de cada acampamento povoado, a fila de nascer, as âncoras, as zonas e os postos
        readonly Dictionary<int, GrupoDeSobreviventes> _grupos = new Dictionary<int, GrupoDeSobreviventes>();
        readonly List<(int a, GrupoDeSobreviventes g, System.Action criar)> _aAparecer = new List<(int, GrupoDeSobreviventes, System.Action)>();
        readonly Dictionary<int, object> _donos = new Dictionary<int, object>();          // a chave de cada âncora (o NavMeshDoMundo usa object)
        readonly Dictionary<int, float> _ancoradoEm = new Dictionary<int, float>();
        readonly HashSet<int> _avisouSemNavMesh = new HashSet<int>();
        readonly Dictionary<int, ZombieManager.AreaLivre> _zonas = new Dictionary<int, ZombieManager.AreaLivre>();
        readonly Dictionary<int, Postos> _postos = new Dictionary<int, Postos>();
        readonly Dictionary<int, PlantaDaMata> _plantas = new Dictionary<int, PlantaDaMata>();
        float _proximasPecas, _proximaConferencia, _proximoPensar;
        /// <summary>F1: as poses da noite mesmo de dia (para conferir o "Dormindo").</summary>
        bool _forcarNoite;

        /// <summary>Os postos de um acampamento povoado, no mundo e já no chão (de dia e de noite), e a pilha de lenha.</summary>
        sealed class Postos
        {
            public int semente;
            public Vector3 centro;
            public readonly Vector3[] dia = new Vector3[4], noite = new Vector3[4];
            public readonly float[] giroDia = new float[4], giroNoite = new float[4];
            public Vector3 lenha;
        }

        void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Destroy(this);
                return;
            }
            Instancia = this;
            _s = GetComponent<SobreviventesDoMundo>();
            // quem nasce nas matas não cai dentro de um acampamento (o ponto vem no espaço do mapa)
            // (11/12/2026, a Parte C, lote 1: o Evitar virou uma lista; o delegate fica guardado para sair igual)
            _evitar = PertoParaNascer;
            LugaresDeNascer.Evitar.Add(_evitar);
            if (GetComponent<FumacaDaMata>() == null) gameObject.AddComponent<FumacaDaMata>();
        }

        void OnDestroy()
        {
            if (Instancia != this) return;
            Instancia = null;
            if (_evitar != null) LugaresDeNascer.Evitar.Remove(_evitar);   // (11/12/2026, a Parte C, lote 1)
            _evitar = null;
            foreach (var z in _zonas.Values) ZombieManager.ZonasSeguras.Remove(z);
            _zonas.Clear();
            foreach (var d in _donos.Values) NavMeshDoMundo.Soltar(d);
            _donos.Clear();
            DesmontarTudo();
        }

        bool PertoParaNascer(Vector2 noMapa) => PertoDeUmAcampamento(noMapa, NascerLonge);
        System.Func<Vector2, bool> _evitar;   // (11/12/2026, a Parte C, lote 1: o que foi posto no LugaresDeNascer.Evitar)

        // ------------------------------------------------------------------ o ciclo

        void Update()
        {
            float agora = Time.time;
            // em todas as máquinas: as peças (a cada 0,5 s) e o fogo
            if (agora >= _proximasPecas)
            {
                _proximasPecas = agora + 0.5f;
                ConferirAsPecas();
            }
            ChuvaNasFogueiras();
            Fogueiras();

            // só no anfitrião
            bool rodando = _s != null && _s.IsSpawned && _s.IsServer;
            if (!rodando)
            {
                if (_rodando) Parar();
                _rodando = false;
                return;
            }
            _rodando = true;
            if (!RegrasDaParteB.Ligada)
            {
                if (_ligadoAntes) Desligar();
                _ligadoAntes = false;
                return;
            }
            _ligadoAntes = true;
            if (!_comecou)
            {
                if (!LugaresDeNascer.Prontas) return;   // o Lakewood ainda não tem o mapa e o chão
                Comecar();
            }
            if (_sorteio != null)
            {
                ContinuarOSorteio();
                return;
            }
            if (agora >= _proximaConferencia)
            {
                _proximaConferencia = agora + 1f;
                ConferirAsPessoas();
            }
            AparecerUm();
            if (agora >= _proximoPensar)
            {
                _proximoPensar = agora + 0.2f;
                foreach (var g in _grupos.Values) g.Pensar();
            }
        }

        // desligou (o Dia 0, a fuga, a Woodcreek de antes): ninguém fica, as âncoras e as zonas saem
        void Desligar()
        {
            RecolherTudo();
            foreach (var d in _donos.Values) NavMeshDoMundo.Soltar(d);
            _donos.Clear();
            _ancoradoEm.Clear();
            Debug.Log("[Mata] Desligado (Dia 0, fuga ou outra cena): as pessoas saíram, as âncoras e as zonas também.");
        }

        // o anfitrião saiu da rede (o fim da partida): tudo do começo na próxima
        void Parar()
        {
            if (_ligadoAntes) Desligar();
            else RecolherTudo();
            _ligadoAntes = false;
            _comecou = false;
            _sorteio = null;
            _doSave = null;
            _avisoDe.Clear();
            _limparDesde.Clear();
            _avisouSemNavMesh.Clear();
            _postos.Clear();
            _forcarNoite = false;
        }

        void RecolherTudo()
        {
            _aAparecer.Clear();
            _paraRecolher.Clear();
            foreach (var a in _grupos.Keys) _paraRecolher.Add(a);
            foreach (int a in _paraRecolher) RecolherAs(a);
            foreach (var z in _zonas.Values) ZombieManager.ZonasSeguras.Remove(z);
            _zonas.Clear();
        }
        readonly List<int> _paraRecolher = new List<int>();
        readonly List<Sobrevivente> _paraDespawnar = new List<Sobrevivente>();

        // uma vez por partida: o save ou o sorteio
        void Comecar()
        {
            _comecou = true;
            var lista = Lista;
            if (lista == null) return;
            if (_doSave != null)
            {
                var doSave = _doSave;
                _doSave = null;
                if (SaveValido(doSave))
                {
                    Aplicar(doSave);
                    return;
                }
                Debug.LogWarning($"[Mata] O save tinha {doSave.Count} acampamentos fora do mapa ou demais: um sorteio novo.");
            }
            if (lista.Count > 0) return;   // (já tem: nada a fazer)
            NovoSorteio();
        }

        /// <summary>No anfitrião (o save, pelo SobreviventesDoMundo.RestaurarAMata): antes do Comecar, fica guardado; depois,
        /// as pessoas saem, as peças caem e o save entra.</summary>
        public void GuardarDoSave(List<AcampamentoDaMata> lista)
        {
            if (lista == null) return;
            if (!_comecou)
            {
                _doSave = lista;
                return;
            }
            RecolherTudo();
            foreach (var d in _donos.Values) NavMeshDoMundo.Soltar(d);
            _donos.Clear();
            _ancoradoEm.Clear();
            _postos.Clear();
            DesmontarTudo();
            _sorteio = null;
            if (SaveValido(lista)) Aplicar(lista);
            else
            {
                Debug.LogWarning($"[Mata] O save tinha {lista.Count} acampamentos fora do mapa ou demais: um sorteio novo.");
                Lista?.Clear();
                NovoSorteio();
            }
        }

        static bool SaveValido(List<AcampamentoDaMata> lista)
        {
            if (lista == null || lista.Count < 1 || lista.Count > 16) return false;
            var mapa = LugaresDeNascer.Mapa;
            if (mapa == null) return true;
            foreach (var a in lista)
            {
                var p = OrigemDeLakewood.NoMapa(a.centro);
                if (!mapa.Dentro(p.x, p.z)) return false;
            }
            return true;
        }

        void Aplicar(List<AcampamentoDaMata> doSave)
        {
            var lista = Lista;
            if (lista == null) return;
            lista.Clear();
            int amigos = 0, hostis = 0;
            foreach (var a in doSave)
            {
                var c = a;
                c.tipo = (byte)Mathf.Min(c.tipo, (byte)TipoDaMata.Fugitivos);
                c.pessoas = (byte)Mathf.Clamp(c.pessoas, 2, 4);
                c.estado = (byte)Mathf.Min(c.estado, (byte)EstadoDaMata.Vazio);
                if (c.estado == (byte)EstadoDaMata.Limpando) c.estado = (byte)EstadoDaMata.Pedindo;
                c.pedido = (byte)Mathf.Min(c.pedido, (byte)TipoDePedido.Limpar);
                if (c.estado == (byte)EstadoDaMata.Amigos) amigos++;
                else if (c.estado == (byte)EstadoDaMata.Hostis) hostis++;
                lista.Add(c);
            }
            for (int a = 0; a < lista.Count; a++) ConferirOVazio(a);
            Debug.Log($"[Mata] {lista.Count} acampamentos do save ({amigos} {(amigos == 1 ? "amigo" : "amigos")}, {hostis} {(hostis == 1 ? "hostil" : "hostis")}).");
        }

        // ------------------------------------------------------------------ o sorteio (no espaço do mapa)

        sealed class Sorteio
        {
            public System.Random acaso;
            public int[] alvo = new int[2];
            public int[] feitos = new int[2];
            public int regiao, tentativasDoAtual, tentativas, quadros;
            // (10/12/2026, o conserto do sorteio) o degrau de agora (0: o estrito) e quantos o estrito achou; pronto: acabou
            public int degrau, doEstrito = -1;
            public bool pronto;
            public readonly List<Vector2> pontos = new List<Vector2>();          // no mapa
            public readonly List<int> degrauDe = new List<int>();               // o degrau em que cada ponto entrou
            public readonly List<Vector2> carros = new List<Vector2>();          // as vagas dos carros quebrados, no mapa
            public readonly List<AcampamentoDaMata> novos = new List<AcampamentoDaMata>();
        }

        // Os degraus do sorteio (o projeto, seção 10, os riscos; 10/12/2026: nas Matas do norte cabiam 3 ou 4 de 5, e uma
        // partida ficou com 7): se o estrito não chegar a 8, afrouxa na ordem: a clareira > 0,5, depois > 0,4, depois a
        // distância entre acampamentos para 600 m. Os pontos de um degrau ficam; o seguinte só completa o que faltou em cada
        // região (até o alvo dela), e o sorteio para no primeiro degrau que chega a 8. O mesmo acaso do começo ao fim: a mesma
        // semente dá o mesmo resultado.
        const int MinimoDaMata = 8;
        static readonly float[] ClareiraDoDegrau = { 0.6f, 0.5f, 0.4f, 0.4f };
        static readonly float[] DistanciaDoDegrau = { 800f, 800f, 800f, 600f };

        void NovoSorteio()
        {
            var pronto = MundoDoJogo.Pronto;
            int semente = pronto != null ? pronto.SementeDaPartida : 0;
            var carros = new List<Vector2>();
            var objetos = BeiraDoMapa.Atual?.Objetos;
            if (objetos != null)
                foreach (var c in objetos.Candidatos)
                    if (c != null) carros.Add(OrigemDeLakewood.NoMapa(c.Posicao));
            _sorteio = CriarOSorteio(semente, carros);
        }

        // (sem mexer na lista da rede nem no _sorteio: o teste chama este e o AndarOSorteio pelo PorDentro com outras sementes)
        Sorteio CriarOSorteio(int semente, List<Vector2> carros)
        {
            var s = new Sorteio { acaso = new System.Random(unchecked(semente * 6151 + 9001)) };
            int total = s.acaso.Next(8, 13);
            s.alvo[0] = (total + 1) / 2;   // o norte leva o extra
            s.alvo[1] = total / 2;
            if (carros != null) s.carros.AddRange(carros);
            return s;
        }

        // até "passos" tentativas; verdadeiro quando o sorteio acabou (s.pronto)
        bool AndarOSorteio(Sorteio s, MapaDeLakewood mapa, ChaoDeLakewood chao, int passos)
        {
            for (int t = 0; t < passos && !s.pronto; t++)
            {
                if (s.regiao >= 2)
                {
                    // o fim de um degrau: chegou a 8 (ou não há outro degrau)? Senão, o próximo completa as regiões
                    int total = s.feitos[0] + s.feitos[1];
                    if (s.doEstrito < 0) s.doEstrito = total;
                    if (total >= MinimoDaMata || s.degrau >= ClareiraDoDegrau.Length - 1)
                    {
                        s.pronto = true;
                        break;
                    }
                    s.degrau++;
                    s.regiao = 0;
                    s.tentativasDoAtual = 0;
                    continue;
                }
                if (s.feitos[s.regiao] >= s.alvo[s.regiao] || s.tentativasDoAtual >= 600)
                {
                    s.regiao++;
                    s.tentativasDoAtual = 0;
                    continue;
                }
                s.tentativas++;
                s.tentativasDoAtual++;
                var caixa = LugaresDeNascer.Todas[5 + s.regiao].caixa;
                var p = new Vector2(Mathf.Lerp(caixa.xMin, caixa.xMax, (float)s.acaso.NextDouble()),
                                    Mathf.Lerp(caixa.yMin, caixa.yMax, (float)s.acaso.NextDouble()));
                if (!Serve(s, mapa, chao, p)) continue;
                s.pontos.Add(p);
                s.degrauDe.Add(s.degrau);
                s.novos.Add(NovoAcampamento(s.acaso, chao, p));
                s.feitos[s.regiao]++;
                s.tentativasDoAtual = 0;
            }
            return s.pronto;
        }

        static string TextoDoDegrau(int d) => d switch
        {
            0 => "o estrito: clareira > 0,6 e 800 m entre acampamentos",
            1 => "clareira > 0,5 e 800 m entre acampamentos",
            2 => "clareira > 0,4 e 800 m entre acampamentos",
            _ => "clareira > 0,4 e 600 m entre acampamentos",
        };

        void ContinuarOSorteio()
        {
            var s = _sorteio;
            var mapa = LugaresDeNascer.Mapa;
            var chao = LugaresDeNascer.Chao;
            if (s == null || mapa == null || chao == null) return;
            s.quadros++;
            if (!AndarOSorteio(s, mapa, chao, 40)) return;

            // pronto: a lista vai para a rede
            _sorteio = null;
            var lista = Lista;
            if (lista == null) return;
            lista.Clear();
            foreach (var a in s.novos) lista.Add(a);
            for (int r = 0; r < 2; r++)
                if (s.feitos[r] < s.alvo[r])
                    Debug.LogWarning($"[Mata] {LugaresDeNascer.Todas[5 + r].nome}: lugar só para {s.feitos[r]} de {s.alvo[r]} acampamentos (até o degrau {s.degrau}).");
            string degrau = s.degrau == 0 ? $"degrau 0 ({TextoDoDegrau(0)})"
                : $"degrau {s.degrau} ({TextoDoDegrau(s.degrau)}; o estrito achou só {s.doEstrito})";
            Debug.Log($"[Mata] {lista.Count} acampamentos sorteados ({s.feitos[0]} no norte, {s.feitos[1]} no sul) em {s.tentativas} tentativas e {s.quadros} quadros; {degrau}.");
            for (int a = 0; a < lista.Count; a++)
            {
                var d = lista[a];
                string deQual = a < s.degrauDe.Count && s.degrauDe[a] > 0 ? $" (degrau {s.degrauDe[a]})" : "";
                Debug.Log($"[Mata] Acampamento {a}: {NomeDoTipo((TipoDaMata)d.tipo)} de {d.pessoas} em ({d.centro.x:0}, {d.centro.y:0}, {d.centro.z:0}), pedido {TextoDoPedido(d)}{deQual}.");
            }
            if (lista.Count < 6)
                Debug.LogError($"[Mata] Só {lista.Count} acampamentos couberam nas matas (o esperado é de 8 a 12). O jogo segue com eles.");
        }

        // o ponto (no mapa) passa em todas as condições do projeto (seção 5.2), com a clareira e a distância do degrau? As
        // baratas primeiro
        static bool Serve(Sorteio s, MapaDeLakewood mapa, ChaoDeLakewood chao, Vector2 p)
        {
            float entre = DistanciaDoDegrau[s.degrau];
            foreach (var q in s.pontos) if ((q - p).sqrMagnitude < entre * entre) return false;
            if (mapa.bunker != null && mapa.bunker.tem && (mapa.bunker.meio - p).sqrMagnitude < 600f * 600f) return false;
            if (mapa.casaDaPartida != null && mapa.casaDaPartida.tem && (mapa.casaDaPartida.MeioDaCasa - p).sqrMagnitude < 600f * 600f) return false;
            foreach (var c in s.carros) if ((c - p).sqrMagnitude < 300f * 300f) return false;
            var cobertura = mapa.CoberturaEm(p.x, p.y);
            if (cobertura != Cobertura.Mata && cobertura != Cobertura.Campo) return false;
            if (chao.Clareira(p.x, p.y) <= ClareiraDoDegrau[s.degrau]) return false;
            if (!LugaresDeNascer.Seguro(mapa, chao, p)) return false;
            if (LugaresDeNascer.PertoDeUmaCidade(mapa, p, 400f)) return false;
            if (chao.EstradaPerto(p.x, p.y, 40f, out _, out _, out _, out _)) return false;
            if (chao.LoteEm(p.x, p.y, 40f) != null) return false;
            if (chao.DistanciaDaAgua(p.x, p.y, 60f, out _) < 30f) return false;
            // quase plano num raio de 9 m: 8 pontos variam menos de 1,2 m
            float menor = float.MaxValue, maior = float.MinValue;
            for (int k = 0; k < 8; k++)
            {
                float ang = k * Mathf.PI / 4f;
                float h = chao.Altura(p.x + Mathf.Cos(ang) * Raio, p.y + Mathf.Sin(ang) * Raio);
                menor = Mathf.Min(menor, h);
                maior = Mathf.Max(maior, h);
            }
            return maior - menor < 1.2f;
        }

        static AcampamentoDaMata NovoAcampamento(System.Random acaso, ChaoDeLakewood chao, Vector2 p)
        {
            var a = new AcampamentoDaMata
            {
                centro = OrigemDeLakewood.NoMundo(new Vector3(p.x, chao.Altura(p.x, p.y), p.y)),
                giro = acaso.Next(360),
                semente = acaso.Next(),
                tipo = (byte)acaso.Next(3),
                estado = (byte)EstadoDaMata.Pedindo,
                desde = RegrasDaParteB.HorasAgora,
            };
            a.pessoas = (TipoDaMata)a.tipo switch
            {
                TipoDaMata.Familia => (byte)acaso.Next(3, 5),
                TipoDaMata.Cacadores => (byte)acaso.Next(2, 4),
                _ => (byte)acaso.Next(2, 5),
            };
            SortearOPedido(acaso, ref a);
            return a;
        }

        // ------------------------------------------------------------------ as pessoas (no anfitrião)

        void ConferirAsPessoas()
        {
            var lista = Lista;
            if (lista == null) return;
            var prefab = _s.prefab;
            for (int a = 0; a < lista.Count; a++)
            {
                var d = lista[a];
                float perto = GrupoDeSobreviventes.PertoDeUmJogador(d.centro);
                var estado = (EstadoDaMata)d.estado;
                if (d.descoberto == 0 && perto <= DescobrirA)
                {
                    Descobrir(a);
                    d = lista[a];
                }
                // a âncora do NavMesh (o Vazio não precisa: ninguém nasce)
                if (estado != EstadoDaMata.Vazio && perto <= Ancorar) AncorarEm(a, d.centro);
                else if (perto > Soltar || estado == EstadoDaMata.Vazio) SoltarA(a);
                bool povoado = _grupos.ContainsKey(a);
                if (!povoado && estado != EstadoDaMata.Vazio && perto <= Povoar && prefab != null && AncoraPronta(a, d.centro))
                {
                    PovoarO(a, d, prefab);
                    povoado = true;
                }
                else if (povoado && perto > Recolher)
                {
                    RecolherAs(a);
                    povoado = false;
                }
                // a zona segura: povoado e em paz (nem limpando, nem hostil, nem vazio)
                bool zona = povoado && (estado == EstadoDaMata.Pedindo || estado == EstadoDaMata.Amigos);
                if (zona) PorAZona(a, d.centro);
                else TirarAZona(a);
                if (estado == EstadoDaMata.Limpando) ConferirOLimpar(a, d, perto);
            }
        }

        void AncorarEm(int a, Vector3 centro)
        {
            if (!_donos.TryGetValue(a, out var dono))
            {
                dono = new object();
                _donos[a] = dono;
                _ancoradoEm[a] = Time.time;
            }
            NavMeshDoMundo.Ancorar(dono, centro, LadoDoNavMesh);
        }

        void SoltarA(int a)
        {
            if (!_donos.TryGetValue(a, out var dono)) return;
            NavMeshDoMundo.Soltar(dono);
            _donos.Remove(a);
            _ancoradoEm.Remove(a);
        }

        // a âncora pronta: o NavMesh já chegou ao centro (ou a espera passou; o agente liga sozinho depois)
        bool AncoraPronta(int a, Vector3 centro)
        {
            if (!_ancoradoEm.TryGetValue(a, out float desde)) return false;
            if (NavMeshDoMundo.TemEm(centro)) return true;
            if (Time.time - desde < EsperaDoNavMesh) return false;
            if (_avisouSemNavMesh.Add(a))
                Debug.LogWarning($"[Mata] Acampamento {a}: sem NavMesh no centro depois de {EsperaDoNavMesh:0} s; as pessoas aparecem assim mesmo (o agente liga quando ele chegar).");
            return true;
        }

        void PorAZona(int a, Vector3 centro)
        {
            if (_zonas.ContainsKey(a)) return;
            var z = new ZombieManager.AreaLivre { centro = centro, raio = ZonaSegura };
            _zonas[a] = z;
            ZombieManager.ZonasSeguras.Add(z);
        }

        void TirarAZona(int a)
        {
            if (!_zonas.TryGetValue(a, out var z)) return;
            ZombieManager.ZonasSeguras.Remove(z);
            _zonas.Remove(a);
        }

        void PovoarO(int a, AcampamentoDaMata d, GameObject prefab)
        {
            var planta = PlantaDe(a, d);
            var postos = PostosDe(a, d, planta);
            var g = new GrupoDeSobreviventes { cidade = -1, mata = a, quantos = d.pessoas };
            var r = new System.Random(d.semente ^ 0x2545F491);
            var tipo = (TipoDaMata)d.tipo;
            int fora = d.mortos | d.saidos;
            for (int i = 0; i < d.pessoas; i++)
            {
                // o sorteio roda para todos antes de pular quem morreu ou saiu (o de cada um não muda)
                int semente = r.Next();
                byte roupa = (byte)(r.Next(2) == 0 ? 0 : 3);
                if ((fora & (1 << i)) != 0) continue;
                TipoDeArma arma;
                Item branca = Item.Nada;
                if (i == 0)
                    arma = SobreviventesDoMundo.ArmaDoCivil(tipo == TipoDaMata.Familia ? TipoDeArma.Pistola
                                                          : tipo == TipoDaMata.Cacadores ? TipoDeArma.Rifle : TipoDeArma.Espingarda);
                else
                {
                    arma = SobreviventesDoMundo.ArmaDoCivil(TipoDeArma.Pistola);   // (guardada: o Encher precisa de uma)
                    branca = i == 3 && planta.TemLenhador ? Item.Machado : Item.Faca;
                }
                int indice = i;
                g.nascendo++;
                _aAparecer.Add((a, g, () =>
                {
                    if (!_grupos.TryGetValue(a, out var atual) || atual != g) return;   // (saíram antes de aparecer)
                    bool noite = NoiteNasPoses;
                    var pos = noite ? postos.noite[indice] : postos.dia[indice];
                    float giro = noite ? postos.giroNoite[indice] : postos.giroDia[indice];
                    var go = Instantiate(prefab, pos, Quaternion.Euler(0f, giro, 0f));
                    var sob = go.GetComponent<Sobrevivente>();
                    var no = go.GetComponent<NetworkObject>();
                    if (sob == null || no == null)
                    {
                        Destroy(go);
                        return;
                    }
                    sob.Preparar(new IdentidadeDoSobrevivente   // (11/12/2026, a Parte C, lote 1: antes do Spawn, sem o aviso da NetworkVariable)
                    {
                        semente = semente, arma = arma, roupa = roupa, grupo = (ushort)(Sobrevivente.GrupoDaMata + a),
                        papel = PapelDoSobrevivente.Acampado, indice = (byte)indice, branca = branca,
                    });
                    sob.grupo = g;
                    sob.mata = a;
                    sob.posto = pos;
                    sob.giroDoPosto = giro;
                    sob.atividadeDoPosto = planta.AtividadeDe(indice, noite);
                    SobreviventesDoMundo.Encher(sob, arma, false, branca);
                    no.Spawn(true);
                    g.membros.Add(sob);
                }));
            }
            _grupos[a] = g;
            Debug.Log($"[Mata] Acampamento {a}: as pessoas vão aparecer, uma por quadro: {g.nascendo} de {d.pessoas}{(SobreviventesDoMundo.MataHostil(a) ? " (hostil)" : "")}.");
        }

        // no Update (cada quadro): o próximo da fila aparece
        void AparecerUm()
        {
            if (_aAparecer.Count == 0) return;
            var (_, g, criar) = _aAparecer[0];
            _aAparecer.RemoveAt(0);
            g.nascendo = Mathf.Max(0, g.nascendo - 1);
            criar();
        }

        void RecolherAs(int a)
        {
            if (!_grupos.TryGetValue(a, out var g)) return;
            for (int k = _aAparecer.Count - 1; k >= 0; k--)
                if (_aAparecer[k].g == g) _aAparecer.RemoveAt(k);
            g.nascendo = 0;
            // (numa cópia: o Despawn chama o AoSumirNoServidor, que tira a pessoa do g.membros no meio da volta)
            _paraDespawnar.Clear();
            _paraDespawnar.AddRange(g.membros);
            foreach (var m in _paraDespawnar)
            {
                if (m == null) continue;
                var no = m.GetComponent<NetworkObject>();
                if (no != null && no.IsSpawned) no.Despawn(true);
            }
            _paraDespawnar.Clear();
            g.membros.Clear();
            _grupos.Remove(a);
            TirarAZona(a);
        }

        // os postos no mundo, no chão (feitos uma vez por acampamento, enquanto ele não muda)
        Postos PostosDe(int a, AcampamentoDaMata d, PlantaDaMata planta)
        {
            if (_postos.TryGetValue(a, out var p) && p.semente == d.semente && p.centro == d.centro) return p;
            p = new Postos { semente = d.semente, centro = d.centro };
            var giro = Quaternion.Euler(0f, d.giro, 0f);
            for (int i = 0; i < 4; i++)
            {
                var (dia, gDia) = planta.Posto(i, false);
                var (noite, gNoite) = planta.Posto(i, true);
                p.dia[i] = NoChao(NoMundo(d, giro, dia));
                p.noite[i] = NoChao(NoMundo(d, giro, noite));
                p.giroDia[i] = d.giro + gDia;
                p.giroNoite[i] = d.giro + gNoite;
            }
            p.lenha = NoMundo(d, giro, planta.Lenha);
            _postos[a] = p;
            return p;
        }

        // um ponto local do acampamento no mundo, com a altura do chão
        static Vector3 NoMundo(AcampamentoDaMata d, Quaternion giro, Vector3 local)
        {
            var w = d.centro + giro * new Vector3(local.x, 0f, local.z);
            w.y = AlturaDoChao(w.x, w.z, d.centro.y, true);
            return w;
        }

        /// <summary>A altura do chão no mundo: a da malha de perto (a colisão) ou a exata; sem o Lakewood, a reserva.</summary>
        static float AlturaDoChao(float x, float z, float reserva, bool daMalha)
        {
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMundo : null;
            if (chao == null) return reserva;
            return daMalha ? chao.AlturaDaMalha(x, z) : chao.Altura(x, z);
        }

        // o ponto do NavMesh no chão perto do lugar, sem subir mais de 0,4 m (o molde do AcampamentosDoMundo.NoChao)
        static Vector3 NoChao(Vector3 pos)
        {
            for (int volta = 0; volta < 3; volta++)
                for (int k = 0; k < (volta == 0 ? 1 : 8); k++)
                {
                    var q = pos + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * (volta * 0.6f);
                    if (NavMesh.SamplePosition(q, out var hit, 0.6f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - pos.y) < 0.4f) return hit.position;
                }
            return NavMesh.SamplePosition(pos, out var perto, 2f, NavMesh.AllAreas) && perto.position.y < pos.y + 0.4f ? perto.position : pos;
        }

        PlantaDaMata PlantaDe(int a, AcampamentoDaMata d)
        {
            if (_plantas.TryGetValue(a, out var p) && p.Semente == d.semente && (byte)p.Tipo == d.tipo && p.Pessoas == Mathf.Clamp(d.pessoas, 2, 4)) return p;
            p = new PlantaDaMata(d);
            _plantas[a] = p;
            return p;
        }

        /// <summary>As poses da noite (22 h às 6 h, ou forçadas pelo F1).</summary>
        public bool NoiteNasPoses => RegrasDaParteB.Noite || _forcarNoite;

        /// <summary>No anfitrião (do FicarNaMata): o posto de agora da pessoa (no mundo, no chão) e para onde ela olha.</summary>
        internal bool PostoDe(int a, int indice, out Vector3 pos, out float giro)
        {
            pos = default;
            giro = 0f;
            var lista = Lista;
            if (lista == null || a < 0 || a >= lista.Count || indice < 0 || indice > 3) return false;
            var d = lista[a];
            var p = PostosDe(a, d, PlantaDe(a, d));
            bool noite = NoiteNasPoses;
            pos = noite ? p.noite[indice] : p.dia[indice];
            giro = noite ? p.giroNoite[indice] : p.giroDia[indice];
            return true;
        }

        /// <summary>No anfitrião: onde fica a pilha de lenha (o lenhador bate nela).</summary>
        internal Vector3 LenhaDe(int a)
        {
            var lista = Lista;
            if (lista == null || a < 0 || a >= lista.Count) return Vector3.zero;
            var d = lista[a];
            return PostosDe(a, d, PlantaDe(a, d)).lenha;
        }

        /// <summary>No anfitrião: uma pose sorteada entre as permitidas da pessoa agora (de dia ou de noite).</summary>
        public AtividadeDoNpc AtividadeDe(int a, int indice)
        {
            var lista = Lista;
            if (lista == null || a < 0 || a >= lista.Count) return AtividadeDoNpc.Nada;
            var d = lista[a];
            var permitidas = PlantaDe(a, d).Permitidas(indice, NoiteNasPoses);
            return permitidas[Random.Range(0, permitidas.Length)];
        }

        /// <summary>A pose ainda vale agora (a noite chegou: quem estava sentado vai dormir na hora).</summary>
        internal bool Permitida(int a, int indice, AtividadeDoNpc atividade)
        {
            var lista = Lista;
            if (lista == null || a < 0 || a >= lista.Count) return false;
            var d = lista[a];
            foreach (var x in PlantaDe(a, d).Permitidas(indice, NoiteNasPoses)) if (x == atividade) return true;
            return false;
        }

        // ------------------------------------------------------------------ a API pública (M6, M8, F1)

        public int Quantos => Lista != null ? Lista.Count : 0;

        public AcampamentoDaMata Dados(int a)
        {
            var lista = Lista;
            return lista != null && a >= 0 && a < lista.Count ? lista[a] : default;
        }

        /// <summary>No anfitrião: as pessoas que estão no acampamento agora (null se não está povoado).</summary>
        internal GrupoDeSobreviventes GrupoDe(int a) => _grupos.TryGetValue(a, out var g) ? g : null;

        /// <summary>No anfitrião: o acampamento entra no mapa de todos (a marca de autor "Mata"). Não repete.</summary>
        public void Descobrir(int a)
        {
            var lista = Lista;
            if (!NoAnfitriao || lista == null || a < 0 || a >= lista.Count) return;
            var d = lista[a];
            if (d.descoberto != 0) return;
            d.descoberto = 1;
            lista[a] = d;
            MundoDeLakewood.Instancia?.PorMarca(UI.TipoDeMarca.Anotacao, d.centro + Vector3.up * 1.5f, CorDaMarca,
                                                 TextoDaMarca((EstadoDaMata)d.estado), ulong.MaxValue, AutorDaMarca);
            Debug.Log($"[Mata] Acampamento {a} descoberto (marca no mapa).");
        }

        /// <summary>No anfitrião (M6): a pessoa saiu de verdade para o refúgio (não nasce mais aqui).</summary>
        public void MarcarSaida(int a, int indice)
        {
            var lista = Lista;
            if (!NoAnfitriao || lista == null || a < 0 || a >= lista.Count || indice < 0 || indice > 7) return;
            var d = lista[a];
            if ((d.saidos & (1 << indice)) != 0) return;
            d.saidos = (byte)(d.saidos | (1 << indice));
            lista[a] = d;
            Debug.Log($"[Mata] Acampamento {a}: a pessoa {indice} saiu para o refúgio.");
            ConferirOVazio(a);
        }

        /// <summary>No anfitrião (M6, a espera desistida, ou o F1): a pessoa volta a nascer aqui (o Vazio não volta).</summary>
        public void LimparSaida(int a, int indice)
        {
            var lista = Lista;
            if (!NoAnfitriao || lista == null || a < 0 || a >= lista.Count || indice < 0 || indice > 7) return;
            var d = lista[a];
            if ((d.saidos & (1 << indice)) == 0) return;
            d.saidos = (byte)(d.saidos & ~(1 << indice));
            lista[a] = d;
            Debug.Log($"[Mata] Acampamento {a}: a pessoa {indice} voltou a ser do acampamento.");
        }

        /// <summary>No anfitrião (do Morrer): o bit em mortos e a mochila no chão.</summary>
        public void AoMorrer(Sobrevivente s)
        {
            if (s == null) return;
            var lista = Lista;
            int a = s.mata;
            if (NoAnfitriao && lista != null && a >= 0 && a < lista.Count)
            {
                int i = s.Identidade.Value.indice;
                var d = lista[a];
                if (i >= 0 && i < 8) d.mortos = (byte)(d.mortos | (1 << i));
                lista[a] = d;
                Debug.Log($"[Mata] Acampamento {a}: morreu {s.Nome} (a pessoa {i}).");
                ConferirOVazio(a);
            }
            if (NoAnfitriao) SobreviventesDoMundo.LargarAMochila(s, null);
        }

        /// <summary>No anfitrião: a pessoa do acampamento (viva), ou null se não está povoado.</summary>
        public Sobrevivente Pessoa(int a, int indice)
        {
            if (!_grupos.TryGetValue(a, out var g)) return null;
            foreach (var m in g.membros)
                if (m != null && !m.Morto && m.Identidade.Value.indice == indice) return m;
            return null;
        }

        /// <summary>O acampamento mais perto do ponto (no plano; -1 se não há nenhum). Em qualquer máquina.</summary>
        public int MaisPerto(Vector3 p, out float distancia)
        {
            distancia = float.MaxValue;
            var lista = Lista;
            int melhor = -1;
            if (lista == null) return -1;
            for (int a = 0; a < lista.Count; a++)
            {
                var c = lista[a].centro;
                float dx = c.x - p.x, dz = c.z - p.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d >= distancia) continue;
                distancia = d;
                melhor = a;
            }
            return melhor;
        }

        /// <summary>O ponto (no espaço do MAPA) está a menos de 'raio' m de um acampamento (no plano).</summary>
        internal bool PertoDeUmAcampamento(Vector2 noMapa, float raio)
        {
            var lista = Lista;
            if (lista == null || lista.Count == 0) return false;
            var w = OrigemDeLakewood.NoMundo(noMapa);
            for (int a = 0; a < lista.Count; a++)
            {
                var c = lista[a].centro;
                float dx = c.x - w.x, dz = c.z - w.y;
                if (dx * dx + dz * dz < raio * raio) return true;
            }
            return false;
        }

        /// <summary>F1: recolhe e desmonta tudo, tira as marcas da mata, limpa a lista e sorteia de novo.</summary>
        public void SortearDeNovo()
        {
            if (!NoAnfitriao) return;
            RecolherTudo();
            foreach (var d in _donos.Values) NavMeshDoMundo.Soltar(d);
            _donos.Clear();
            _ancoradoEm.Clear();
            _postos.Clear();
            _avisoDe.Clear();
            _limparDesde.Clear();
            TirarAsMarcas();
            DesmontarTudo();
            Lista?.Clear();
            _doSave = null;
            _comecou = true;
            NovoSorteio();
            Debug.Log("[Mata] Sorteio novo (as pessoas, as peças e as marcas da mata saíram).");
        }

        /// <summary>F1 e testes: o estado do acampamento (o Vazio é definitivo, menos por aqui).</summary>
        public void Definir(int a, EstadoDaMata e)
        {
            var lista = Lista;
            if (!NoAnfitriao || lista == null || a < 0 || a >= lista.Count) return;
            var d = lista[a];
            if (d.estado == (byte)e) return;
            if (e == EstadoDaMata.Limpando) _limparDesde[a] = Time.time;
            else _limparDesde.Remove(a);
            if (e != EstadoDaMata.Hostis && _grupos.TryGetValue(a, out var g))
            {
                // (o grupo esquece a briga)
                g.estado = EstadoDoGrupo.Explorando;
                g.inimigo = null;
            }
            MudarOEstado(a, e);
            Debug.Log($"[Mata] Acampamento {a}: agora {NomeDoEstado(e)} (definido).");
        }

        /// <summary>F1: o pedido vira "Limpar" com n zumbis (e o estado volta a Pedindo, para dar para testar).</summary>
        internal void PedirLimparParaTeste(int a, int n)
        {
            var lista = Lista;
            if (!NoAnfitriao || lista == null || a < 0 || a >= lista.Count) return;
            var d = lista[a];
            d.pedido = (byte)TipoDePedido.Limpar;
            d.item = Item.Nada;
            d.quantos = (byte)Mathf.Clamp(n, 1, 255);
            lista[a] = d;
            _limparDesde.Remove(a);
            if (d.estado != (byte)EstadoDaMata.Pedindo) MudarOEstado(a, EstadoDaMata.Pedindo);
            Debug.Log($"[Mata] Acampamento {a}: pedido trocado por limpar ({n} zumbis).");
        }

        /// <summary>
        /// F1: o acampamento muda para o ponto (no chão), as pessoas saem e as peças são montadas de novo lá (em todas as
        /// máquinas, pelo centro novo). Devolve o aviso (com o chão não plano, avisa).
        /// </summary>
        internal string MudarDeLugarParaTeste(int a, Vector3 ponto)
        {
            var lista = Lista;
            if (!NoAnfitriao || lista == null || a < 0 || a >= lista.Count) return "agora não dá.";
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMundo : null;
            if (chao != null) ponto.y = chao.Altura(ponto.x, ponto.z);
            float menor = float.MaxValue, maior = float.MinValue;
            if (chao != null)
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * Mathf.PI / 4f;
                    float h = chao.Altura(ponto.x + Mathf.Cos(ang) * Raio, ponto.z + Mathf.Sin(ang) * Raio);
                    menor = Mathf.Min(menor, h);
                    maior = Mathf.Max(maior, h);
                }
            RecolherAs(a);
            SoltarA(a);
            _postos.Remove(a);
            var d = lista[a];
            d.centro = ponto;
            lista[a] = d;
            Debug.Log($"[Mata] Acampamento {a} mudou para ({ponto.x:0}, {ponto.y:0}, {ponto.z:0}) (o teste).");
            bool plano = chao == null || maior - menor < 1.2f;
            return plano ? "mudou para 30 m à sua frente." : $"mudou para 30 m à sua frente, mas o chão não é plano ({maior - menor:0.0} m de diferença em 9 m).";
        }

        /// <summary>F1: força as poses da noite (ou volta ao relógio).</summary>
        internal bool TrocarANoiteDasPoses()
        {
            _forcarNoite = !_forcarNoite;
            return _forcarNoite;
        }

        // ------------------------------------------------------------------ o estado, o Vazio e a marca

        bool NoAnfitriao => _s != null && _s.IsServer && _s.IsSpawned;

        // o estado novo, com o "desde" e a marca do mapa
        void MudarOEstado(int a, EstadoDaMata e)
        {
            var lista = Lista;
            if (lista == null || a < 0 || a >= lista.Count) return;
            var d = lista[a];
            d.estado = (byte)e;
            d.desde = RegrasDaParteB.HorasAgora;
            lista[a] = d;
            if (e != EstadoDaMata.Pedindo && e != EstadoDaMata.Amigos) TirarAZona(a);
            TrocarAMarca(a);
        }

        // todos mortos ou saídos: o acampamento fica vazio para sempre (a fogueira apagada, as barracas de pé)
        void ConferirOVazio(int a)
        {
            var lista = Lista;
            if (lista == null || a < 0 || a >= lista.Count) return;
            var d = lista[a];
            if (d.estado == (byte)EstadoDaMata.Vazio) return;
            int fora = d.mortos | d.saidos;
            for (int i = 0; i < d.pessoas; i++) if ((fora & (1 << i)) == 0) return;
            _limparDesde.Remove(a);
            MudarOEstado(a, EstadoDaMata.Vazio);
            Debug.Log($"[Mata] Acampamento {a} ficou vazio.");
        }

        const byte CorDaMarca = 4;
        const string AutorDaMarca = "Mata";

        static string TextoDaMarca(EstadoDaMata e) => e switch
        {
            EstadoDaMata.Amigos => "Acampamento amigo",
            EstadoDaMata.Hostis => "Acampamento hostil",
            EstadoDaMata.Vazio => "Acampamento vazio",
            _ => "Acampamento na mata",
        };

        /// <summary>
        /// A marca acompanha o estado: o texto da marca "Mata" do acampamento é trocado pelo EditarMarca (a mesma marca, o
        /// mesmo id); sem ela (apagada por alguém, ou o limite de marcas), entra uma nova. Só depois de descoberto.
        /// </summary>
        void TrocarAMarca(int a)
        {
            var lista = Lista;
            var lw = MundoDeLakewood.Instancia;
            if (lista == null || lw == null || lw.Marcas == null || a < 0 || a >= lista.Count) return;
            var d = lista[a];
            if (d.descoberto == 0) return;
            string texto = TextoDaMarca((EstadoDaMata)d.estado);
            var onde = d.centro + Vector3.up * 1.5f;
            var marcas = lw.Marcas;
            for (int i = 0; i < marcas.Count; i++)
            {
                var m = marcas[i];
                if (m.tipo == UI.TipoDeMarca.Ping || m.autor.ToString() != AutorDaMarca) continue;
                float dx = m.pos.x - onde.x, dz = m.pos.z - onde.z;
                if (dx * dx + dz * dz > 2f * 2f) continue;
                if (m.texto.ToString() != texto) lw.EditarMarca(m.id, CorDaMarca, texto);
                return;
            }
            lw.PorMarca(UI.TipoDeMarca.Anotacao, onde, CorDaMarca, texto, ulong.MaxValue, AutorDaMarca);
        }

        // as marcas da mata saem todas (o sorteio novo do F1)
        static void TirarAsMarcas()
        {
            var lw = MundoDeLakewood.Instancia;
            if (lw == null || lw.Marcas == null) return;
            var ids = new List<ushort>();
            foreach (var m in lw.Marcas) if (m.autor.ToString() == AutorDaMarca) ids.Add(m.id);
            foreach (var id in ids) lw.ApagarMarca(id);
        }

        // ------------------------------------------------------------------ os nomes (os logs, o F1)

        internal static string NomeDoTipo(TipoDaMata t) => t switch
        {
            TipoDaMata.Familia => "Família",
            TipoDaMata.Cacadores => "Caçadores",
            _ => "Fugitivos",
        };

        internal static string NomeDoEstado(EstadoDaMata e) => e switch
        {
            EstadoDaMata.Pedindo => "pedindo",
            EstadoDaMata.Limpando => "limpando",
            EstadoDaMata.Amigos => "amigos",
            EstadoDaMata.Hostis => "hostis",
            _ => "vazio",
        };

        internal static string TextoDoPedido(AcampamentoDaMata d)
        {
            var p = (TipoDePedido)d.pedido;
            if (p == TipoDePedido.Limpar) return $"Limpar ({d.quantos} zumbis)";
            string nome = p == TipoDePedido.Comida ? "Comida" : p == TipoDePedido.Remedio ? "Remédio" : "Item";
            return $"{nome} ({Itens.ComNumero(d.item, d.quantos)})";
        }

        static string NomeDe(JogadorRede j) => TratarOAmigo.NomeDe(j) ?? "um jogador";
    }
}
