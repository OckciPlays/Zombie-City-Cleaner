using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// Os corpos dos recrutados (10/12/2026, a Parte B do Docs/32: a etapa 8, o M8), no anfitrião. O refúgio fica longe dos
    /// jogadores boa parte do tempo: com alguém a até 150 m do núcleo, a âncora do NavMesh entra (o quadrado de 2 × o raio da
    /// área + 30 m) e, com ela pronta, cada ficha NaBase ganha um corpo (um por quadro). Com todos a mais de 180 m (ou sem
    /// núcleo), os corpos somem e a vida volta para a ficha. Quem chega de viagem com alguém por perto nasce na borda da área,
    /// do lado de onde veio, onde ninguém vê. O corpo é só a vista: nunca cria nem tira ficha, só escreve a vida e o Morto.
    /// Aqui também os invasores do F1 (a ação 71).
    /// </summary>
    public partial class RefugioDoMundo
    {
        const float PertoParaAparecer = 150f, LongeParaSumir = 180f;
        /// <summary>A quem chega: o lugar na borda da área precisa estar fora da vista (m).</summary>
        const float VistaDaChegada = 25f;

        // os corpos no mundo, pela ficha (os que partiram para o trabalho ou dispensados saem daqui)
        readonly Dictionary<ushort, Sobrevivente> _corpos = new Dictionary<ushort, Sobrevivente>();
        // a fila de quem vai aparecer (um por quadro) e quem acabou de chegar de viagem (nasce na borda)
        readonly List<ushort> _aAparecer = new List<ushort>();
        readonly HashSet<ushort> _chegando = new HashSet<ushort>();
        readonly List<Sobrevivente> _paraTirar = new List<Sobrevivente>();
        readonly List<ushort> _idsParaTirar = new List<ushort>();
        // o grupo de todos os corpos do refúgio (aliado: o tiro deles não fere os jogadores e fere os NPCs hostis)
        GrupoDeSobreviventes _grupoDoRefugio = NovoGrupoDoRefugio();
        // a âncora do NavMesh (o dono é este objeto: um por refúgio)
        readonly object _chaveDaAncora = new object();
        bool _ancorado;
        // algum jogador a até 180 m do núcleo no último segundo (quem chega ou volta nessa hora aparece pela borda)
        bool _jogadorPerto;
        Vector3 _centroDaAncora;
        float _ladoDaAncora;

        static GrupoDeSobreviventes NovoGrupoDoRefugio() => new GrupoDeSobreviventes { cidade = -1, aliado = true, refugio = true };

        /// <summary>Quantos corpos de recrutados estão no mundo agora (para o F1).</summary>
        internal int CorposNoMundo => _corpos.Count;

        // a cada segundo: a âncora, os corpos que somem e a fila de quem aparece
        void OsCorpos()
        {
            var fichas = Fichas;
            if (fichas == null) return;
            bool temNucleo = ConstrucoesNoMundo.NucleoDoRefugio(out var n);
            float perto = temNucleo ? JogadorMaisPertoDe(n.pos) : float.MaxValue;
            _jogadorPerto = temNucleo && perto <= LongeParaSumir;
            if (!temNucleo || perto > LongeParaSumir)
            {
                SumirComTodos(temNucleo ? "todos os jogadores a mais de 180 m" : "sem núcleo");
                return;
            }
            // sem ninguém na base e sem corpo no mundo, a âncora não serve para nada (o núcleo de quem ainda não tem morador
            // assava um NavMesh de até 120 m de lado à toa); os invasores do F1, se houver, ficam
            bool alguemNaBase = _corpos.Count > 0 || _grupoDoRefugio.membros.Count > 0;
            for (int k = 0; !alguemNaBase && k < fichas.Count; k++) alguemNaBase = fichas[k].estado == (byte)EstadoDoRecrutado.NaBase;
            if (!alguemNaBase)
            {
                if (_ancorado)
                {
                    NavMeshDoMundo.Soltar(_chaveDaAncora);
                    _ancorado = false;
                    Debug.Log("[Recrutados] A âncora do NavMesh do refúgio saiu (ninguém na base).");
                }
                _aAparecer.Clear();
                return;
            }
            if (perto <= PertoParaAparecer)
            {
                float lado = 2f * ConstrucoesNoMundo.RaioDoNucleo(n) + 30f;
                if (!_ancorado || (_centroDaAncora - n.pos).sqrMagnitude > 0.01f || !Mathf.Approximately(_ladoDaAncora, lado))
                {
                    NavMeshDoMundo.Ancorar(_chaveDaAncora, n.pos, lado);
                    _ancorado = true;
                    _centroDaAncora = n.pos;
                    _ladoDaAncora = lado;
                    Debug.Log($"[Recrutados] A âncora do NavMesh do refúgio entrou ({lado:0} m de lado, no núcleo em {n.pos:F0}).");
                }
            }
            // as camas de agora (os corpos vão para elas na hora de dormir)
            DistribuirAsCamas(Mathf.FloorToInt(CicloDoDia.Hora));
            ConferirOsCorpos();
            bool pronta = _ancorado && NavMesh.SamplePosition(n.pos, out _, 3f, NavMesh.AllAreas);
            if (!pronta || perto > PertoParaAparecer) return;
            for (int k = 0; k < fichas.Count; k++)
            {
                var f = fichas[k];
                if (f.estado != (byte)EstadoDoRecrutado.NaBase || _corpos.ContainsKey(f.id) || _aAparecer.Contains(f.id)) continue;
                _aAparecer.Add(f.id);
            }
        }

        // a menor distância (no plano) de um jogador ao ponto
        static float JogadorMaisPertoDe(Vector3 p)
        {
            float menor = float.MaxValue;
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned) continue;
                var q = j.transform.position;
                float dx = q.x - p.x, dz = q.z - p.z;
                menor = Mathf.Min(menor, dx * dx + dz * dz);
            }
            return menor < float.MaxValue ? Mathf.Sqrt(menor) : float.MaxValue;
        }

        // os corpos que sobram: o que sumiu da rede sai do mapa; o de uma ficha que não está mais na base (morreu de fome, o
        // F1 abriu a vaga) some quando ninguém vê; o guarda fica sabendo que é guarda
        void ConferirOsCorpos()
        {
            if (_corpos.Count == 0) return;
            _idsParaTirar.Clear();
            foreach (var kv in _corpos)
            {
                var s = kv.Value;
                if (s == null || !s.IsSpawned || s.Morto)
                {
                    _idsParaTirar.Add(kv.Key);
                    continue;
                }
                if (Ficha(kv.Key, out var f) && f.estado == (byte)EstadoDoRecrutado.NaBase)
                {
                    s.EhGuarda = f.trabalho == (byte)TrabalhoDoRecrutado.Guarda;
                    continue;
                }
                if (!Sobrevivente.NinguemVe(s.transform.position + Vector3.up * 1.2f, VistaDaChegada)) continue;
                _idsParaTirar.Add(kv.Key);
                Debug.Log($"[Recrutados] O corpo de {s.Nome} saiu (a ficha {kv.Key} não está mais na base).");
                Despawnar(s);
            }
            foreach (var id in _idsParaTirar) _corpos.Remove(id);
            _idsParaTirar.Clear();
        }

        // um por quadro, da fila
        void AparecerUmCorpo()
        {
            while (_aAparecer.Count > 0)
            {
                ushort id = _aAparecer[0];
                _aAparecer.RemoveAt(0);
                if (AparecerOCorpo(id)) return;
            }
        }

        // o corpo da ficha nasce: na borda (quem acabou de chegar, fora da vista) ou no lugar dele no refúgio. Falso: não nasceu
        // (tenta de novo no próximo segundo, se ainda valer)
        bool AparecerOCorpo(ushort id)
        {
            var fichas = Fichas;
            if (fichas == null || _s == null || _s.prefab == null || _corpos.ContainsKey(id)) return false;
            int k = IndiceDaFicha(id);
            if (k < 0) return false;
            var f = fichas[k];
            if (f.estado != (byte)EstadoDoRecrutado.NaBase || !ConstrucoesNoMundo.NucleoDoRefugio(out var n)) return false;
            bool naBorda = _chegando.Contains(id);
            Vector3 pos;
            float giro;
            if (naBorda)
            {
                Vector3 de = f.chave.origem != OrigemDoNpc.Nenhuma ? LugarDaOrigem(f.chave) : n.pos;
                var dir = de - n.pos;
                dir.y = 0f;
                if (dir.sqrMagnitude < 1f) dir = Quaternion.Euler(0f, id * 137.5f, 0f) * Vector3.forward;
                dir.Normalize();
                pos = n.pos + dir * (ConstrucoesNoMundo.RaioDoNucleo(n) + 8f);
                giro = Quaternion.LookRotation(-dir).eulerAngles.y;
            }
            else
            {
                float angulo = id * 137.5f, raio = 4f + (id * 0.618f % 1f) * 3f;
                var dir = Quaternion.Euler(0f, angulo, 0f) * Vector3.forward;
                pos = n.pos + dir * raio;
                giro = Quaternion.LookRotation(-dir).eulerAngles.y;
            }
            // (11/12/2026, a regressão da Parte B: o ponto fica na altura do núcleo; num morro a borda ficava 5–7 m acima ou
            // abaixo do chão, o SamplePosition de 4 m nunca achava o NavMesh e quem voltava não nascia enquanto houvesse alguém
            // perto. Agora vai à altura do NavMesh embaixo dele, como o posto e a saída, aceitando até 4 m no plano.)
            if (!NaAlturaDoNavMesh(pos, out var noNavMesh)) return false;
            float dxN = noNavMesh.x - pos.x, dzN = noNavMesh.z - pos.z;
            if (dxN * dxN + dzN * dzN > 16f) return false;
            pos = noNavMesh;
            if (naBorda && !Sobrevivente.NinguemVe(pos + Vector3.up * 1.2f, VistaDaChegada)) return false;
            _chegando.Remove(id);

            var go = Instantiate(_s.prefab, pos, Quaternion.Euler(0f, giro, 0f));
            var sob = go.GetComponent<Sobrevivente>();
            var no = go.GetComponent<NetworkObject>();
            if (sob == null || no == null)
            {
                Destroy(go);
                return false;
            }
            string nome = NomeDaFicha(f);
            sob.Preparar(new IdentidadeDoSobrevivente   // (11/12/2026, a Parte C, lote 1: antes do Spawn, sem o aviso da NetworkVariable)
            {
                semente = f.semente, arma = f.arma, roupa = f.roupa, grupo = (ushort)(Sobrevivente.GrupoDosRecrutados + f.id),
                papel = PapelDoSobrevivente.Recrutado, indice = 0, branca = f.branca,
            });
            sob.grupo = _grupoDoRefugio;
            sob.ficha = f.id;
            sob.posto = pos;
            sob.giroDoPosto = giro;
            sob.nome = nome;
            sob.EhGuarda = f.trabalho == (byte)TrabalhoDoRecrutado.Guarda;
            SobreviventesDoMundo.Encher(sob, f.arma, false, f.branca);
            // o recrutado morto não deixa saque além da arma: a mochila do Encher fica vazia
            sob.mochila.Clear();
            sob.mochilaVestida = Item.Nada;
            sob.dinheiro = 0;
            no.Spawn(true);
            // (o AoNascerNoServidor, no Spawn, põe a vida cheia: a da ficha vem depois)
            sob.vida = Mathf.Clamp(f.vida, 1, 100);
            if (sob.agente != null && sob.agente.isOnNavMesh) sob.agente.Warp(pos);
            _grupoDoRefugio.membros.Add(sob);
            _corpos[f.id] = sob;
            // o corpo de mulher ou de homem sai da semente (o Vestir do spawn): a ficha passa a guardar o do corpo
            bool mulher = sob.Mulher;
            k = IndiceDaFicha(id);
            if (k >= 0 && (fichas[k].mulher != 0) != mulher)
            {
                var certa = fichas[k];
                certa.mulher = (byte)(mulher ? 1 : 0);
                fichas[k] = certa;
                nome = NomeDaFicha(certa);
                sob.nome = nome;
            }
            Debug.Log($"[Recrutados] Corpo de {nome} apareceu {(naBorda ? "na borda da área (chegando)" : "no refúgio")} (ficha {id}, vida {f.vida}, {NomeDoTrabalho((TrabalhoDoRecrutado)f.trabalho)}).");
            return true;
        }

        // todos os corpos somem (a vida volta às fichas) e a âncora sai
        void SumirComTodos(string porque)
        {
            if (_ancorado)
            {
                NavMeshDoMundo.Soltar(_chaveDaAncora);
                _ancorado = false;
                Debug.Log($"[Recrutados] A âncora do NavMesh do refúgio saiu ({porque}).");
            }
            _aAparecer.Clear();
            _chegando.Clear();
            RecolherOsInvasores();
            if (_grupoDoRefugio.membros.Count == 0 && _corpos.Count == 0) return;
            VidaDosCorposNasFichas();
            // (numa cópia: o Despawn chama o AoSumirNoServidor, que tira a pessoa do membros no meio da volta)
            _paraTirar.Clear();
            _paraTirar.AddRange(_grupoDoRefugio.membros);
            foreach (var s in _corpos.Values)
                if (!_paraTirar.Contains(s)) _paraTirar.Add(s);
            int vivos = 0;
            foreach (var s in _paraTirar)
            {
                if (s == null) continue;
                if (s.IsSpawned && !s.Morto) vivos++;
                Despawnar(s);
            }
            _paraTirar.Clear();
            _grupoDoRefugio.membros.Clear();
            _corpos.Clear();
            if (vivos > 0) Debug.Log($"[Recrutados] {vivos} {(vivos == 1 ? "corpo sumiu" : "corpos sumiram")} ({porque}); a vida voltou às fichas.");
        }

        static void Despawnar(Sobrevivente s)
        {
            if (s == null) return;
            var no = s.NetworkObject;
            if (no != null && no.IsSpawned) no.Despawn(true);
        }

        // o fim da partida, ou o save que vai entrar: os corpos (se ainda há) e a âncora do começo
        void ZerarOsCorpos()
        {
            if (_ancorado) NavMeshDoMundo.Soltar(_chaveDaAncora);
            _ancorado = false;
            _jogadorPerto = false;
            _aAparecer.Clear();
            _chegando.Clear();
            bool naRede = _s != null && _s.IsSpawned && _s.IsServer;
            if (naRede)
            {
                _paraTirar.Clear();
                _paraTirar.AddRange(_grupoDoRefugio.membros);
                foreach (var s in _corpos.Values)
                    if (!_paraTirar.Contains(s)) _paraTirar.Add(s);
                foreach (var s in _paraTirar) Despawnar(s);
                _paraTirar.Clear();
                RecolherOsInvasores();
            }
            _corpos.Clear();
            _invasores.Clear();
            _invasoresSemVidaDesde.Clear();
            _grupoDoRefugio = NovoGrupoDoRefugio();
        }

        // ------------------------------------------------------------------ o corpo ferido e o corpo morto (do Sobrevivente.Cabeca.cs)

        /// <summary>No anfitrião (o Ferir): o recrutado ferido por alguém reclama ("Sou eu!"), no máximo uma vez a cada 3 s.</summary>
        internal void AoFerirORecrutado(Sobrevivente s, JogadorRede autor)
        {
            if (s == null || autor == null || s.vida <= 0f || !s.SouEuAgora()) return;
            s.Falar(Frase.SouEu, true);
        }

        /// <summary>
        /// No anfitrião (o Morrer): a ficha vira Morto (a cama fica livre: as camas saem a cada hora), o aviso a todos e a arma
        /// no chão (a mochila dele está vazia).
        /// </summary>
        internal void AoMorrerNaBase(Sobrevivente s)
        {
            if (s == null) return;
            bool emPerigo = s.EmPerigo;
            ushort id = s.FichaNaRede;
            if (_corpos.TryGetValue(id, out var corpo) && corpo == s) _corpos.Remove(id);
            var fichas = Fichas;
            int k = IndiceDaFicha(s.ficha);
            if (fichas != null && k >= 0 && fichas[k].estado != (byte)EstadoDoRecrutado.Morto)
            {
                var f = fichas[k];
                f.estado = (byte)EstadoDoRecrutado.Morto;
                f.vida = 0;
                f.voltaEm = RegrasDaParteB.HorasAgora;
                fichas[k] = f;
                _fomeExata.Remove(f.id);
                _camaDe.Remove(f.id);
                string nome = NomeDaFicha(f);
                AvisarTodos(emPerigo ? $"{nome} morreu defendendo o refúgio." : $"{nome} morreu no refúgio.");
                Debug.Log($"[Recrutados] {nome} morreu no refúgio (ficha {f.id}{(emPerigo ? ", lutando" : "")}{(s.matador != null ? ", por um jogador" : "")}).");
            }
            SobreviventesDoMundo.LargarAMochila(s, null);
        }

        // ------------------------------------------------------------------ os invasores do F1 (a ação 71)

        readonly List<GrupoDeSobreviventes> _invasores = new List<GrupoDeSobreviventes>();
        readonly Dictionary<GrupoDeSobreviventes, float> _invasoresSemVidaDesde = new Dictionary<GrupoDeSobreviventes, float>();

        /// <summary>
        /// No anfitrião (o F1): um grupo hostil de 2 sobreviventes a 40 m do núcleo do refúgio, do lado de quem pediu. Devolve
        /// o aviso.
        /// </summary>
        internal string PorInvasores(Vector3 deQuem)
        {
            if (_s == null || !_s.IsSpawned || !_s.IsServer || _s.prefab == null) return "Sem o mundo dos sobreviventes";
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n)) return "Sem núcleo do refúgio";
            var dir = deQuem - n.pos;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1f) dir = Vector3.forward;
            dir.Normalize();
            var lugar = n.pos + dir * 40f;
            if (!NavMesh.SamplePosition(lugar, out var hit, 6f, NavMesh.AllAreas)) return "Sem NavMesh a 40 m do núcleo (chegue mais perto e tente de novo)";
            lugar = hit.position;
            var g = new GrupoDeSobreviventes { cidade = -1, quantos = 2 };   // (cidade -1, sem acampamento: hostil)
            for (int i = 0; i < 2; i++)
            {
                var p = lugar + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.right * 1.5f;
                if (NavMesh.SamplePosition(p, out var h2, 2f, NavMesh.AllAreas)) p = h2.position;
                var olhar = n.pos - p;
                olhar.y = 0f;
                var go = Instantiate(_s.prefab, p, Quaternion.LookRotation(olhar.sqrMagnitude > 0.01f ? olhar : Vector3.forward));
                var sob = go.GetComponent<Sobrevivente>();
                var no = go.GetComponent<NetworkObject>();
                if (sob == null || no == null)
                {
                    Destroy(go);
                    continue;
                }
                var arma = SobreviventesDoMundo.ArmaDoCivil(Combat.TipoDeArma.Pistola);
                sob.Preparar(new IdentidadeDoSobrevivente   // (11/12/2026, a Parte C, lote 1: antes do Spawn, sem o aviso da NetworkVariable)
                {
                    semente = Random.Range(1, int.MaxValue), arma = arma, roupa = 0, grupo = 0,
                    papel = i == 0 ? PapelDoSobrevivente.Lider : PapelDoSobrevivente.Busca, indice = (byte)i, branca = Item.Nada,
                });
                sob.grupo = g;
                SobreviventesDoMundo.Encher(sob, arma);
                no.Spawn(true);
                if (sob.agente != null && sob.agente.isOnNavMesh) sob.agente.Warp(p);
                g.membros.Add(sob);
            }
            if (g.membros.Count == 0) return "Os invasores não nasceram (o prefab sem o Sobrevivente)";
            _invasores.Add(g);
            Debug.Log($"[Recrutados] F1: {g.membros.Count} invasores hostis a 40 m do núcleo do refúgio ({lugar:F0}).");
            return $"{g.membros.Count} invasores hostis a 40 m do núcleo";
        }

        // os grupos dos invasores pensam (o combate vence em 30 s); sem ninguém vivo, os corpos saem 90 s depois
        void PensarOsInvasores(float agora)
        {
            for (int i = _invasores.Count - 1; i >= 0; i--)
            {
                var g = _invasores[i];
                g.Pensar();
                if (g.Vivos > 0)
                {
                    _invasoresSemVidaDesde.Remove(g);
                    continue;
                }
                if (!_invasoresSemVidaDesde.TryGetValue(g, out float desde))
                {
                    _invasoresSemVidaDesde[g] = agora;
                    continue;
                }
                if (agora - desde < 90f) continue;
                RecolherOGrupo(g);
                _invasoresSemVidaDesde.Remove(g);
                _invasores.RemoveAt(i);
            }
        }

        void RecolherOsInvasores()
        {
            foreach (var g in _invasores) RecolherOGrupo(g);
            _invasores.Clear();
            _invasoresSemVidaDesde.Clear();
        }

        void RecolherOGrupo(GrupoDeSobreviventes g)
        {
            _paraTirar.Clear();
            _paraTirar.AddRange(g.membros);
            foreach (var s in _paraTirar) Despawnar(s);
            _paraTirar.Clear();
            g.membros.Clear();
        }
    }
}
