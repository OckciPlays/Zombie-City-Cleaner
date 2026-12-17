using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D9b, a seção 14.2 do projeto) Os olheiros do clã. No dia de antes de uma invasão marcada
    /// (o <see cref="GanchosDoLote2.DiaDaInvasao"/> do D6b), das 8h às 18h, com um jogador a até 300 m do núcleo do refúgio:
    ///  - <b>nascem</b> dois, juntos (a 3 m), a 110–130 m do núcleo, no rumo da pedreira (±40°), fora da vista, com uma âncora
    ///    pequena de NavMesh (40 m: o chão e a colisão ali), um por tique. O grupo é de invasão (<c>invasao</c> 900–998, para não
    ///    cruzar com o número das invasões do D6b nem com o 999 do F1), com <c>olheiros</c> e o fogo segurado: a cabeça do D6a
    ///    os deixa parados, agachados, olhando para o núcleo; não atiram primeiro e os guardas do refúgio não os veem (quem acha
    ///    é o jogador). Identidade 9000 + o número, o papel Busca (o dos invasores do D6b; o projeto dizia Vigia, mas o Vigia é
    ///    o "da estrada" de hoje: o CarroQuebradoNaMira, o ajoelhado e a chave "Carro"), o rifle de sucata;
    ///  - <b>o aviso</b>: 30 a 90 s depois de nascerem, o recrutado do refúgio mais perto deles (a até 300 m) diz pela legenda
    ///    "Tem gente olhando a gente lá do {rumo}." Uma vez por dia (sem recrutado perto, tenta de novo a cada 10 s);
    ///  - <b>somem</b> às 18h (cada um fora da vista), com os jogadores a mais de 350 m do núcleo, ou com a pedreira fora de
    ///    Hostil; a âncora sai junto. Os corpos saem 90 s depois, fora da vista;
    ///  - <b>os dois mortos</b>: a invasão vai para o dia marcado + 2 (o <c>_diaDaInvasao</c> do D6b, a seção 8.1), um relatório
    ///    <see cref="FimDaInvasao.Adiada"/> e o aviso "Os olheiros do clã não voltaram. Eles vão demorar mais." Uma vez por
    ///    invasão: a invasão adiada não tem olheiros de novo.
    /// Só o anfitrião age (a rotina do D9b, InvasoesDoMundo.Carro.cs). Os olheiros não são salvos: voltam pela regra.
    /// </summary>
    public partial class InvasoesDoMundo
    {
        /// <summary>Um jogador a até isto do núcleo (m) para os olheiros virem; todos a mais disto, eles vão embora.</summary>
        const float OlheirosComJogadorA = 300f, OlheirosSaemComJogadorA = 350f;
        /// <summary>As horas dos olheiros (das 8h às 18h).</summary>
        const float HoraDosOlheirosDe = 8f, HoraDosOlheirosAte = 18f;
        /// <summary>A âncora de NavMesh dos olheiros (o lado, m) e quanto ela pode demorar (s).</summary>
        const float AncoraDosOlheiros = 40f, EsperaDaAncoraDosOlheiros = 45f;
        /// <summary>O aviso do recrutado (s depois de nascerem) e a distância dele aos olheiros (m).</summary>
        const float AvisoDosOlheirosDe = 30f, AvisoDosOlheirosAte = 90f, AvisoDosOlheirosA = 300f;
        /// <summary>Os corpos saem depois disto (s).</summary>
        const float CorposDosOlheirosPor = 90f;
        /// <summary>Tentativas de achar o lugar num dia.</summary>
        const int TentativasDosOlheiros = 4;
        /// <summary>A ação 146 (o F1): os olheiros ficam este tempo (s) sem olhar a hora nem o dia.</summary>
        const float OlheirosDoF1Por = 900f;

        GrupoDeSobreviventes _grupoDosOlheirosD9b;
        readonly object _ancoraDosOlheirosD9b = new object();
        readonly HashSet<Sobrevivente> _olheirosMortosD9b = new HashSet<Sobrevivente>();
        bool _olheirosAncoradosD9b, _olheirosForcadosD9b, _mortesDosOlheirosContadas;
        Vector3 _pontoDosOlheirosD9b, _nucleoDosOlheirosD9b;
        float _olheirosAncoradosEm, _olheirosNasceramEm, _avisoDosOlheirosEm = -1f, _olheirosForcadosAte = -1f;
        float _proximaTentativaDosOlheiros, _proximaConferenciaDosOlheiros, _corposDosOlheirosDesde = -1f;
        int _diaDosOlheirosD9b = -1, _olheirosVieramPara = int.MinValue, _olheirosAvisaramNoDia = int.MinValue;
        int _invasaoAdiadaPara = int.MinValue, _tentativasDosOlheirosD9b, _tentativasDosOlheirosPara = int.MinValue;
        int _olheirosANascer;
        System.Random _sorteioDosOlheirosD9b;
        string _estadoDosOlheirosD9b = "nenhum nesta partida";

        // a partida nova (ou o fim dela): quem ainda está no mundo sai, a âncora sai, tudo zera
        void ZerarOsOlheirosDoD9b(bool tirar)
        {
            if (tirar && _grupoDosOlheirosD9b != null)
                foreach (var s in _grupoDosOlheirosD9b.membros.ToArray()) TirarOlheiro(s);
            _grupoDosOlheirosD9b = null;
            if (_olheirosAncoradosD9b) NavMeshDoMundo.Soltar(_ancoraDosOlheirosD9b);
            _olheirosAncoradosD9b = false;
            _olheirosForcadosD9b = false;
            _mortesDosOlheirosContadas = false;
            _olheirosMortosD9b.Clear();
            _avisoDosOlheirosEm = -1f;
            _olheirosForcadosAte = -1f;
            _proximaTentativaDosOlheiros = 0f;
            _proximaConferenciaDosOlheiros = 0f;
            _corposDosOlheirosDesde = -1f;
            _diaDosOlheirosD9b = -1;
            _olheirosVieramPara = int.MinValue;
            _olheirosAvisaramNoDia = int.MinValue;
            _invasaoAdiadaPara = int.MinValue;
            _tentativasDosOlheirosD9b = 0;
            _tentativasDosOlheirosPara = int.MinValue;
            _olheirosANascer = 0;
            _estadoDosOlheirosD9b = "nenhum nesta partida";
        }

        // 5 vezes por segundo, no anfitrião (a rotina do D9b)
        void TiqueDosOlheiros(float agora)
        {
            if (_grupoDosOlheirosD9b != null)
            {
                CuidarDosOlheiros(agora);
                return;
            }
            if (_olheirosAncoradosD9b)
            {
                EsperarAAncoraDosOlheiros(agora);
                return;
            }
            if (agora < _proximaConferenciaDosOlheiros) return;
            _proximaConferenciaDosOlheiros = agora + 1f;
            ConferirSeOsOlheirosVem(agora);
        }

        // ------------------------------------------------------------------ quando vêm

        void ConferirSeOsOlheirosVem(float agora)
        {
            if (LakewoodNaCena.Instancia == null || !RegrasDaParteC.Ligada || !PedreiraHostilD9b()) return;
            int dia = DiaMarcadoD9b();
            if (dia < 0) return;
            float hora = CicloDoDia.Hora;
            if (RegrasDaParteB.Hoje != dia - 1 || hora < HoraDosOlheirosDe || hora >= HoraDosOlheirosAte) return;
            if (_olheirosVieramPara == dia || _invasaoAdiadaPara == dia) return;
            if (agora < _proximaTentativaDosOlheiros) return;
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n)) return;
            if (GrupoDeSobreviventes.PertoDeUmJogador(n.pos) > OlheirosComJogadorA) return;
            AncorarOsOlheiros(dia, n.pos, false);
        }

        // o lugar e a âncora (os olheiros nascem quando o NavMesh de lá ficar pronto). Devolve o aviso do F1
        string AncorarOsOlheiros(int dia, Vector3 nucleo, bool forcado)
        {
            if (_tentativasDosOlheirosPara != dia)
            {
                _tentativasDosOlheirosPara = dia;
                _tentativasDosOlheirosD9b = 0;
            }
            _tentativasDosOlheirosD9b++;
            if (!PontoDosOlheiros(nucleo, forcado, out var ponto, out string porque))
            {
                _proximaTentativaDosOlheiros = Time.time + 30f;
                string desistiu = "";
                if (!forcado && _tentativasDosOlheirosD9b >= TentativasDosOlheiros)
                {
                    _olheirosVieramPara = dia;
                    desistiu = " Sem olheiros para esta invasão.";
                }
                _estadoDosOlheirosD9b = $"sem lugar ({porque})";
                Debug.Log($"[Olheiros] Sem lugar a {RegrasDoLote2.OlheirosDe:0}–{RegrasDoLote2.OlheirosAte:0} m do núcleo: {porque} "
                          + $"(a tentativa {_tentativasDosOlheirosD9b}).{desistiu}");
                return $"Sem lugar para os olheiros: {porque}.";
            }
            NavMeshDoMundo.Ancorar(_ancoraDosOlheirosD9b, ponto, AncoraDosOlheiros);
            _olheirosAncoradosD9b = true;
            _olheirosForcadosD9b = forcado;
            _pontoDosOlheirosD9b = ponto;
            _nucleoDosOlheirosD9b = nucleo;
            _diaDosOlheirosD9b = dia;
            _olheirosAncoradosEm = Time.time;
            float d = NoPlanoD9b(ponto - nucleo);
            string rumo = RumoEmPalavrasD9b(nucleo, ponto);
            _estadoDosOlheirosD9b = $"vindo (a âncora a {d:0} m do núcleo, {rumo})";
            Debug.Log($"[Olheiros] A âncora a {d:0} m do núcleo, rumo {rumo} (a invasão do dia {dia}{(forcado ? ", pelo F1" : "")}).");
            return $"Os olheiros vêm a {d:0} m do núcleo, do {rumo}, quando o chão de lá ficar pronto.";
        }

        // um ponto a 110–130 m do núcleo, no rumo da pedreira (±40°), em terra, dentro do mapa e fora da vista. Pelo F1, sem
        // nenhum fora da vista, serve o primeiro em terra
        bool PontoDosOlheiros(Vector3 nucleo, bool forcado, out Vector3 ponto, out string porque)
        {
            ponto = default;
            porque = null;
            var mundo = MundoDoJogo.Pronto;
            if (mundo == null)
            {
                porque = "sem o mundo do jogo";
                return false;
            }
            var dir = PedreiraNoMundoD9b() - nucleo;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 1f ? dir.normalized : Vector3.forward;
            Vector3 reserva = default;
            bool temReserva = false;
            int agua = 0, fora = 0, vistos = 0;
            for (int t = 0; t < 12; t++)
            {
                float ang = Random.Range(-40f, 40f), dist = Random.Range(RegrasDoLote2.OlheirosDe, RegrasDoLote2.OlheirosAte);
                var p = nucleo + Quaternion.Euler(0f, ang, 0f) * dir * dist;
                if (!mundo.Dentro(p.x, p.z, 30f)) { fora++; continue; }
                if (mundo.FunduraDaAgua(p.x, p.z, out _) > 0.02f) { agua++; continue; }
                p.y = mundo.Altura(p.x, p.z);
                if (!Sobrevivente.NinguemVe(p + Vector3.up * 1.2f, PeruaNinguemVeA))
                {
                    vistos++;
                    if (!temReserva) { reserva = p; temReserva = true; }
                    continue;
                }
                ponto = p;
                return true;
            }
            if (forcado && temReserva)
            {
                ponto = reserva;
                return true;
            }
            porque = $"12 pontos: {agua} na água, {fora} fora do mapa, {vistos} à vista";
            return false;
        }

        void EsperarAAncoraDosOlheiros(float agora)
        {
            bool vale = _olheirosForcadosD9b || (RegrasDaParteC.Ligada && PedreiraHostilD9b() && DiaMarcadoD9b() == _diaDosOlheirosD9b);
            if (vale && NavMesh.SamplePosition(_pontoDosOlheirosD9b, out var hit, 4f, NavMesh.AllAreas))
            {
                bool ninguemVe = Sobrevivente.NinguemVe(hit.position + Vector3.up * 1.2f, PeruaNinguemVeA);
                if (ninguemVe || (_olheirosForcadosD9b && agora - _olheirosAncoradosEm > 10f))
                {
                    NascerOsOlheiros(hit.position, agora);
                    return;
                }
            }
            if (vale && agora - _olheirosAncoradosEm < EsperaDaAncoraDosOlheiros) return;
            NavMeshDoMundo.Soltar(_ancoraDosOlheirosD9b);
            _olheirosAncoradosD9b = false;
            _proximaTentativaDosOlheiros = agora + 30f;
            _estadoDosOlheirosD9b = vale ? "a âncora não ficou pronta (ou o lugar à vista): de novo em 30 s" : "desistiram (a regra mudou)";
            Debug.Log($"[Olheiros] {_estadoDosOlheirosD9b}.");
        }

        // ------------------------------------------------------------------ nascer (um por tique)

        void NascerOsOlheiros(Vector3 p, float agora)
        {
            int k = InvasaoDosOlheiros(_diaDosOlheirosD9b);
            _grupoDosOlheirosD9b = new GrupoDeSobreviventes
            {
                cidade = -1, quantos = 2, invasao = k, olheiros = true, segurarFogoAte = float.MaxValue,
            };
            _pontoDosOlheirosD9b = p;
            _olheirosNasceramEm = agora;
            _avisoDosOlheirosEm = agora + Random.Range(AvisoDosOlheirosDe, AvisoDosOlheirosAte);
            _olheirosVieramPara = _diaDosOlheirosD9b;
            _mortesDosOlheirosContadas = false;
            _olheirosMortosD9b.Clear();
            _corposDosOlheirosDesde = -1f;
            var m = MundoDoJogo.Pronto;
            _sorteioDosOlheirosD9b = new System.Random(unchecked((m != null ? m.SementeDaPartida : 0) ^ (_diaDosOlheirosD9b * 7177 + 31)));
            _olheirosANascer = 2;
            NascerUmOlheiro();
        }

        void NascerUmOlheiro()
        {
            var g = _grupoDosOlheirosD9b;
            var sdm = SobreviventesDoMundo.Instancia;
            if (g == null || sdm == null || sdm.prefab == null || _olheirosANascer <= 0)
            {
                _olheirosANascer = 0;
                return;
            }
            int i = 2 - _olheirosANascer;
            _olheirosANascer--;
            var olhar = _nucleoDosOlheirosD9b - _pontoDosOlheirosD9b;
            olhar.y = 0f;
            olhar = olhar.sqrMagnitude > 0.01f ? olhar.normalized : Vector3.forward;
            var lado = Vector3.Cross(Vector3.up, olhar);
            var q = _pontoDosOlheirosD9b + lado * (i == 0 ? -1.5f : 1.5f);
            q = NavMesh.SamplePosition(q, out var h, 2f, NavMesh.AllAreas) ? h.position : _pontoDosOlheirosD9b;
            var go = Instantiate(sdm.prefab, q, Quaternion.LookRotation(olhar, Vector3.up));
            var sob = go.GetComponent<Sobrevivente>();
            var no = go.GetComponent<NetworkObject>();
            if (sob == null || no == null)
            {
                Destroy(go);
                return;
            }
            var r = _sorteioDosOlheirosD9b ?? new System.Random();
            var arma = SobreviventesDoMundo.ArmaDoCivil(TipoDeArma.Rifle);
            sob.Preparar(new IdentidadeDoSobrevivente
            {
                semente = r.Next(1, int.MaxValue), arma = arma, roupa = (byte)(r.Next(2) == 0 ? 0 : 3),
                grupo = (ushort)(GruposDaParteC.Invasores + g.invasao), papel = PapelDoSobrevivente.Busca, indice = (byte)i,
                branca = Item.Nada,
            });
            sob.grupo = g;
            SobreviventesDoMundo.Encher(sob, arma);
            no.Spawn(true);
            if (sob.agente != null && sob.agente.isOnNavMesh) sob.agente.Warp(q);
            g.membros.Add(sob);
            if (_olheirosANascer > 0) return;
            float d = NoPlanoD9b(_pontoDosOlheirosD9b - _nucleoDosOlheirosD9b);
            string rumo = RumoEmPalavrasD9b(_nucleoDosOlheirosD9b, _pontoDosOlheirosD9b);
            _estadoDosOlheirosD9b = $"{g.membros.Count} a {d:0} m do núcleo, {rumo} (a invasão do dia {_diaDosOlheirosD9b})";
            Debug.Log($"[Olheiros] {g.membros.Count} a {d:0} m do núcleo, rumo {rumo} (a invasão do dia {_diaDosOlheirosD9b}; o grupo {g.invasao}).");
        }

        // ------------------------------------------------------------------ enquanto estão lá

        void CuidarDosOlheiros(float agora)
        {
            var g = _grupoDosOlheirosD9b;
            if (_olheirosANascer > 0) NascerUmOlheiro();
            g.Pensar();
            int vivos = 0, noMundo = 0;
            foreach (var s in g.membros)
            {
                if (s == null || !s.IsSpawned) continue;
                noMundo++;
                if (s.Morto) _olheirosMortosD9b.Add(s);
                else vivos++;
            }
            if (!_mortesDosOlheirosContadas && _olheirosMortosD9b.Count >= 2)
            {
                _mortesDosOlheirosContadas = true;
                AdiarPelosOlheiros();
            }
            if (vivos > 0 && _avisoDosOlheirosEm > 0f && agora >= _avisoDosOlheirosEm && _olheirosAvisaramNoDia != RegrasDaParteB.Hoje)
                AvisarDosOlheiros(agora);
            if (vivos > 0)
            {
                string porque = PorQueOsOlheirosSaem();
                if (porque != null) TirarOsVivos(g, porque);
                return;
            }
            if (_olheirosANascer > 0) return;
            // ninguém vivo: os corpos saem 90 s depois, fora da vista; sem ninguém no mundo, acabou
            if (_corposDosOlheirosDesde < 0f) _corposDosOlheirosDesde = agora;
            if (noMundo > 0 && agora - _corposDosOlheirosDesde >= CorposDosOlheirosPor)
                foreach (var s in g.membros.ToArray())
                    if (s != null && s.IsSpawned && Sobrevivente.NinguemVe(s.transform.position + Vector3.up, PeruaNinguemVeA)) TirarOlheiro(s);
            if (noMundo == 0) FecharOsOlheiros();
        }

        string PorQueOsOlheirosSaem()
        {
            if (!_olheirosForcadosD9b || Time.time > _olheirosForcadosAte)
            {
                if (!RegrasDaParteC.Ligada) return "a Parte C desligada";
                if (!PedreiraHostilD9b()) return "a pedreira não está hostil";
                float hora = CicloDoDia.Hora;
                if (RegrasDaParteB.Hoje != _diaDosOlheirosD9b - 1 || hora < HoraDosOlheirosDe || hora >= HoraDosOlheirosAte) return "18h";
                if (DiaMarcadoD9b() != _diaDosOlheirosD9b) return "a invasão mudou de dia";
            }
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n)) return "o núcleo saiu";
            if (GrupoDeSobreviventes.PertoDeUmJogador(n.pos) > OlheirosSaemComJogadorA) return $"os jogadores a mais de {OlheirosSaemComJogadorA:0} m";
            return null;
        }

        // os vivos saem, cada um fora da vista (o que está à vista fica para o próximo tique)
        void TirarOsVivos(GrupoDeSobreviventes g, string porque)
        {
            int ficaram = 0, sairam = 0;
            foreach (var s in g.membros.ToArray())
            {
                if (s == null || !s.IsSpawned || s.Morto) continue;
                if (!Sobrevivente.NinguemVe(s.transform.position + Vector3.up * 1.2f, PeruaNinguemVeA)) { ficaram++; continue; }
                TirarOlheiro(s);
                sairam++;
            }
            if (sairam > 0 && ficaram == 0) Debug.Log($"[Olheiros] Foram embora ({porque}).");
        }

        static void TirarOlheiro(Sobrevivente s)
        {
            if (s == null) return;
            var no = s.NetworkObject;
            if (no != null && no.IsSpawned) no.Despawn(true);
        }

        void FecharOsOlheiros()
        {
            if (_olheirosAncoradosD9b) NavMeshDoMundo.Soltar(_ancoraDosOlheirosD9b);
            _olheirosAncoradosD9b = false;
            _grupoDosOlheirosD9b = null;
            _olheirosANascer = 0;
            _avisoDosOlheirosEm = -1f;
            _estadoDosOlheirosD9b = _mortesDosOlheirosContadas ? "mortos (a invasão adiada)" : "foram embora";
        }

        // o recrutado do refúgio mais perto deles avisa pela legenda (uma vez por dia; sem ninguém perto, de novo em 10 s)
        void AvisarDosOlheiros(float agora)
        {
            var centro = _grupoDosOlheirosD9b.Centro;
            Sobrevivente quem = null;
            float menor = AvisoDosOlheirosA;
            foreach (var s in Sobrevivente.Todos)
            {
                if (s == null || !s.IsSpawned || s.Morto || s.ficha < 0) continue;
                float d = Vector3.Distance(s.transform.position, centro);
                if (d < menor) { menor = d; quem = s; }
            }
            if (quem == null)
            {
                _avisoDosOlheirosEm = agora + 10f;
                return;
            }
            _olheirosAvisaramNoDia = RegrasDaParteB.Hoje;
            _avisoDosOlheirosEm = -1f;
            string texto = $"Tem gente olhando a gente lá do {RumoEmPalavrasD9b(_nucleoDosOlheirosD9b, centro)}.";
            var ml = MundoDeLakewood.Instancia;
            if (ml != null && ml.IsSpawned) ml.LegendaRpc("Guarda", texto, 4f);
            Debug.Log($"[Olheiros] O recrutado da ficha {quem.FichaNaRede} avisou, a {menor:0} m deles: \"{texto}\"");
        }

        // os dois mortos: a invasão vai para + 2 dias (uma vez por invasão), o relatório "Adiada" e o aviso
        void AdiarPelosOlheiros()
        {
            int antes = _diaDaInvasao;   // (o dia marcado do D6b, a seção 8.1 do projeto)
            if (antes < 0)
            {
                Debug.Log("[Olheiros] Mortos, mas não há invasão marcada: nada a adiar.");
                return;
            }
            if (_invasaoAdiadaPara == antes)
            {
                Debug.Log($"[Olheiros] Mortos, mas a invasão do dia {antes} já foi adiada uma vez.");
                return;
            }
            int novo = antes + RegrasDoLote2.AdiaComOlheiros;
            _diaDaInvasao = novo;
            _invasaoAdiadaPara = novo;
            var r = new RelatorioDaInvasao
            {
                dia = (ushort)Mathf.Clamp(RegrasDaParteB.Hoje, 0, ushort.MaxValue), hora = (byte)Mathf.Clamp(Mathf.FloorToInt(CicloDoDia.Hora), 0, 23),
                como = (byte)ComoFoiAInvasao.APe, fim = (byte)FimDaInvasao.Adiada, invasores = 2, mortosDeles = 2,
            };
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm != null) sdm.NovoRelatorio(r);
            RefugioDoMundo.AvisarTodos("Os olheiros do clã não voltaram. Eles vão demorar mais.");
            Debug.Log($"[Olheiros] Mortos: a invasão foi para o dia {novo} (era o dia {antes}).");
        }

        // ------------------------------------------------------------------ o F1 (a ação 146)

        /// <summary>Anfitrião (a ação 146): os olheiros agora, sem olhar a hora nem o dia (ficam 15 min). Devolve o aviso.</summary>
        internal string OlheirosAgora()
        {
            if (LakewoodNaCena.Instancia == null) return "Fora do Lakewood.";
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n)) return "Sem o núcleo do refúgio.";
            if (_grupoDosOlheirosD9b != null) return $"Os olheiros já estão lá ({_estadoDosOlheirosD9b}).";
            if (_olheirosAncoradosD9b) return "Os olheiros já estão vindo (esperando o chão da âncora).";
            int dia = DiaMarcadoD9b();
            string extra = "";
            if (dia < 0)
            {
                dia = RegrasDaParteB.Hoje + 1;
                extra = " Sem invasão marcada: matar os dois não adia nada.";
            }
            _olheirosForcadosAte = Time.time + OlheirosDoF1Por;
            _proximaTentativaDosOlheiros = 0f;
            return AncorarOsOlheiros(dia, n.pos, true) + extra;
        }

        /// <summary>A linha dos olheiros no F1 (só no anfitrião).</summary>
        internal string ResumoDosOlheiros()
        {
            int dia = DiaMarcadoD9b();
            string marcada = dia < 0 ? "sem invasão marcada" : $"a invasão no dia {dia} (os olheiros no dia {dia - 1}, das 8h às 18h)";
            string adiada = _invasaoAdiadaPara != int.MinValue ? $"; adiada pelos olheiros para o dia {_invasaoAdiadaPara}" : "";
            return $"Olheiros: {_estadoDosOlheirosD9b}; {marcada}{adiada}";
        }

        // ------------------------------------------------------------------ as contas

        // o dia marcado da próxima invasão (o getter do D6b; -1 sem ele ou sem invasão)
        static int DiaMarcadoD9b() => GanchosDoLote2.DiaDaInvasao != null ? GanchosDoLote2.DiaDaInvasao() : -1;

        static bool PedreiraHostilD9b()
        {
            int i = SobreviventesDoMundo.IndiceDoLugar(LugaresDaParteC.NomeDaPedreira);
            return i >= 0 && SobreviventesDoMundo.EstadoDe(i) == EstadoDoLugar.Hostil;
        }

        // o centro da pedreira no mundo (pelo registro; sem ele, o do projeto: (11373; 8167) no mapa)
        static Vector3 PedreiraNoMundoD9b()
        {
            var noMapa = new Vector2(11373f, 8167f);
            int i = SobreviventesDoMundo.IndiceDoLugar(LugaresDaParteC.NomeDaPedreira);
            var reg = SobreviventesDoMundo.RegistroDosLugares;
            if (i >= 0 && reg != null && i < reg.Count && reg[i] != null) noMapa = reg[i].Centro;
            var w = OrigemDeLakewood.NoMundo(noMapa);
            return new Vector3(w.x, 0f, w.y);
        }

        // o número do grupo dos olheiros: 900–998, pelo dia da invasão (o D6b numera as invasões de 0; o F1 usa o 999)
        static int InvasaoDosOlheiros(int dia) => 900 + ((dia % 99) + 99) % 99;

        // o rumo de 'de' para 'para' em palavras (+z é o norte no Lakewood)
        static string RumoEmPalavrasD9b(Vector3 de, Vector3 para)
        {
            var d = para - de;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.z)) return d.x > 0f ? "leste" : "oeste";
            return d.z > 0f ? "norte" : "sul";
        }
    }
}
