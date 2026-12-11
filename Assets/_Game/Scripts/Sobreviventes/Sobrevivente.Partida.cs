using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// Quem aceitou o convite e parte para o refúgio (10/12/2026, a Parte B do Docs/32: a etapa 6). No anfitrião: anda para
    /// longe (uns 60 m para o lado do núcleo do refúgio) e some quando ninguém vê. Sai do grupo na hora (o carro e a mata
    /// contam os membros vivos: quem foi não conta como morto, e o bit de mortos não é marcado). Quem parte não luta mais.
    /// O Partir é chamado do Pensar (Sobrevivente.Cabeca.cs), antes do "!agente.enabled": sem o NavMesh embaixo, some na hora.
    /// </summary>
    public partial class Sobrevivente
    {
        Vector3 _destinoDaPartida;
        float _partiuEm, _novaSaidaEm;

        /// <summary>Anfitrião: anda para longe (para o lado do refúgio, até 60 m) e some quando ninguém vê.</summary>
        internal void ComecarAPartir(Vector3 destino)
        {
            if (!IsServer || !IsSpawned) return;
            _partindo.Value = true;
            _destinoDaPartida = destino;
            _partiuEm = Time.time;
            grupo?.membros.Remove(this);
        }

        // no anfitrião, do Pensar (com o Partindo): andar e sumir sem ninguém ver
        void Partir(float agora)
        {
            _querAtividade = AtividadeDoNpc.Nada;
            if (_atividade.Value != 0) _atividade.Value = 0;
            _querAjoelhar = false;
            if (_ajoelhado.Value) _ajoelhado.Value = false;
            if (_mirando.Value) _mirando.Value = false;
            if (agente == null || !agente.enabled || !agente.isOnNavMesh)
            {
                // sem NavMesh (ninguém perto): some na hora, se ninguém vê a 30 m
                if (NinguemVe(transform.position + Vector3.up * 1.2f, 30f)) Sumir("sem NavMesh");
                return;
            }
            Ir(_destinoDaPartida, 1.4f, 1f);
            bool chegou = (transform.position - _destinoDaPartida).sqrMagnitude < 2f * 2f;
            if ((chegou || agora - _partiuEm > 8f) && NinguemVe(transform.position + Vector3.up * 1.2f, 30f))
            {
                Sumir("ninguém viu");
                return;
            }
            // (10/12/2026, o teste C6) chegou ou parou e ainda à vista: o caminho acabou antes dos 60 m (uma borda do NavMesh,
            // uma cerca, um destino fora dele), e ele ficava ali, a menos de 45 m do jogador, para sempre. Segue para longe a
            // partir de onde está. (10/12/2026, o conserto da saída: o morador que sai do refúgio também; chegou ao portão ou à
            // borda e ainda à vista, segue para longe do núcleo, e não para o lado dele como no PontoDeSaida.)
            // (10/12/2026, o conserto da saída, rodada 2: sem caminho, como depois que a âncora do NavMesh do refúgio sai com o
            // último morador, ele ficava parado; o Ir não pede de novo o mesmo destino. Agora o destino novo vai direto ao agente.)
            bool semCaminho = !agente.pathPending && (!agente.hasPath || agente.pathStatus == UnityEngine.AI.NavMeshPathStatus.PathInvalid);
            bool parou = semCaminho || (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.5f);
            if ((chegou || parou) && agora >= _novaSaidaEm)
            {
                _novaSaidaEm = agora + 2f;
                _destinoDaPartida = DoRefugio ? RefugioDoMundo.PontoParaLongeDoRefugio(this) : RefugioDoMundo.PontoDeSaida(this);
                agente.SetDestination(_destinoDaPartida);
            }
            // 60 s andando e ainda à vista: some se todos os jogadores estiverem a mais de 45 m
            if (agora - _partiuEm > 60f && NenhumJogadorA(45f)) Sumir("60 s, todos longe");
        }

        // todos os jogadores a mais de d m (no plano)
        bool NenhumJogadorA(float d)
        {
            var p = transform.position;
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned) continue;
                var q = j.transform.position;
                float dx = q.x - p.x, dz = q.z - p.z;
                if (dx * dx + dz * dz < d * d) return false;
            }
            return true;
        }

        void Sumir(string porque)
        {
            if (!IsServer || !IsSpawned || NetworkObject == null) return;
            // (a revisão do fluxo: o morador que sai para coletar, explorar ou dispensado também parte por aqui)
            Debug.Log(DoRefugio ? $"[Recrutados] {Nome} saiu do refúgio e sumiu ({porque})." : $"[Recrutamento] {Nome} sumiu a caminho do refúgio ({porque}).");
            NetworkObject.Despawn(true);
        }
    }
}
