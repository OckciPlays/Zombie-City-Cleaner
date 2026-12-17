using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o módulo C2a) A marca "do lugar" e o preso.
    /// <list type="bullet">
    /// <item>"Do lugar": o zumbi é de uma vaga de um lugar da Parte C (uma fazenda, o lugar de teste). O ZombieManager.Lugares
    /// cuida dele: o Recolher não o leva, ele volta à vaga quando o lugar se guarda, e a morte marca a vaga (o troféu só na
    /// primeira morte dela).</item>
    /// <item>O preso (o espantalho no poste, o rastejante embaixo do trator, o amarrado do teste): o agente desligado o tempo
    /// todo, parado no ponto exato. Ele só vira a cabeça (o corpo, a 25°/s; o espantalho no máximo ±35° do poste) para quem ele
    /// vê a 10 m, e solta com um gatilho: a distância (6 m visto, 3 m sem ver), um barulho forte a até 30 m, qualquer dano ou o
    /// roteiro (PresoAte). Solto, ele acha o NavMesh perto do ponto e persegue o mais perto.</item>
    /// </list>
    /// Na rede: o cliente vê o Parado e o giro, pelo que já existe (a pose do espantalho é do C3, pela posição).
    /// </summary>
    public partial class Zumbi
    {
        /// <summary>O índice do lugar no registro (-1: nenhum).</summary>
        public short DoLugar { get; internal set; } = -1;
        /// <summary>A vaga dele no lugar, 0..63 (o bit nos mortos; -1: nenhuma).</summary>
        public sbyte VagaNoLugar { get; internal set; } = -1;
        /// <summary>Preso: o agente desligado, parado no ponto, até um gatilho.</summary>
        public bool Preso { get; internal set; }
        /// <summary>
        /// (16/12/2026, o conserto do Play, D2 da arena) Preso na jaula da arena (a vaga OndeDaVaga.Jaula): a distância só solta com um
        /// jogador, não com o gladiador nem a gente do clã passando (a jaula 2 fica a 6–7 m da 1: os presos soltavam na Chamando).
        /// </summary>
        internal bool NaJaula;
        /// <summary>0 nada, 1 espantalho, 2 amarrado (o teste), 3 rastejante.</summary>
        internal byte ModoPreso;
        /// <summary>-1: até um gatilho; senão, o Time.time em que ele solta (o roteiro).</summary>
        internal float PresoAte = -1f;
        /// <summary>O giro (graus) de quem está preso: o espantalho só gira ±35° em volta dele.</summary>
        internal float GiroDoPoste;
        /// <summary>0 no lote 1 (o gancho da armadura, <see cref="ArmaduraDoLugar"/>).</summary>
        internal byte Armadura;
        /// <summary>A vaga dele já morreu antes (o lugar se esqueceu e ele voltou): sem troféu no corpo.</summary>
        internal bool SemTrofeu;

        public const byte SemPrender = 0, Espantalho = 1, Amarrado = 2, Rastejante = 3;

        // o preso: o ponto onde ele ficou, o olhar (para quem ele vê) e o soltar que espera o NavMesh
        Vector3 _pontoDoPreso;
        bool _presoOlha;
        Vector3 _presoOlhaPara;
        float _soltarPedidoEm = -1f, _tentarSoltarEm = -1f;
        string _motivoDeSoltar;

        const float GiroDoPresoPorSegundo = 25f, GiroMaximoDoEspantalho = 35f;
        const float PresoVeAte = 10f, PresoSoltaVendo = 6f, PresoSoltaSemVer = 3f;
        const float BarulhoQueSolta = 20f, BarulhoSoltaAte = 30f;
        const float ProcurarChaoA = 2.5f, ProcurarChaoMaisLonge = 4f, AlturaQueAceita = 1.5f, EsperaPeloNavMesh = 5f;

        /// <summary>A armadura dos chefes dos lugares (sem corpo no lote 1: o partial some na compilação).</summary>
        partial void ArmaduraDoLugar(RegiaoDoCorpo regiao, ref float dano);

        // no Zerar (o pool): a marca e o preso saem
        void ZerarDoLugar()
        {
            DoLugar = -1;
            VagaNoLugar = -1;
            NaJaula = false;
            Preso = false;
            ModoPreso = SemPrender;
            PresoAte = -1f;
            GiroDoPoste = 0f;
            Armadura = 0;
            SemTrofeu = false;
            _presoOlha = false;
            _soltarPedidoEm = _tentarSoltarEm = -1f;
            _motivoDeSoltar = null;
            ZerarACorrente();   // (15/12/2026, a Parte C, lote 3: o F12; Zumbi.Acorrentado.cs)
        }

        /// <summary>
        /// Só no anfitrião, logo depois do Nascer: o zumbi fica preso no ponto exato (sem o SamplePosition), com o giro dado e
        /// o agente desligado. O rastejante perde a perna esquerda inteira e fica no chão (o rastejar), sem tentar levantar.
        /// </summary>
        internal void Prender(byte modo, Vector3 ponto, float giro, float ate = -1f)
        {
            if (Copia || Morto) return;
            if (agente.enabled)
            {
                if (agente.isOnNavMesh) agente.ResetPath();
                agente.enabled = false;
            }
            transform.SetPositionAndRotation(ponto, Quaternion.Euler(0f, giro, 0f));
            _pontoDoPreso = ponto;
            Preso = true;
            ModoPreso = modo;
            GiroDoPoste = giro;
            PresoAte = ate;
            _alvo = null;
            _girando = false;
            _presoOlha = false;
            _soltarPedidoEm = _tentarSoltarEm = -1f;
            _motivoDeSoltar = null;
            Atual = Estado.Parado;
            Velocidade = 0f;
            if (modo == Rastejante)
            {
                // sem a perna esquerda (o quadril; Membros.cs), sem efeito (nada voa nem jorra), e já rastejando
                MudarCortes(Membros.ComEstado(Cortes, Membros.PernaE, 2), false, Vector3.zero);
                MudarFase(Fase.Rastejando, 999f);
            }
        }

        /// <summary>Uma decisão do preso (no lugar do Pensar): o olhar e os gatilhos. Nunca mexe no agente.</summary>
        internal void PensarPreso(float agora)
        {
            if (Morto || !Preso) return;
            if (ModoPreso == Rastejante && FaseDoEquilibrio == Fase.Rastejando) _faseAte = agora + 999f;   // preso, não tenta levantar
            // o soltar que esperava o NavMesh (a âncora ainda montando)
            if (_tentarSoltarEm >= 0f && agora >= _tentarSoltarEm)
            {
                SoltarSePreso(_motivoDeSoltar ?? "roteiro");
                if (!Preso) return;
            }
            if (PresoAte >= 0f && agora >= PresoAte)
            {
                SoltarSePreso("roteiro");
                if (!Preso) return;
            }
            // (15/12/2026, a Parte C, lote 3: o F12) o acorrentado: o círculo da corrente e os golpes do chefe (Zumbi.Acorrentado.cs)
            if (ModoPreso == Acorrentado)
            {
                PensarAcorrentado(agora);
                return;
            }
            Vector3 olho = transform.position + Vector3.up * (ModoPreso == Rastejante ? 0.4f : AlturaDoOlho);
            float melhor = float.MaxValue;
            int quem = -1;
            for (int i = 0; i < _m.QuantosAlvos; i++)
            {
                ref readonly var p = ref _m.AlvoNo(i);
                if (NaJaula && p.jogador == null) continue;   // (16/12/2026, o conserto do Play, D2 da arena)
                if (BunkerRede.Isolado(p.peito, olho)) continue;
                if (ZombieManager.ZonasSeguras.Count > 0 && ZombieManager.NaZonaSegura(p.pes)) continue;   // (a zona segura e o recorte dela)
                float d = Vector3.Distance(p.pes, transform.position);
                if (d <= PresoSoltaSemVer)
                {
                    SoltarSePreso("distância");
                    return;
                }
                if (d > PresoVeAte || p.escondido) continue;   // (agachado no milho, só o contato o denuncia)
                if (!_m.Enxerga(olho, p.peito)) continue;
                if (d <= PresoSoltaVendo)
                {
                    SoltarSePreso("distância");
                    return;
                }
                if (d < melhor)
                {
                    melhor = d;
                    quem = i;
                }
            }
            _presoOlha = quem >= 0 && ModoPreso != Rastejante;
            if (_presoOlha) _presoOlhaPara = _m.AlvoNo(quem).pes;
        }

        // a cada quadro (QuadroNoServidor, no lugar do giro de sempre): o corpo do preso vira devagar para quem ele vê
        void GirarOPreso(float dt)
        {
            // (15/12/2026, a Parte C, lote 3: o F12) o acorrentado anda na corrente pelo transform (Zumbi.Acorrentado.cs)
            if (ModoPreso == Acorrentado)
            {
                AndarAcorrentado(dt);
                return;
            }
            if (!_presoOlha) return;
            Vector3 dir = _presoOlhaPara - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            float alvo = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            if (ModoPreso == Espantalho)
                alvo = GiroDoPoste + Mathf.Clamp(Mathf.DeltaAngle(GiroDoPoste, alvo), -GiroMaximoDoEspantalho, GiroMaximoDoEspantalho);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, alvo, 0f), GiroDoPresoPorSegundo * dt);
        }

        /// <summary>Um barulho (ZombieManager.Barulho): o forte (raio ≥ 20 m) a até 30 m solta o preso.</summary>
        internal void OuvirOPreso(Vector3 ponto, float raio)
        {
            if (!Preso || Morto || raio < BarulhoQueSolta) return;
            if (ModoPreso == Acorrentado) return;   // (15/12/2026, a Parte C, lote 3: o F12) o acorrentado não ouve: só a corrente o solta
            if (NaJaula) return;   // (16/12/2026, o conserto do Play, D2 da arena) o preso da jaula da arena só sai na Luta (o tiro de um NPC na Chamando soltava os 6)
            if ((ponto - transform.position).sqrMagnitude <= BarulhoSoltaAte * BarulhoSoltaAte) SoltarSePreso("barulho");
        }

        /// <summary>
        /// Solta o preso (nada se ele não está preso): acha o NavMesh perto do ponto (a 2,5 m, e a 4 m; o ponto a mais de 1,5 m
        /// de altura do pé é recusado), liga o agente e persegue o mais perto. Sem NavMesh perto (a âncora ainda montando),
        /// tenta de novo a cada 1 s; depois de 5 s, solta sem o agente (o nível dele o liga quando o NavMesh vier).
        /// </summary>
        internal void SoltarSePreso(string porque)
        {
            if (!Preso || Morto || Copia || _m == null) return;
            // (15/12/2026, a Parte C, lote 3: o F12) só a corrente solta o acorrentado (o dano e o barulho, não)
            if (ModoPreso == Acorrentado && porque != SoltaACorrente && _motivoDeSoltar != SoltaACorrente) return;
            float agora = Time.time;
            if (_soltarPedidoEm < 0f)
            {
                _soltarPedidoEm = agora;
                _motivoDeSoltar = porque;
            }
            Vector3 antes = transform.position;
            bool comAgente = NivelAtual != Nivel.Longe;   // (o de longe não tem agente: o MudarNivelNoServidor liga quando ele chegar perto)
            Vector3 ponto = antes;
            bool achou = comAgente && AcharChaoParaSoltar(antes, out ponto);
            if (comAgente && !achou && agora - _soltarPedidoEm < EsperaPeloNavMesh)
            {
                _tentarSoltarEm = agora + 1f;
                return;
            }
            string motivo = _motivoDeSoltar ?? porque;
            byte modo = ModoPreso;
            Preso = false;
            ModoPreso = SemPrender;
            PresoAte = -1f;
            _presoOlha = false;
            _soltarPedidoEm = _tentarSoltarEm = -1f;
            _motivoDeSoltar = null;
            if (achou)
            {
                // (11/12/2026, a revisão do C2: o molde do MudarNivelNoServidor; ligado ainda no furo do poste, a até 4 m do
                // NavMesh, o agente podia não se criar: "Failed to create agent because it is not close enough to the NavMesh")
                transform.position = ponto;
                agente.enabled = true;
                if (agente.isOnNavMesh) agente.Warp(ponto);
                agente.obstacleAvoidanceType = NivelAtual == Nivel.Perto ? ObstacleAvoidanceType.MedQualityObstacleAvoidance : ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            }
            if (modo == Rastejante && FaseDoEquilibrio == Fase.Rastejando)
            {
                var a = _m.ajustes;
                _faseAte = agora + Random.Range(a.rastejandoAteTentar.x, a.rastejandoAteTentar.y);   // volta ao relógio de sempre
            }
            if (modo == Espantalho)
            {
                // o puxão para fora do poste, com o golpe do Oco (o som e a animação que já existem)
                Golpes++;
                MostrarGolpe();
            }
            float andou = Vector3.Distance(_pontoDoPreso, achou ? ponto : antes);
            string lugar = ZumbisDoLugarC.NomeDoLugar(DoLugar);
            Debug.Log($"[Zumbis do lugar] O preso {VagaNoLugar} do lugar {lugar} soltou: {motivo} (andou {andou:0.0} m do ponto{(achou || !comAgente ? "" : "; sem o NavMesh perto")}).");
            if (comAgente && !achou)
            {
                // 5 s sem o NavMesh: solto como um zumbi de longe (sem agente); a varredura dos níveis o traz de volta e liga o
                // agente pelo caminho de sempre (o MudarNivelNoServidor), quando o NavMesh vier
                AplicarNivel(Nivel.Longe);
                Atual = Estado.Parado;
                return;
            }
            // atrás do mais perto (o jogador ou o sobrevivente)
            var maisPerto = AlvoMaisPerto(out float d);
            _engajadoAte = agora + 5f;
            if (maisPerto != null && d < 60f) ComecarPerseguicao(maisPerto, agora);
            else Pausar(agora);
        }

        // o ponto do NavMesh mais perto do pé, na altura dele (a lição do NaAlturaDoNavMesh da Parte B)
        static bool AcharChaoParaSoltar(Vector3 pe, out Vector3 ponto)
        {
            if (NavMesh.SamplePosition(pe, out var hit, ProcurarChaoA, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - pe.y) <= AlturaQueAceita)
            {
                ponto = hit.position;
                return true;
            }
            if (NavMesh.SamplePosition(pe, out hit, ProcurarChaoMaisLonge, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - pe.y) <= AlturaQueAceita)
            {
                ponto = hit.position;
                return true;
            }
            ponto = pe;
            return false;
        }

        /// <summary>O F1 (a ação 23): anda (vagando, com a percepção de sempre) até o ponto. Falso fora do NavMesh.</summary>
        internal bool AndarDeTeste(Vector3 ponto)
        {
            if (Copia || Morto || Preso || Petrificado || !NoNavMesh || _m == null) return false;
            if (!NavMesh.SamplePosition(ponto, out var hit, 3f, NavMesh.AllAreas)) return false;
            _alvo = null;
            _casa = hit.position;
            Ir(hit.position, _m.ajustes.velocidadeVagando * FatorAndando, 0.5f);
            Atual = Estado.Vagando;
            return true;
        }

        IAlvoDeZumbi AlvoMaisPerto(out float distancia)
        {
            distancia = float.MaxValue;
            IAlvoDeZumbi melhor = null;
            for (int i = 0; i < _m.QuantosAlvos; i++)
            {
                ref readonly var p = ref _m.AlvoNo(i);
                if (p.quem == null || !p.quem.AlvoValido) continue;
                float d = Vector3.Distance(p.pes, transform.position);
                if (d < distancia)
                {
                    distancia = d;
                    melhor = p.quem;
                }
            }
            return melhor;
        }
    }
}
