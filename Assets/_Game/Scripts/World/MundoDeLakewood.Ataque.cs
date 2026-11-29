using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// O ataque dos rebeldes na rede (28/11/2026, a etapa 1 do Docs/26-O-Ataque-dos-Rebeldes.md; a lógica fica no anfitrião,
    /// em LakewoodNaCena.Ataque.cs): a tentativa de agora, a falha (e o porquê) para a tela de todos
    /// (<see cref="AtaqueNaTela"/>), as legendas embaixo da tela e a volta de cada um ao checkpoint (a caminhonete consertada
    /// na casa da família).
    /// </summary>
    public partial class MundoDeLakewood
    {
        /// <summary>
        /// O porquê da falha do ataque. (28/11/2026, a etapa 3) A caminhonete quebrada diz como: dois pneus, virada ou o motor
        /// fervido; a <see cref="FalhaCaminhonete"/> ficou para a que sumiu.
        /// </summary>
        public const byte FalhaNenhuma = 0, FalhaAlguemCaiu = 1, FalhaCaminhonete = 2, FalhaPneus = 3, FalhaVirada = 4, FalhaFervida = 5;

        /// <summary>O porquê da falha, para a tela e o log.</summary>
        public static string TextoDaFalha(byte motivo) => motivo switch
        {
            FalhaPneus => "Dois pneus furados: a caminhonete não anda mais.",
            FalhaVirada => "A caminhonete virou.",
            FalhaFervida => "O motor da caminhonete ferveu.",
            FalhaCaminhonete => "A caminhonete ficou para trás.",
            _ => "Alguém caiu.",
        };

        readonly NetworkVariable<byte> _tentativaDoAtaque = new(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        readonly NetworkVariable<byte> _falhaDoAtaque = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>A tentativa do ataque (1 na primeira).</summary>
        public int TentativaDoAtaque => IsSpawned ? _tentativaDoAtaque.Value : 1;
        /// <summary>O ataque falhou e ainda não recomeçou (a tela da falha).</summary>
        public bool AtaqueFalhou => IsSpawned && _falhaDoAtaque.Value != FalhaNenhuma;
        /// <summary>O porquê da falha (<see cref="FalhaAlguemCaiu"/>, <see cref="FalhaPneus"/>...).</summary>
        public byte MotivoDaFalha => IsSpawned ? _falhaDoAtaque.Value : FalhaNenhuma;
        /// <summary>
        /// A fuga do ataque (a submissão "Fuja dos rebeldes"): quem cai não larga a mochila (a missão falha e volta ao
        /// checkpoint, como a fuga do Dia 0), e a tela de morte não tem o renascer de cada um.
        /// </summary>
        public bool NaFugaDoAtaque => IsSpawned && Em(FaseDaCampanha.SobrevivaAoAtaque, CampanhaDeLakewood.FujaDoAtaque);

        /// <summary>No anfitrião: o ataque falhou (a tela para todos; LakewoodNaCena volta ao checkpoint depois dela).</summary>
        public void FalharOAtaque(byte motivo)
        {
            if (!IsServer || AtaqueFalhou) return;
            _falhaDoAtaque.Value = motivo == FalhaNenhuma ? FalhaAlguemCaiu : motivo;
            Debug.Log($"[Ataque] A tentativa {TentativaDoAtaque} falhou: {TextoDaFalha(_falhaDoAtaque.Value)}");
        }

        /// <summary>No anfitrião: a tentativa nova, já no checkpoint (a tela da falha sai).</summary>
        public void RecomecarOAtaque()
        {
            if (!IsServer) return;
            _falhaDoAtaque.Value = FalhaNenhuma;
            if (_tentativaDoAtaque.Value < 255) _tentativaDoAtaque.Value++;
        }

        /// <summary>No anfitrião: a primeira tentativa (o ataque que começa pelo conserto).</summary>
        public void ZerarOAtaque()
        {
            if (!IsServer) return;
            _falhaDoAtaque.Value = FalhaNenhuma;
            _tentativaDoAtaque.Value = 1;
        }

        /// <summary>
        /// Anfitrião → todos: a legenda embaixo da tela (quem fala e o que diz; 28/11/2026, a pedido: o Capitão "já começa a
        /// falar: São eles, são eles").
        /// </summary>
        [Rpc(SendTo.Everyone)]
        public void LegendaRpc(string quem, string texto, float segundos) => UI.LegendasNaTela.Mostrar(quem, texto, segundos);

        /// <summary>
        /// Anfitrião → todos: cada um volta ao checkpoint do ataque, ao lado da caminhonete (a fila pelo número da conexão,
        /// ao longo de <paramref name="lado"/>), virado para ela.
        /// </summary>
        [Rpc(SendTo.Everyone)]
        public void VoltarAoCheckpointRpc(Vector3 ponto, Vector3 lado, Vector3 caminhonete)
        {
            var j = JogadorRede.Local;
            if (j == null) return;
            int fila = 0;
            foreach (var outro in JogadorRede.Todos)
                if (outro != null && outro != j && outro.OwnerClientId < j.OwnerClientId) fila++;
            var p = ponto + lado * (1.3f * fila);
            if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) p = hit.position;
            var para = caminhonete - p;
            float giro = Mathf.Atan2(para.x, para.z) * Mathf.Rad2Deg;
            var mov = j.GetComponent<MovimentoPrimeiraPessoa>();
            if (mov != null) mov.Teleportar(p + Vector3.up * 0.1f, giro);
        }
    }
}
