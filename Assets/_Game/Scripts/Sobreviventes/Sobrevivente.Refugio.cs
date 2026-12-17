using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O recrutado no refúgio (10/12/2026, a Parte B do Docs/32: a etapa 8, o M8). No anfitrião, o RefugioDoMundo põe a
    /// ficha (o id) e o grupo do refúgio; o Pensar (Sobrevivente.Cabeca.cs) chama, nesta ordem: o zumbi perto, o invasor
    /// (um NPC de grupo hostil visto a até 30 m; 60 m na torre) e o trabalho na base:
    ///  - dormindo (22 h às 6 h; o guarda, 10 h às 18 h): a cama da hora (o RefugioDoMundo distribui), senão o chão a 3 m do
    ///    núcleo;
    ///  - o guarda acordado: a torre (sobe por teleporte, sem ninguém ver, e vigia de lá sem o agente), senão o portão de toras
    ///    (2,5 m para dentro, olhando para fora), senão a borda da área;
    ///  - os outros: um lugar no anel de 4 a 7 m do núcleo (sentado; comendo das 12 h às 13 h), e quem sai para trabalhar
    ///    conserta perto da bancada, se houver.
    /// Em qualquer máquina, o FichaNaRede (o id, pelo grupo da identidade) liga o corpo à ficha da rede (a conversa, o F1).
    /// </summary>
    public partial class Sobrevivente
    {
        /// <summary>No anfitrião: o id da ficha do recrutado (-1: não é do refúgio).</summary>
        internal int ficha = -1;
        bool DoRefugio => ficha >= 0;

        /// <summary>O id da ficha (em qualquer máquina: o grupo da identidade é 6000 + o id). 0: não é recrutado.</summary>
        public ushort FichaNaRede
        {
            get
            {
                if (DoRefugio) return (ushort)ficha;
                int g = Identidade.Value.grupo;
                return g >= GrupoDosRecrutados && g < GrupoDosRecrutados + 1000 ? (ushort)(g - GrupoDosRecrutados) : (ushort)0;
            }
        }

        /// <summary>No anfitrião: a ficha é Guarda (o RefugioDoMundo escreve a cada segundo).</summary>
        internal bool EhGuarda;
        /// <summary>No anfitrião: está em cima da plataforma da torre (o agente desligado).</summary>
        internal bool NaTorre;

        float _proximaOlhadaDoGuarda, _proximoSouEu, _proximoPostoNaBase, _proximaDescida;
        Sobrevivente _ultimoInvasor;
        // o posto de agora (refeito a cada 2 s): a torre (o guarda), o portão ou o lugar no anel
        bool _temTorre;
        Construcao _torre;
        Vector3 _postoNaBase;
        float _giroNaBase;
        AtividadeDoNpc _atividadeNaBase;
        static readonly List<Construcao> _doRefugio = new List<Construcao>();

        /// <summary>No anfitrião: há perigo por perto (um zumbi atrás dele, um invasor visto ou o grupo em combate).</summary>
        internal bool EmPerigo => (_zumbi != null && !_zumbi.Morto) || (_ultimoInvasor != null && !_ultimoInvasor.Morto)
                                  || (grupo != null && grupo.estado == EstadoDoGrupo.Combate);

        /// <summary>No anfitrião: o "Sou eu!" pode sair agora (no máximo uma vez a cada 3 s).</summary>
        internal bool SouEuAgora()
        {
            if (Time.time < _proximoSouEu) return false;
            _proximoSouEu = Time.time + 3f;
            return true;
        }

        // ------------------------------------------------------------------ o trabalho na base (anfitrião, do Pensar)

        void TrabalharNaBase(float agora)
        {
            if (_mirando.Value) _mirando.Value = false;
            var r = RefugioDoMundo.Instancia;
            if (r == null || !r.Ficha(ficha, out var f) || f.estado != (byte)EstadoDoRecrutado.NaBase
                || !ConstrucoesNoMundo.NucleoDoRefugio(out var n))
            {
                // (a ficha saiu da base: o RefugioDoMundo tira o corpo quando ninguém vê)
                Parar();
                return;
            }
            var trabalho = (TrabalhoDoRecrutado)f.trabalho;
            EhGuarda = trabalho == TrabalhoDoRecrutado.Guarda;
            if (NaTorre)
            {
                // a torre num barranco (ou o NavMesh da âncora pegou a plataforma): o LigarOAgente achou NavMesh em cima; enquanto
                // ele vigia de lá, o agente fica desligado. Se ele já saiu de cima (lutando, pelo NavMesh), não está mais na torre
                bool emCima = _temTorre && (ConstrucoesNoMundo.PlataformaDaTorre(_torre).position - transform.position).sqrMagnitude < 1.5f * 1.5f;
                if (emCima && EhGuarda && !RefugioDoMundo.DormeAgora(trabalho, CicloDoDia.Hora))
                {
                    if (agente.isOnNavMesh) agente.ResetPath();
                    agente.enabled = false;
                    return;
                }
                if (emCima)
                {
                    // a hora de descer com o agente ligado lá em cima (a plataforma pode não ter caminho até o chão): pelo Warp ao pé
                    // da escada, sem ninguém ver; senão, espera lá em cima
                    var pe = ConstrucoesNoMundo.PeDaEscadaDaTorre(_torre).position;
                    if (!NinguemVe(pe + Vector3.up * 1.2f, 20f) || !agente.Warp(pe))
                    {
                        Parar();
                        return;
                    }
                    Debug.Log($"[Recrutados] {Nome} desceu da torre de vigia (ficha {ficha}).");
                }
                NaTorre = false;
                _temTorre = false;
                _proximoPostoNaBase = 0f;
            }
            if (RefugioDoMundo.DormeAgora(trabalho, CicloDoDia.Hora))
            {
                Dormir(r, n);
                return;
            }
            if (agora >= _proximoPostoNaBase)
            {
                _proximoPostoNaBase = agora + 2f;
                EscolherOPosto(n, trabalho);
            }
            if (EhGuarda && _temTorre)
            {
                SubirNaTorre();
                return;
            }
            FicarNoPostoDaBase(_postoNaBase, _giroNaBase, _atividadeNaBase, 0.8f);
        }

        // a cama da hora, ou o chão a 3 m do núcleo
        void Dormir(RefugioDoMundo r, Construcao nucleo)
        {
            if (r.CamaDoMorador(ficha, out var cama))
            {
                FicarNoPostoDaBase(cama.pos, cama.giro, AtividadeDoNpc.Dormindo, 1.2f);
                return;
            }
            var dir = Quaternion.Euler(0f, ficha * 137.5f + 60f, 0f) * Vector3.forward;
            FicarNoPostoDaBase(nucleo.pos + dir * 3f, Quaternion.LookRotation(-dir).eulerAngles.y, AtividadeDoNpc.Dormindo, 0.8f);
        }

        // anda até o ponto e, lá (ou no fim do caminho, perto), para, vira e faz a atividade
        void FicarNoPostoDaBase(Vector3 ponto, float giro, AtividadeDoNpc atividade, float chegada)
        {
            var d = ponto - transform.position;
            d.y = 0f;
            bool chegou = d.sqrMagnitude <= chegada * chegada;
            // (a cama e a bancada podem ficar fora do NavMesh: o fim do caminho perto dela também vale)
            if (!chegou && agente.isOnNavMesh && !agente.pathPending && agente.hasPath && agente.remainingDistance <= agente.stoppingDistance + 0.2f
                && d.sqrMagnitude <= 2.5f * 2.5f) chegou = true;
            if (!chegou)
            {
                Ir(ponto, 1.4f, 0.3f);
                return;
            }
            Parar();
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, giro, 0f), 180f * Time.deltaTime);
            _querAtividade = atividade;
        }

        // o posto de agora: o guarda na torre, no portão ou na borda; os outros no anel (ou na bancada)
        void EscolherOPosto(Construcao nucleo, TrabalhoDoRecrutado trabalho)
        {
            _temTorre = false;
            float hora = CicloDoDia.Hora;
            if (trabalho == TrabalhoDoRecrutado.Guarda)
            {
                ConstrucoesNoMundo.DoRefugio(Item.TorreDeVigia, _doRefugio);
                if (_doRefugio.Count > 0)
                {
                    _torre = _doRefugio[ficha % _doRefugio.Count];
                    _temTorre = true;
                    _doRefugio.Clear();
                    return;
                }
                ConstrucoesNoMundo.DoRefugio(Item.PortaoDeToras, _doRefugio);
                float menor = float.MaxValue;
                bool achou = false;
                foreach (var g in _doRefugio)
                {
                    var paraDentro = nucleo.pos - g.pos;
                    paraDentro.y = 0f;
                    float dist = (g.pos - transform.position).sqrMagnitude;
                    if (paraDentro.sqrMagnitude < 0.01f || dist >= menor) continue;
                    menor = dist;
                    achou = true;
                    paraDentro.Normalize();
                    // (dois guardas no mesmo portão: um ao lado do outro)
                    var lado = Vector3.Cross(Vector3.up, paraDentro) * ((ficha % 3) - 1) * 1.2f;
                    _postoNaBase = g.pos + paraDentro * 2.5f + lado;
                    _giroNaBase = Quaternion.LookRotation(-paraDentro).eulerAngles.y;
                }
                _doRefugio.Clear();
                _atividadeNaBase = AtividadeDoNpc.Nada;   // (de pé com a arma, olhando para fora)
                if (!achou)
                {
                    var paraFora = Quaternion.Euler(0f, ficha * 137.5f, 0f) * Vector3.forward;
                    _giroNaBase = Quaternion.LookRotation(paraFora).eulerAngles.y;
                    _postoNaBase = PostoNaBorda(nucleo, paraFora, Mathf.Max(3f, ConstrucoesNoMundo.RaioDoNucleo(nucleo) - 2f));
                    return;
                }
                AoChao(ref _postoNaBase);
                return;
            }
            bool comendo = hora >= 12f && hora < 13f;
            if (!comendo && (trabalho == TrabalhoDoRecrutado.Coletor || trabalho == TrabalhoDoRecrutado.Explorador))
            {
                ConstrucoesNoMundo.DoRefugio(Item.BancadaDeConserto, _doRefugio);
                if (_doRefugio.Count > 0)
                {
                    var b = _doRefugio[ficha % _doRefugio.Count];
                    _doRefugio.Clear();
                    var frente = Quaternion.Euler(0f, b.giro, 0f) * Vector3.forward;
                    _postoNaBase = b.pos + frente * 1.1f;
                    _giroNaBase = Quaternion.LookRotation(-frente).eulerAngles.y;
                    _atividadeNaBase = AtividadeDoNpc.Consertando;
                    AoChao(ref _postoNaBase);
                    return;
                }
            }
            var dir = Quaternion.Euler(0f, ficha * 137.5f, 0f) * Vector3.forward;
            _postoNaBase = nucleo.pos + dir * (4f + (ficha * 0.618f % 1f) * 3f);
            _giroNaBase = Quaternion.LookRotation(-dir).eulerAngles.y;
            _atividadeNaBase = comendo ? AtividadeDoNpc.Comendo : AtividadeDoNpc.Sentado;
            AoChao(ref _postoNaBase);
        }

        static void AoChao(ref Vector3 ponto)
        {
            if (NavMesh.SamplePosition(ponto, out var hit, 3f, NavMesh.AllAreas)) ponto = hit.position;
        }

        // O posto do guarda na borda (sem portão nem torre). (10/12/2026, o conserto do posto, o B2 do teste C8: o ponto ficava
        // na altura do núcleo; num morro que desce, a 16 m ele estava no ar, a mais de 3 m do chão, e o AoChao não o achava. O
        // SetDestination ia ao NavMesh mais perto em 3D, morro acima, a uns 13 m do núcleo, e o fim do caminho, a mais de 2,5 m
        // do posto, nunca contava como chegou: o guarda ficava parado ali, sem a atividade do posto.) Agora o posto é um ponto
        // da borda na altura do NavMesh embaixo dele (a até 2 m no plano) aonde o caminho desde 3 m fora do núcleo chega (o fim
        // a até 1 m dele: perto do núcleo, a âncora do refúgio e o NavMesh do mundo se sobrepõem, e o caminho de um para o
        // outro sai "parcial" mesmo chegando lá): a borda, 1,5 m e 3 m para dentro, e o mesmo girando 12° e 25° (na mata, um
        // tronco ou uma pedra no ponto); senão, um raio pelo NavMesh até a distância (ou a borda do NavMesh), e se o raio parar
        // antes da metade, 25° para cada lado, o mais longe.
        static Vector3 PostoNaBorda(Construcao nucleo, Vector3 paraFora, float longe)
        {
            var cru = nucleo.pos + paraFora * longe;
            if (NavMesh.SamplePosition(nucleo.pos + paraFora * Mathf.Min(3f, longe), out var perto, 3f, NavMesh.AllAreas))
            {
                _caminhoDoPosto ??= new NavMeshPath();
                foreach (float giro in GirosDaBorda)
                {
                    var dir = Quaternion.Euler(0f, giro, 0f) * paraFora;
                    foreach (float recuo in RecuosDaBorda)
                    {
                        float d = longe - recuo;
                        if (d < longe * 0.6f) break;
                        var alvo = nucleo.pos + dir * d;
                        if (!RefugioDoMundo.NaAlturaDoNavMesh(alvo, out var noChao)
                            || new Vector2(noChao.x - alvo.x, noChao.z - alvo.z).sqrMagnitude > 2f * 2f) continue;
                        if (!NavMesh.CalculatePath(perto.position, noChao, NavMesh.AllAreas, _caminhoDoPosto)
                            || _caminhoDoPosto.status == NavMeshPathStatus.PathInvalid || _caminhoDoPosto.corners.Length == 0) continue;
                        var fim = _caminhoDoPosto.corners[_caminhoDoPosto.corners.Length - 1];
                        if (new Vector2(fim.x - noChao.x, fim.z - noChao.z).sqrMagnitude <= 1f && Mathf.Abs(fim.y - noChao.y) <= 1.5f)
                            return fim;
                    }
                }
            }
            Vector3 melhor = cru;
            float maior = -1f;
            for (int k = 0; k < GirosDoPosto.Length && maior < longe * 0.5f; k++)
            {
                var dir = Quaternion.Euler(0f, GirosDoPosto[k], 0f) * paraFora;
                if (!NavMesh.SamplePosition(nucleo.pos + dir * Mathf.Min(3f, longe), out var comeco, 3f, NavMesh.AllAreas)) continue;
                NavMesh.Raycast(comeco.position, nucleo.pos + dir * longe, out var borda, NavMesh.AllAreas);
                RefugioDoMundo.NaAlturaDoNavMesh(borda.position, out var ponto);
                float d = new Vector2(ponto.x - nucleo.pos.x, ponto.z - nucleo.pos.z).magnitude;
                if (d > maior)
                {
                    maior = d;
                    melhor = ponto;
                }
            }
            if (maior < 0f) AoChao(ref melhor);   // (sem NavMesh perto do núcleo: o jeito antigo)
            return melhor;
        }
        static readonly float[] GirosDoPosto = { 0f, 25f, -25f };
        static readonly float[] GirosDaBorda = { 0f, 12f, -12f, 25f, -25f };
        static readonly float[] RecuosDaBorda = { 0f, 1.5f, 3f };
        static NavMeshPath _caminhoDoPosto;

        // o guarda vai ao pé da escada; lá, sem ninguém vendo a plataforma, sobe por teleporte (o agente desligado)
        void SubirNaTorre()
        {
            var pe = ConstrucoesNoMundo.PeDaEscadaDaTorre(_torre);
            var d = pe.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1.2f * 1.2f)
            {
                Ir(pe.position, 1.6f, 0.3f);
                return;
            }
            Parar();
            var plataforma = ConstrucoesNoMundo.PlataformaDaTorre(_torre);
            if (!NinguemVe(plataforma.position + Vector3.up * 1.2f, 20f))
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, pe.rotation, 180f * Time.deltaTime);
                return;
            }
            if (agente.isOnNavMesh) agente.ResetPath();
            agente.enabled = false;
            // lá em cima, olhando para fora do refúgio (o PensarParado vira o corpo para o giroDoPosto quando não há o que mirar)
            var fora = ConstrucoesNoMundo.NucleoDoRefugio(out var nucleo) ? plataforma.position - nucleo.pos : plataforma.rotation * Vector3.forward;
            fora.y = 0f;
            giroDoPosto = fora.sqrMagnitude > 0.01f ? Quaternion.LookRotation(fora).eulerAngles.y : plataforma.rotation.eulerAngles.y;
            transform.SetPositionAndRotation(plataforma.position, Quaternion.Euler(0f, giroDoPosto, 0f));
            NaTorre = true;
            _proximaDescida = Time.time + 1f;
            Debug.Log($"[Recrutados] {Nome} subiu na torre de vigia (ficha {ficha}).");
        }

        // ------------------------------------------------------------------ o invasor

        /// <summary>Anfitrião: um NPC vivo de grupo hostil a até 30 m (60 m na torre), visto (Linecast do Olho ao peito).</summary>
        bool InvasorPerto(out Sobrevivente invasor)
        {
            invasor = null;
            if (Time.time < _proximaOlhadaDoGuarda)
            {
                if (_ultimoInvasor == null || _ultimoInvasor.Morto || !_ultimoInvasor.IsSpawned) return false;
                invasor = _ultimoInvasor;
                return true;
            }
            _proximaOlhadaDoGuarda = Time.time + 0.3f;
            float alcance = NaTorre ? 60f : 30f, melhor = alcance * alcance;
            foreach (var o in Todos)
            {
                if (o == null || o == this || o.Morto || o.grupo == null || !o.grupo.Hostil) continue;
                float d = (o.transform.position - transform.position).sqrMagnitude;
                if (d >= melhor) continue;
                var peito = o.transform.position + Vector3.up * 1.3f;
                if (Physics.Linecast(Olho, peito, MascaraDoCenario, QueryTriggerInteraction.Ignore)) continue;
                melhor = d;
                invasor = o;
            }
            _ultimoInvasor = invasor;
            return invasor != null;
        }

        void CombaterOInvasor(float agora, Sobrevivente invasor)   // anfitrião, do Pensar
        {
            // (11/12/2026, a Parte C, lote 2: o D6a) no chão, com o agente: o grupo passa a lutar com ele (no quadro seguinte, o
            // Combater de verdade, pela linha antes desta no Pensar); na torre, o de hoje (parado, mira e atira)
            if (!NaTorre && agente.enabled) grupo?.Ver(invasor, invasor.transform.position, this);
            Parar();
            var peito = invasor.transform.position + Vector3.up * 1.3f;
            OlharPara(peito);
            AtirarNo(invasor, peito, agora);   // (o tiro do aliado fere o NPC hostil, e não os jogadores)
            if (Random.value < 0.01f) Falar(Frase.Contato);
        }

        /// <summary>Anfitrião, do Pensar sem agente: o guarda em cima da torre.</summary>
        void VigiarDaTorre()
        {
            if (Time.time >= _proximaDescida)
            {
                _proximaDescida = Time.time + 1f;
                if (PrecisaDescer())
                {
                    DescerDaTorre();
                    if (!NaTorre) return;
                }
            }
            if (InvasorPerto(out var inv)) grupo?.Ver(inv, inv.transform.position, null);   // o PensarParado atira no inimigo do grupo
            PensarParado();
        }

        // a hora de dormir, a troca de trabalho, a torre desmontada ou a ficha fora da base
        bool PrecisaDescer()
        {
            var r = RefugioDoMundo.Instancia;
            if (r == null || !r.Ficha(ficha, out var f) || f.estado != (byte)EstadoDoRecrutado.NaBase) return true;
            var trabalho = (TrabalhoDoRecrutado)f.trabalho;
            if (trabalho != TrabalhoDoRecrutado.Guarda || RefugioDoMundo.DormeAgora(trabalho, CicloDoDia.Hora)) return true;
            ConstrucoesNoMundo.DoRefugio(Item.TorreDeVigia, _doRefugio);
            bool existe = false;
            foreach (var t in _doRefugio) existe |= t.id == _torre.id;
            _doRefugio.Clear();
            return !existe;
        }

        // desce por teleporte ao pé da escada (sem ninguém ver o pé) e liga o agente
        void DescerDaTorre()
        {
            Vector3 pe = _temTorre ? ConstrucoesNoMundo.PeDaEscadaDaTorre(_torre).position : transform.position - Vector3.up * ConstrucoesNoMundo.AlturaDaPlataforma;
            if (!NinguemVe(pe + Vector3.up * 1.2f, 20f)) return;
            transform.position = pe;
            NaTorre = false;
            _temTorre = false;
            _proximoPostoNaBase = 0f;
            LigarOAgente();
            Debug.Log($"[Recrutados] {Nome} desceu da torre de vigia (ficha {ficha}).");
        }
    }
}
