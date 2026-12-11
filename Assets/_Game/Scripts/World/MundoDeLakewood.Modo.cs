using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Salvar;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// O modo de jogo da partida (10/12/2026, a etapa 1 do Docs/32-Os-Dois-Modos-e-o-Mapa.md, a pedido do Pedro: "Modo campanha"
    /// e "Modo sobrevivência"). O anfitrião lê o modo do jogo salvo (<see cref="MundoSalvo.Jogo"/>, escolhido no Novo jogo) ao
    /// abrir a partida, e a rede passa para todos: quem entra pelo código de um amigo joga no modo dele.
    ///  - <b>A campanha</b>: o D0, a fuga, o bunker e as missões, como antes.
    ///  - <b>A sobrevivência</b>: sem o D0, sem a fuga e sem as fases da campanha (a fase fica na
    ///    <see cref="FaseDaCampanha.Nenhuma"/>), sem o Capitão, o Gus e os moradores, com o bunker trancado
    ///    (LakewoodNaCena.Missao.cs) e a tela do lugar de nascer para quem chega sem um lugar neste mundo
    ///    (<see cref="VigiarOsQueChegam"/>: a etapa 2, 10/12/2026). Os veículos pelo mapa são da etapa 3.
    /// </summary>
    public partial class MundoDeLakewood
    {
        readonly NetworkVariable<byte> _modoDeJogo = new NetworkVariable<byte>((byte)ModoDeJogo.Campanha);

        /// <summary>O modo de jogo desta partida (a campanha antes de o objeto nascer na rede).</summary>
        public ModoDeJogo Jogo => IsSpawned ? (ModoDeJogo)Mathf.Clamp(_modoDeJogo.Value, 0, 1) : ModoDeJogo.Campanha;

        /// <summary>Esta partida é do Modo sobrevivência.</summary>
        public bool NaSobrevivencia => Jogo == ModoDeJogo.Sobrevivencia;

        /// <summary>A partida do Lakewood de agora é do Modo sobrevivência (falso fora dele).</summary>
        public static bool Sobrevivencia => Instancia != null && Instancia.NaSobrevivencia;

        // no anfitrião, ao abrir a partida (TalvezComecarODiaZero): o modo do jogo salvo (o novo ou o do Continuar). Sem jogo salvo
        // (o robô de teste, o Editor), a campanha
        void PorOModoDeJogo()
        {
            if (!IsServer) return;
            var salvo = Salvamento.Atual;
            var modo = salvo != null && salvo.lakewood ? salvo.Jogo : ModoDeJogo.Campanha;
            _modoDeJogo.Value = (byte)modo;
            Debug.Log($"[Lakewood] O modo de jogo da partida: {(modo == ModoDeJogo.Sobrevivencia ? "sobrevivência" : "campanha")}.");
        }

        /// <summary>
        /// No anfitrião (o F1, para testar): troca o modo da partida aberta e do jogo salvo. Para a sobrevivência, a campanha sai
        /// (o Dia 0, a fuga e a fase acabam: o caderno fica sem missão); para a campanha, ela volta no bunker (o tutorial do Gus).
        /// </summary>
        public string TrocarOModoDeJogo()
        {
            if (!IsServer) return "Só o anfitrião.";
            var novo = NaSobrevivencia ? ModoDeJogo.Campanha : ModoDeJogo.Sobrevivencia;
            _modoDeJogo.Value = (byte)novo;
            if (Salvamento.Atual != null && Salvamento.Atual.lakewood) Salvamento.Atual.modoDeJogo = (int)novo;
            if (novo == ModoDeJogo.Sobrevivencia)
            {
                _diaZero.Value = false;
                _fuga.Value = false;
                _depoisEm = -1f;
                PorAEpoca(EpocaDoMundo.Depois);
                _fase.Value = (byte)FaseDaCampanha.Nenhuma;
                _passo.Value = 0;
                Numeros(0, 0, 0);
                return "O modo da partida: sobrevivência (sem a campanha).";
            }
            ComecarAFase(FaseDaCampanha.OBunker);
            return "O modo da partida: campanha (no bunker, com o Gus).";
        }

        // ------------------------------------------------------------------ quem chega (a etapa 2, 10/12/2026)

        // as chaves dos personagens que já tiveram o lugar decidido nesta partida (o salvo ou a escolha da região)
        readonly HashSet<ulong> _comLugar = new HashSet<ulong>();
        float _proximaVistaDosQueChegam;

        /// <summary>
        /// No anfitrião, na sobrevivência (LakewoodNaCena.Missao.cs, a cada quadro): o personagem que chega (criado agora ou o
        /// salvo) sem um lugar salvo neste mundo escolhe a região onde começa (<see cref="TelaDoLugarDeNascer"/>). Quem tem um
        /// lugar volta para ele (o Salvamento).
        /// </summary>
        public void VigiarOsQueChegam()
        {
            if (!IsServer || !NaSobrevivencia || !Pronto || Time.time < _proximaVistaDosQueChegam) return;
            _proximaVistaDosQueChegam = Time.time + 0.5f;
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned || !j.Criado || j.Chave.Value == 0 || _comLugar.Contains(j.Chave.Value)) continue;
                _comLugar.Add(j.Chave.Value);
                var sal = Salvamento.Instancia;
                if (sal != null && sal.OndeVaiAparecer(j) != null) continue;
                Debug.Log($"[Nascer] {j.Aparencia.Value.nome} chegou sem um lugar neste mundo: a tela das regiões.");
                EscolherOLugarRpc(RpcTarget.Single(j.OwnerClientId, RpcTargetUse.Temp));
            }
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void EscolherOLugarRpc(RpcParams parametros = default) => TelaDoLugarDeNascer.AbrirNoComeco();
    }
}
