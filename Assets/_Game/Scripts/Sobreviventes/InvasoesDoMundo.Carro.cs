using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Vehicles;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D9b, a seção 14.1 do projeto) A perua da invasão. Com a invasão na vista, metade (o
    /// sorteio pela semente da partida e pelo número da invasão) chega numa perua pela rua, se der:
    ///  - <b>a rota</b>: <see cref="LakewoodNaCena.PelasRuasAte"/> da ponta da Quarry Road (o portão da pedreira) até o núcleo do
    ///    refúgio; a perua aparece no primeiro ponto da rota a 120–150 m do núcleo, na rua, fora d'água, onde ninguém vê (60 m),
    ///    virada para a frente da rota: dentro da colisão da âncora da invasão (220 m de lado, ~160 m de raio), nunca longe;
    ///  - <b>o carro</b>: o molde do PorOsCarros do ataque dos rebeldes (LakewoodNaCena.Perseguicao.cs), copiado: o veículo 0
    ///    do Lakewood, de fábrica, com a lataria escura, e o <see cref="MotoristaNpc"/> seguindo a rota até o fim dela (a folga de
    ///    6 m, até 14 m/s);
    ///  - <b>descer</b>: a 12 m do fim da rota, presa, parada 8 s, virada, quebrada ou sem o motorista: a turma desce e segue a pé
    ///    para o núcleo (eles já são o grupo da invasão: a cabeça é a do D6a);
    ///  - <b>o carro depois</b>: parado, freado; sai (o RecolherACarroca, uma cópia das 12 linhas do RecolherOCarro, que é
    ///    privado e não é tocado) quando ninguém vê e todos os jogadores estão a mais de 140 m, ou depois do fim da invasão.
    /// Sem rota, sem lugar para a perua, ou com o fim da rota a mais de 140 m do núcleo (ou sem NavMesh lá): a pé, e o log diz
    /// por quê. O relatório da invasão que veio de carro diz "de carro" (o <see cref="ComoFoiAInvasao.DeCarro"/>).
    /// <para>
    /// <b>Como entra sem o D6b saber do D9b</b> (os dois foram escritos ao mesmo tempo, e o projeto não deu um gancho entre
    /// eles): o D9b não mexe no ritmo nem no nascer do D6b. Ele olha, a cada quadro, quem do grupo de uma invasão
    /// (<c>grupo.invasao &gt;= 0</c>, sem os olheiros e sem o teste 999 do F1) acabou de aparecer, decide a perua no primeiro
    /// deles e, se ela vier, põe cada um que aparece sentado nela (até 4: o motorista e mais 3; os outros vêm a pé de onde o D6b
    /// os pôs, fora da vista). O motor do D9b é uma rotina deste componente, ligada a cada partida pelo
    /// <see cref="GanchosDaParteC.AoComecarAPartida"/> (o Awake e o Update são do D6b). O relatório é marcado "de carro" pelo
    /// <see cref="GanchosDoLote2.AoAcabarAInvasao"/>. Só o anfitrião age. (O juntar do lote 2: dos ganchos do D6b, só o
    /// TentarAPerua, a invasão pedida "de carro", e o RecolherOD9b, a ação 105 e o começo da partida, estão aqui, no fim da
    /// seção da perua; o sorteio é o SorteioDaPerua do D6b.)
    /// </para>
    /// </summary>
    public partial class InvasoesDoMundo
    {
        // ------------------------------------------------------------------ os números do D9b que não estão no RegrasDoLote2

        /// <summary>A ponta da Quarry Road no mapa (a seção 13.1): o começo da rota da perua.</summary>
        static readonly Vector2 PontaDaQuarryRoadNoMapa = new Vector2(11280f, 8100f);
        /// <summary>O fim da rota a mais disto do núcleo (m): a pé.</summary>
        const float FimDaRotaAte = 140f;
        /// <summary>Ninguém vê o ponto da perua (o NinguemVe, m).</summary>
        const float PeruaNinguemVeA = 60f;
        /// <summary>A perua parada há tanto (s): a turma desce.</summary>
        const float PeruaParadaAte = 8f;
        /// <summary>A folga do fim da rota e a velocidade máxima (m, m/s).</summary>
        const float PeruaFolga = 6f, PeruaVelocidade = 14f;
        /// <summary>O carro sai com todos os jogadores a mais disto (m), fora da vista.</summary>
        const float PeruaSaiLonge = 140f;
        /// <summary>A invasão dos rivais de teste do F1 (a ação 103 do D6b): nunca de carro.</summary>
        const int InvasaoDoTesteDoF1 = 999;
        /// <summary>A perua obrigatória da ação 145 vale para a primeira invasão que aparecer neste tempo (s).</summary>
        const float PeruaObrigatoriaPor = 120f;

        // ------------------------------------------------------------------ o motor do D9b (a rotina, ligada a cada partida)

        static InvasoesDoMundo _instanciaDoD9b;
        Coroutine _rotinaDoD9b;
        float _proximoTiqueDosOlheiros, _proximaLimpezaDoD9b;

        /// <summary>O gerente das invasões desta partida (para o F1 do D9b), ou null.</summary>
        internal static InvasoesDoMundo DoD9b
        {
            get
            {
                if (_instanciaDoD9b != null) return _instanciaDoD9b;
                var sdm = SobreviventesDoMundo.Instancia;
                return sdm != null ? sdm.GetComponent<InvasoesDoMundo>() : null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarOD9bAoComecar() => _instanciaDoD9b = null;

        // depois do SubsystemRegistration (que zera os ganchos): a partida nova liga a rotina; o fim da invasão marca o relatório
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void OuvirOD9b()
        {
            GanchosDaParteC.AoComecarAPartida -= AoComecarAPartidaDoD9b;
            GanchosDaParteC.AoComecarAPartida += AoComecarAPartidaDoD9b;
            GanchosDoLote2.AoAcabarAInvasao -= AoAcabarAInvasaoDoD9b;
            GanchosDoLote2.AoAcabarAInvasao += AoAcabarAInvasaoDoD9b;
        }

        // (as duas máquinas, no OnNetworkSpawn do SobreviventesDoMundo)
        static void AoComecarAPartidaDoD9b()
        {
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null) return;
            var inv = sdm.GetComponent<InvasoesDoMundo>();
            if (inv != null) inv.ComecarOD9b(sdm.IsServer);
        }

        // zera o estado de partida do D9b e, no anfitrião, liga a rotina
        void ComecarOD9b(bool anfitriao)
        {
            _instanciaDoD9b = this;
            foreach (var p in _peruasDaInvasao) RecolherACarroca(p, true);
            _peruasDaInvasao.Clear();
            _gruposDecididosDoD9b.Clear();
            _invasoresVistosDoD9b.Clear();
            _peruaObrigatoriaAte = -1f;
            _ultimoPorQueAPe = null;
            _ultimaInvasaoDecidida = null;
            _ultimaDeCarro = false;
            _ultimaMarcada = false;
            _ultimaPeruaNoF1 = null;   // (12/12/2026, a revisão R2: a linha do F1 não traz a perua da partida de antes)
            _proximoTiqueDosOlheiros = 0f;
            _proximaLimpezaDoD9b = 0f;
            ZerarOsOlheirosDoD9b(true);
            if (_rotinaDoD9b != null) StopCoroutine(_rotinaDoD9b);
            _rotinaDoD9b = anfitriao ? StartCoroutine(RotinaDoD9b()) : null;
        }

        // no anfitrião: a perua a cada quadro (quem acabou de nascer entra antes do primeiro quadro desenhado); os olheiros 5 vezes
        // por segundo
        IEnumerator RotinaDoD9b()
        {
            while (true)
            {
                yield return null;
                var sdm = SobreviventesDoMundo.Instancia;
                if (sdm == null || !sdm.IsSpawned || !sdm.IsServer) continue;
                float agora = Time.time;
                try { TiqueDaPerua(agora); }
                catch (System.Exception e) { Debug.LogException(e); }
                if (agora < _proximoTiqueDosOlheiros) continue;
                _proximoTiqueDosOlheiros = agora + 0.2f;
                try { TiqueDosOlheiros(agora); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        // ------------------------------------------------------------------ a perua

        sealed class PeruaDaInvasao
        {
            public GrupoDeSobreviventes grupo;
            public int invasao;
            public Carro carro;
            public MotoristaNpc motorista;
            public readonly List<Vector3> rastro = new List<Vector3>();
            public Vector3 fim;
            public readonly List<Sobrevivente> sentados = new List<Sobrevivente>();
            public float criadaEm, ultimoSentouEm = -1f, partiuEm = -1f, desceuEm = -1f, viradaDesde = -1f;
            public bool partiu, desceram;
        }

        readonly List<PeruaDaInvasao> _peruasDaInvasao = new List<PeruaDaInvasao>();
        // os grupos de invasão já decididos (null: a pé) e quem já foi visto nascendo
        readonly Dictionary<GrupoDeSobreviventes, PeruaDaInvasao> _gruposDecididosDoD9b = new Dictionary<GrupoDeSobreviventes, PeruaDaInvasao>();
        readonly HashSet<Sobrevivente> _invasoresVistosDoD9b = new HashSet<Sobrevivente>();
        readonly List<GrupoDeSobreviventes> _gruposParaEsquecer = new List<GrupoDeSobreviventes>();
        readonly List<Sobrevivente> _vistosParaEsquecer = new List<Sobrevivente>();
        float _peruaObrigatoriaAte = -1f;
        string _ultimoPorQueAPe;
        // a última invasão decidida (para marcar o relatório dela "de carro")
        GrupoDeSobreviventes _ultimaInvasaoDecidida;
        bool _ultimaDeCarro, _ultimaMarcada;
        string _ultimaPeruaNoF1;

        /// <summary>Anfitrião (a ação 145): a próxima invasão que aparecer vem de perua, se der (sem o sorteio e sem a regra da pedreira).</summary>
        internal void PedirAPeruaObrigatoria()
        {
            _peruaObrigatoriaAte = Time.time + PeruaObrigatoriaPor;
            _ultimoPorQueAPe = null;
        }

        /// <summary>Anfitrião: desfaz o pedido da ação 145 (a invasão não começou).</summary>
        internal void CancelarAPeruaObrigatoria() => _peruaObrigatoriaAte = -1f;

        // (o juntar do lote 2) os 2 ganchos do D6b (InvasoesDoMundo.Ritmo.cs). A invasão pedida "de carro" (o Invadir do contrato
        // 6.2, o lote 3): a perua obrigatória para a turma que vai nascer, como a ação 145; ela nasce a pé (veio fica falso) e a
        // rotina daqui a senta na perua
        partial void TentarAPerua(InvasaoNaVista a, ref bool veio)
        {
            if (a != null && a.como == ComoFoiAInvasao.DeCarro) PedirAPeruaObrigatoria();
        }

        // tudo do D9b sai já (o começo da partida, o anfitrião saiu da rede, a ação 105 do F1): as peruas com quem está sentado e
        // os olheiros (vivos ou mortos) com a âncora deles
        partial void RecolherOD9b()
        {
            foreach (var p in _peruasDaInvasao) RecolherACarroca(p, true);
            _peruasDaInvasao.Clear();
            _peruaObrigatoriaAte = -1f;
            if (_grupoDosOlheirosD9b != null)
                foreach (var s in _grupoDosOlheirosD9b.membros.ToArray()) TirarOlheiro(s);
            FecharOsOlheiros();
        }

        void TiqueDaPerua(float agora)
        {
            // quem acabou de nascer num grupo de invasão: a decisão (no primeiro do grupo) e o banco
            var todos = Sobrevivente.Todos;
            for (int i = 0; i < todos.Count; i++)
            {
                var s = todos[i];
                if (s == null || !s.IsSpawned || s.Morto) continue;
                var g = s.grupo;
                if (g == null || g.invasao < 0 || g.olheiros || g.invasao == InvasaoDoTesteDoF1) continue;
                if (!_invasoresVistosDoD9b.Add(s)) continue;
                if (!_gruposDecididosDoD9b.TryGetValue(g, out var p))
                {
                    p = DecidirAPerua(g);
                    _gruposDecididosDoD9b[g] = p;
                }
                if (p != null) EmbarcarNaPerua(p, s, agora);
            }
            for (int i = _peruasDaInvasao.Count - 1; i >= 0; i--)
            {
                var p = _peruasDaInvasao[i];
                if (CuidarDaPerua(p, agora)) continue;
                RecolherACarroca(p, false);
                _peruasDaInvasao.RemoveAt(i);
            }
            if (agora >= _proximaLimpezaDoD9b)
            {
                _proximaLimpezaDoD9b = agora + 10f;
                EsquecerOsQueSairam();
            }
        }

        // a decisão, no primeiro do grupo que aparece: a perua pronta (o carro já na rua) ou null (a pé, com o porquê no log)
        PeruaDaInvasao DecidirAPerua(GrupoDeSobreviventes g)
        {
            bool obrigatoria = Time.time < _peruaObrigatoriaAte;
            if (obrigatoria) _peruaObrigatoriaAte = -1f;
            _ultimaInvasaoDecidida = g;
            _ultimaDeCarro = false;
            _ultimaMarcada = false;
            float desde = Time.realtimeSinceStartup;
            string porQue = PlanejarAPerua(g, obrigatoria, out var ponto, out var giro, out var rota, out int de, out int ate, out float metros);
            PeruaDaInvasao p = null;
            if (porQue == null)
            {
                p = PorAPerua(g, ponto, giro, rota, de, ate);
                if (p == null) porQue = "o carro não nasceu (o prefab sem o Carro)";
            }
            float ms = (Time.realtimeSinceStartup - desde) * 1000f;
            if (p == null)
            {
                _ultimoPorQueAPe = porQue;
                _ultimaPeruaNoF1 = $"a invasão {g.invasao} veio a pé: {porQue}";
                Debug.Log($"[Invasão de carro] A invasão {g.invasao} vem a pé{(obrigatoria ? " (a perua era obrigatória)" : "")}: {porQue} ({ms:0.0} ms).");
                return null;
            }
            _ultimaDeCarro = true;
            _ultimoPorQueAPe = null;
            float noNucleo = ConstrucoesNoMundo.NucleoDoRefugio(out var n) ? NoPlanoD9b(ponto - n.pos) : -1f;
            float pelaRua = 0f;
            for (int k = 1; k < p.rastro.Count; k++) pelaRua += NoPlanoD9b(p.rastro[k] - p.rastro[k - 1]);
            float fimNoNucleo = noNucleo >= 0f ? NoPlanoD9b(p.fim - n.pos) : -1f;
            _ultimaPeruaNoF1 = $"a invasão {g.invasao} de perua: nasceu a {noNucleo:0} m do núcleo, {pelaRua:0} m pela rua até o fim (a {fimNoNucleo:0} m)";
            Debug.Log($"[Invasão de carro] Rota de {metros:0} m; a perua nasce a {noNucleo:0} m do núcleo (a invasão {g.invasao}"
                      + $"{(obrigatoria ? ", obrigatória" : "")}; {pelaRua:0} m pela rua até o fim, a {fimNoNucleo:0} m do núcleo; {ms:0.0} ms).");
            return p;
        }

        // o plano da perua: null se vier de carro (o ponto, o giro e o trecho da rota, de 'de' a 'ate'); senão, o porquê de vir a pé
        string PlanejarAPerua(GrupoDeSobreviventes g, bool obrigatoria, out Vector3 ponto, out Quaternion giro, out List<Vector3> rota,
                              out int de, out int ate, out float metros)
        {
            ponto = default;
            giro = Quaternion.identity;
            rota = null;
            de = ate = -1;
            metros = 0f;
            if (!obrigatoria)
            {
                if (!RegrasDaParteC.Ligada) return "a Parte C desligada";
                int pedreira = SobreviventesDoMundo.IndiceDoLugar(LugaresDaParteC.NomeDaPedreira);
                if (pedreira < 0 || SobreviventesDoMundo.EstadoDe(pedreira) != EstadoDoLugar.Hostil) return "a pedreira não está hostil";
                if (!SorteioDaPerua(g.invasao)) return "o sorteio (metade vem a pé)";   // (o do D6b: o mesmo da linha do F1 108)
            }
            var lw = LakewoodNaCena.Instancia;
            if (lw == null) return "fora do Lakewood";
            if (lw.veiculos == null || lw.veiculos.Length == 0 || lw.veiculos[0] == null) return "sem o veículo 0 do Lakewood";
            if (SobreviventesDoMundo.Instancia == null) return "sem o mundo dos sobreviventes";
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n)) return "sem o núcleo do refúgio";
            var nucleo = n.pos;
            var portao = OrigemDeLakewood.NoMundo(PontaDaQuarryRoadNoMapa);
            rota = lw.PelasRuasAte(new Vector3(portao.x, nucleo.y, portao.y), nucleo, out _);
            if (rota == null || rota.Count < 3) return "sem rota pelas ruas da pedreira até o refúgio";
            for (int k = 1; k < rota.Count; k++) metros += NoPlanoD9b(rota[k] - rota[k - 1]);
            // o fim: o último ponto da rota com NavMesh (o da âncora da invasão ou o de um jogador), a até 140 m do núcleo
            ate = -1;
            for (int k = rota.Count - 1; k >= 1; k--)
            {
                if (NoPlanoD9b(rota[k] - nucleo) > FimDaRotaAte) continue;
                if (!NavMesh.SamplePosition(rota[k], out _, 4f, NavMesh.AllAreas)) continue;
                ate = k;
                break;
            }
            if (ate < 0)
            {
                float maisPerto = NoPlanoD9b(rota[rota.Count - 1] - nucleo);
                return maisPerto > FimDaRotaAte
                    ? $"o fim da rota a {maisPerto:0} m do núcleo (mais de {FimDaRotaAte:0})"
                    : "sem NavMesh no fim da rota (a âncora da invasão ainda não estava pronta?)";
            }
            // o ponto de nascer: o primeiro da rota a 120–150 m do núcleo, antes do fim, com chão, livre, seco e fora da vista
            var mundo = MundoDoJogo.Pronto;
            int faixa = 0;
            string ultimoMotivo = null;
            for (int k = 0; k < ate && faixa < 8; k++)
            {
                float d = NoPlanoD9b(rota[k] - nucleo);
                if (d > RegrasDoLote2.CarroNasceAte || d < RegrasDoLote2.CarroNasceDe) continue;
                faixa++;
                var rumo = rota[k + 1] - rota[k];
                rumo.y = 0f;
                if (rumo.sqrMagnitude < 0.01f) continue;
                var g0 = Quaternion.LookRotation(rumo.normalized, Vector3.up);
                // (o chão: de 3 m acima do asfalto para baixo, para não pegar a copa das árvores; a colisão é a da âncora)
                if (!Physics.Raycast(rota[k] + Vector3.up * 3f, Vector3.down, out var chao, 8f, 1, QueryTriggerInteraction.Ignore))
                {
                    ultimoMotivo = "sem chão com colisão na rua";
                    continue;
                }
                if (Physics.CheckBox(chao.point + Vector3.up * 1.15f, new Vector3(1.1f, 0.7f, 2.5f), g0, 1 | (1 << Carro.CamadaVeiculo), QueryTriggerInteraction.Ignore))
                {
                    ultimoMotivo = "a rua ocupada";
                    continue;
                }
                if (mundo != null && mundo.FunduraDaAgua(chao.point.x, chao.point.z, out _) > 0.02f)
                {
                    ultimoMotivo = "na água";
                    continue;
                }
                if (!Sobrevivente.NinguemVe(chao.point + Vector3.up * 1.2f, PeruaNinguemVeA))
                {
                    ultimoMotivo = "à vista de um jogador";
                    continue;
                }
                ponto = chao.point + Vector3.up * 0.55f;
                giro = g0;
                de = k;
                return null;
            }
            if (faixa == 0) return $"a rota não passa a {RegrasDoLote2.CarroNasceDe:0}–{RegrasDoLote2.CarroNasceAte:0} m do núcleo antes do fim";
            return $"nenhum dos {faixa} pontos da rota a {RegrasDoLote2.CarroNasceDe:0}–{RegrasDoLote2.CarroNasceAte:0} m serve (o último: {ultimoMotivo})";
        }

        // (o juntar do lote 2: o sorteio da metade é o SorteioDaPerua do D6b, InvasoesDoMundo.Ritmo.cs, pela semente da partida e
        // pelo número da invasão; o SorteioDaPeruaD9b daqui, com outra conta, saiu: o F1 108 e a perua discordavam)

        // o carro na rua (o molde do PorOsCarros, copiado): de fábrica, escuro, com o motorista NPC esperando a turma
        PeruaDaInvasao PorAPerua(GrupoDeSobreviventes g, Vector3 ponto, Quaternion giro, List<Vector3> rota, int de, int ate)
        {
            var lw = LakewoodNaCena.Instancia;
            var go = Instantiate(lw.veiculos[0], ponto, giro);
            go.name = "Perua do clã";
            var carro = go.GetComponent<Carro>();
            var no = go.GetComponent<NetworkObject>();
            if (carro == null || no == null)
            {
                Destroy(go);
                return null;
            }
            carro.ArrumadoDeFabrica();
            no.Spawn(true);
            carro.MarcarDosRebeldes();
            var p = new PeruaDaInvasao { grupo = g, invasao = g.invasao, carro = carro, criadaEm = Time.time };
            for (int k = de; k <= ate && k < rota.Count; k++) p.rastro.Add(rota[k]);
            p.fim = p.rastro[p.rastro.Count - 1];
            var fim = p.fim;
            var mot = go.AddComponent<MotoristaNpc>();
            mot.carro = carro;
            mot.rastro = p.rastro;
            mot.alvo = () => fim;
            mot.velocidadeDoAlvo = null;
            mot.folga = PeruaFolga;
            mot.velocidadeMaxima = PeruaVelocidade;
            mot.ativo = false;
            p.motorista = mot;
            _peruasDaInvasao.Add(p);
            return p;
        }

        // quem acabou de nascer senta na perua (o primeiro no volante), enquanto ela não saiu e tem lugar
        void EmbarcarNaPerua(PeruaDaInvasao p, Sobrevivente s, float agora)
        {
            if (p.partiu || p.carro == null || !p.carro.IsSpawned || p.sentados.Count >= Carro.Lugares) return;
            int lugar = p.sentados.Count;
            s.SentarNoCarro(p.carro, lugar);
            if (!s.NoBanco) return;
            if (lugar == 0) p.motorista.motorista = s;
            p.sentados.Add(s);
            p.ultimoSentouEm = agora;
        }

        // a perua: sair (todos sentados, ou ninguém mais nasceu em 1 s), descer, e sair da cena. Falso: recolher
        bool CuidarDaPerua(PeruaDaInvasao p, float agora)
        {
            var carro = p.carro;
            if (carro == null || !carro.IsSpawned)
            {
                p.carro = null;
                return false;
            }
            if (!p.partiu)
            {
                if (p.sentados.Count == 0)
                {
                    // (ninguém sentou: a invasão nasceu e sumiu, ou o carro ficou sem turma)
                    return agora - p.criadaEm < 5f || !Sobrevivente.NinguemVe(carro.transform.position + Vector3.up, PeruaNinguemVeA);
                }
                if (p.sentados.Count >= Carro.Lugares || agora - p.ultimoSentouEm > 1f) PartirAPerua(p, agora);
                return true;
            }
            if (!p.desceram)
            {
                string porque = PorQueDescer(p, agora);
                if (porque != null) DescerDaPerua(p, porque, agora);
                return true;
            }
            // depois de descer: sai quando ninguém vê e todos estão longe, ou a invasão acabou (30 s depois), ou em 15 min
            var onde = carro.transform.position;
            if (!Sobrevivente.NinguemVe(onde + Vector3.up, PeruaNinguemVeA)) return true;
            if (GrupoDeSobreviventes.PertoDeUmJogador(onde) > PeruaSaiLonge) return false;
            if (!TemAlguemVivoD9b(p.grupo) && agora - p.desceuEm > 30f) return false;
            return agora - p.criadaEm < 900f;
        }

        void PartirAPerua(PeruaDaInvasao p, float agora)
        {
            p.partiu = true;
            p.partiuEm = agora;
            p.carro.LigarMotoristaNpc(true);
            p.motorista.ativo = true;
            Debug.Log($"[Invasão de carro] A perua saiu com {p.sentados.Count} sentado(s) ({p.rastro.Count} pontos de rota).");
        }

        string PorQueDescer(PeruaDaInvasao p, float agora)
        {
            var carro = p.carro;
            var mot = p.motorista;
            if (carro.Virado) { if (p.viradaDesde < 0f) p.viradaDesde = agora; }
            else p.viradaDesde = -1f;
            if (NoPlanoD9b(carro.transform.position - p.fim) <= RegrasDoLote2.CarroDesceA) return "chegou ao fim da rota";
            if (p.viradaDesde >= 0f && agora - p.viradaDesde > 2f) return "virou";
            if (mot != null && mot.motorista != null && (mot.motorista.Morto || !mot.motorista.NoBanco)) return "o motorista caiu";
            if (mot == null || mot.Desistiu) return "ficou presa";
            if (carro.Fervendo) return "quebrou";
            if (agora - p.partiuEm > 3f && mot.ParadoHa > PeruaParadaAte) return $"parada há {PeruaParadaAte:0} s";
            if (agora - p.partiuEm > 120f) return "demorou demais";
            int vivos = 0;
            foreach (var s in p.sentados) if (s != null && !s.Morto && s.NoBanco) vivos++;
            return vivos == 0 ? "ninguém vivo no carro" : null;
        }

        // a turma desce (o molde do Descer do ataque): o carro freado, cada um do lado da porta; a cabeça do invasor leva ao núcleo
        void DescerDaPerua(PeruaDaInvasao p, string porque, float agora)
        {
            p.desceram = true;
            p.desceuEm = agora;
            if (p.motorista != null) p.motorista.ativo = false;
            if (p.carro != null && p.carro.IsSpawned) p.carro.LigarMotoristaNpc(false);
            int desceram = 0;
            foreach (var s in p.sentados.ToArray())
            {
                if (s == null || s.Morto || !s.NoBanco) continue;
                s.DescerDoCarro();
                desceram++;
            }
            float doFim = p.carro != null ? NoPlanoD9b(p.carro.transform.position - p.fim) : -1f;
            Debug.Log($"[Invasão de carro] Desceram a {doFim:0} m do fim ({porque}): {desceram} a pé (a invasão {p.invasao}).");
        }

        static bool TemAlguemVivoD9b(GrupoDeSobreviventes g)
        {
            if (g == null) return false;
            foreach (var s in g.membros) if (s != null && s.IsSpawned && !s.Morto) return true;
            return false;
        }

        // a cópia das 12 linhas do RecolherOCarro (LakewoodNaCena.Perseguicao.cs, privado): os que ainda estão sentados nela (não
        // desceram: são da perua) e o carro. Quem desceu é do grupo da invasão (o D6b recolhe)
        static void RecolherACarroca(PeruaDaInvasao p, bool todos)
        {
            foreach (var s in p.sentados.ToArray())
            {
                if (s == null || (!todos && s.Morto)) continue;
                if (!todos && (!s.NoBanco || s.CarroDoBanco != p.carro)) continue;
                var no = s.GetComponent<NetworkObject>();
                if (no != null && no.IsSpawned) no.Despawn(true);
            }
            p.sentados.Clear();
            if (p.carro != null && p.carro.IsSpawned) p.carro.NetworkObject.Despawn(true);
            p.carro = null;
        }

        // a cada 10 s: esquece quem já saiu da cena (os vistos e os grupos decididos sem ninguém)
        void EsquecerOsQueSairam()
        {
            _vistosParaEsquecer.Clear();
            foreach (var s in _invasoresVistosDoD9b) if (s == null || !s.IsSpawned) _vistosParaEsquecer.Add(s);
            foreach (var s in _vistosParaEsquecer) _invasoresVistosDoD9b.Remove(s);
            _gruposParaEsquecer.Clear();
            foreach (var kv in _gruposDecididosDoD9b)
            {
                bool alguem = false;
                foreach (var s in kv.Key.membros) if (s != null && s.IsSpawned) { alguem = true; break; }
                if (!alguem && (kv.Value == null || !_peruasDaInvasao.Contains(kv.Value))) _gruposParaEsquecer.Add(kv.Key);
            }
            foreach (var g in _gruposParaEsquecer) _gruposDecididosDoD9b.Remove(g);
        }

        // (no anfitrião) o D6b acabou uma invasão e pôs o relatório na lista: se ela veio de perua, o relatório diz "de carro"
        static void AoAcabarAInvasaoDoD9b(RelatorioDaInvasao r)
        {
            var inv = _instanciaDoD9b;
            if (inv != null) inv.MarcarORelatorioDaPerua(r);
        }

        void MarcarORelatorioDaPerua(RelatorioDaInvasao r)
        {
            if (r.Como != ComoFoiAInvasao.APe || !_ultimaDeCarro || _ultimaMarcada || _ultimaInvasaoDecidida == null) return;
            _ultimaMarcada = true;
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm != null && sdm.TrocarOComoDoRelatorio(r, ComoFoiAInvasao.DeCarro))
                Debug.Log($"[Invasão de carro] O relatório do dia {r.dia}, {r.hora}h: de carro.");
        }

        /// <summary>A linha da perua no F1 (só no anfitrião).</summary>
        internal string ResumoDaPerua()
        {
            var sb = new System.Text.StringBuilder("Perua: ");
            if (_peruaObrigatoriaAte > Time.time) sb.Append($"obrigatória na próxima invasão (mais {_peruaObrigatoriaAte - Time.time:0} s); ");
            int naRua = 0, sentados = 0;
            foreach (var p in _peruasDaInvasao)
            {
                if (p.carro == null) continue;
                naRua++;
                foreach (var s in p.sentados) if (s != null && !s.Morto && s.NoBanco) sentados++;
            }
            sb.Append(naRua > 0 ? $"{naRua} na rua, {sentados} sentado(s); " : "nenhuma na rua; ");
            sb.Append(_ultimaPeruaNoF1 ?? "nenhuma invasão decidida nesta partida");
            if (_ultimoPorQueAPe != null && _ultimaPeruaNoF1 == null) sb.Append($" (a pé: {_ultimoPorQueAPe})");
            return sb.ToString();
        }

        static float NoPlanoD9b(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
