using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// A cabeça do invasor e do olheiro (11/12/2026, a Parte C, lote 2: o D6a; a seção 7.9 do projeto). No anfitrião, do Pensar,
    /// para quem é de um grupo de invasão (<see cref="GrupoDeSobreviventes.invasao"/> ≥ 0) e não está em combate (o combate vem
    /// antes na corrente; a fuga, pelo Fugindo do grupo com metade morta, vem antes de tudo).
    /// <para>
    /// O invasor vai ao núcleo do refúgio (o caminho refeito a cada 2 s). Com o caminho parcial (um muro fechando) ou parado há
    /// 3 s, procura uma construção a até 3 m do trecho entre ele e uns 4 m à frente, no rumo do núcleo (o
    /// <c>ConstrucoesNoMundo.ParaBaterNoCaminho</c>, do D6b) e bate nela a cada 2 s com 5 de vida (o <c>GolpeDoNpc</c>, do D6b);
    /// quando ela cai (os NavMeshObstacle com carving abrem o chão), refaz o caminho. A 8 m do núcleo, para e fica de guarda,
    /// olhando para fora (não rouba: a seção 24). Quem recolhe longe e fora da vista é o gerente (o D6b).
    /// </para>
    /// <para>O olheiro (<see cref="GrupoDeSobreviventes.olheiros"/>): parado, agachado, olhando para o núcleo. Não anda.</para>
    /// </summary>
    public partial class Sobrevivente
    {
        float _proximoRumoDoInvasor, _proximoGolpeNoMuro, _paradoDesde = -1f;
        Vector3 _ondeEstavaParado;
        ushort _muroBatido;
        bool _batendoNoMuro;

        /// <summary>No anfitrião, para o F1 e o D6b: ele está batendo numa construção agora (o id dela).</summary>
        internal bool BatendoNoMuro(out ushort id)
        {
            id = _muroBatido;
            return _batendoNoMuro;
        }

        // no anfitrião, do Pensar: o invasor (e o olheiro), sem combate
        void PensarComoInvasor(float agora)
        {
            _temProtecao = false;
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n))
            {
                // sem núcleo (desmontado no meio da invasão): fica onde está; o gerente recolhe
                _batendoNoMuro = false;
                Parar();
                return;
            }
            Vector3 nucleo = n.pos;
            Vector3 aqui = transform.position;
            Vector3 paraONucleo = nucleo - aqui;
            paraONucleo.y = 0f;
            float dist = paraONucleo.magnitude;
            Vector3 rumo = dist > 0.01f ? paraONucleo / dist : transform.forward;

            if (grupo.olheiros)
            {
                // o olheiro: parado, agachado, olhando para o núcleo
                _batendoNoMuro = false;
                Parar();
                _querAgachar = 100;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(rumo), 120f * Time.deltaTime);
                return;
            }

            // 1) chegou: a 8 m, para e fica de guarda olhando para fora
            if (dist <= 8f)
            {
                _batendoNoMuro = false;
                Parar();
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(-rumo), 120f * Time.deltaTime);
                return;
            }

            // parado há quanto tempo (meio metro em 3 s conta como parado)
            if (_paradoDesde < 0f || (aqui - _ondeEstavaParado).sqrMagnitude > 0.5f * 0.5f)
            {
                _ondeEstavaParado = aqui;
                _paradoDesde = agora;
            }
            bool parado = agora - _paradoDesde > 3f;
            bool parcial = agente.isOnNavMesh && !agente.pathPending && agente.hasPath && agente.pathStatus != NavMeshPathStatus.PathComplete;

            // 2) bater no muro: o caminho fechado, ou parado; a construção a até 3 m do trecho à frente dele, no rumo do núcleo
            if (_batendoNoMuro || parcial || parado)
            {
                if (agora >= _proximoGolpeNoMuro)
                {
                    var cn = ConstrucoesNoMundo.Instancia;
                    Vector3 frente = aqui + rumo * Mathf.Min(4f, dist);
                    bool achou = cn != null && cn.ParaBaterNoCaminho(aqui, frente, out _muroBatido);
                    if (achou)
                    {
                        if (!_batendoNoMuro) _proximoGolpeNoMuro = agora + 0.6f;   // (o primeiro golpe depois de virar para ela)
                        else
                        {
                            _proximoGolpeNoMuro = agora + RegrasDoLote2.GolpeDoInvasorACada * Random.Range(0.9f, 1.1f);
                            cn.GolpeDoNpc(_muroBatido, RegrasDoLote2.GolpeDoInvasor);
                            GolpeRpc();   // (a animação e o vento: o golpe de coronha, Sobrevivente.Branca.cs)
                        }
                        _batendoNoMuro = true;
                    }
                    else if (_batendoNoMuro)
                    {
                        // a construção caiu (ou saiu): o caminho de novo, já
                        _batendoNoMuro = false;
                        _proximoRumoDoInvasor = 0f;
                        _paradoDesde = agora;
                    }
                    else _proximoGolpeNoMuro = agora + 0.5f;   // (nada para bater: procura de novo daqui a pouco)
                }
                if (_batendoNoMuro)
                {
                    Parar();
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(rumo), 240f * Time.deltaTime);
                    return;
                }
            }

            // 3) ir ao núcleo (o caminho refeito a cada 2 s: o muro que caiu abre um caminho novo)
            if (agora >= _proximoRumoDoInvasor && agente.isOnNavMesh)
            {
                _proximoRumoDoInvasor = agora + 2f;
                agente.speed = dist > 30f ? 2.6f : 1.9f;
                agente.stoppingDistance = 6f;
                agente.updateRotation = true;
                agente.isStopped = false;
                agente.SetDestination(nucleo);
            }
        }
    }
}
