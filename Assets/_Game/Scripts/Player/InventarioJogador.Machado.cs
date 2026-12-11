using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O machado preso na madeira (05/12/2026, Docs/30, a etapa 4), na mochila: largando o cabo, o machado sai dela e fica
    /// cravado (World/MundoDeLakewood.Machados.cs); um golpe forte (os mesmos que derrubam o pneu das mãos) faz largar.
    /// </summary>
    public partial class InventarioJogador
    {
        /// <summary>Só no anfitrião: tira o machado 'id' da mochila para ele ficar cravado na madeira. Falso se não for um machado dela.</summary>
        public bool TirarParaCravar(ushort id, out ItemNaMochila it)
        {
            it = default;
            if (!IsServer || !Achar(id, out it) || it.item != Item.Machado) return false;
            return Tirar(id) == Item.Machado;
        }

        // (a revisão de 05/12/2026) no anfitrião: o machado preso na mão deste jogador, como o dono avisou ao prender (a madeira
        // e a pose da peça na mão). Um golpe forte, cair, desmaiar ou morrer fazem o anfitrião largar o cabo na hora, daqui, sem
        // esperar o dono: antes, no cliente, a mochila da morte saía antes de o pedido dele chegar (e o machado ia para ela),
        // e no anfitrião ele ficava cravado
        bool _temPreso;
        ushort _presoId;
        long _presoChave;
        bool _presoDeitado;
        float _presoInicio;
        Vector3 _presoPos, _presoEscala;
        Quaternion _presoGiro;

        /// <summary>No dono: o machado prendeu na madeira (ou a pose da mão assentou no acerto): o anfitrião guarda onde.</summary>
        public void AvisarMachadoPreso(ushort id, long chave, bool deitado, float inicio, Vector3 pos, Quaternion giro, Vector3 escala)
        {
            if (IsSpawned) MachadoPresoRpc(id, chave, deitado, inicio, pos, giro, escala);
        }

        [Rpc(SendTo.Server)]
        void MachadoPresoRpc(ushort id, long chave, bool deitado, float inicio, Vector3 pos, Quaternion giro, Vector3 escala, RpcParams parametros = default)
        {
            if (parametros.Receive.SenderClientId != OwnerClientId || !Achar(id, out var it) || it.item != Item.Machado || !float.IsFinite(inicio)) return;
            _temPreso = true;
            _presoId = id;
            _presoChave = chave;
            _presoDeitado = deitado;
            _presoInicio = inicio;
            _presoPos = pos;
            _presoGiro = giro;
            _presoEscala = escala;
        }

        /// <summary>No dono: o machado saiu da madeira na mão (puxou, a madeira foi embora, trocou de mão): o anfitrião esquece.</summary>
        public void AvisarMachadoLivre()
        {
            if (IsSpawned) MachadoLivreRpc();
        }

        [Rpc(SendTo.Server)]
        void MachadoLivreRpc(RpcParams parametros = default)
        {
            if (parametros.Receive.SenderClientId == OwnerClientId) _temPreso = false;
        }

        /// <summary>Só no anfitrião (o pedido de cravar do dono chegou): o que ele avisou ao prender já não vale.</summary>
        internal void EsquecerOMachadoPreso() => _temPreso = false;

        /// <summary>
        /// Só no anfitrião: um golpe forte (ou cair, desmaiar, morrer) faz largar o cabo do machado preso. Ele fica cravado na
        /// madeira agora, onde o dono avisou (antes da mochila da morte: igual no anfitrião e no cliente), e o dono fica sabendo.
        /// </summary>
        public void SoltarOMachadoPreso()
        {
            if (!IsServer || !IsSpawned) return;
            if (!_temPreso)
            {
                // (a verificação de 05/12/2026) o aviso do dono ainda não chegou (o golpe forte logo depois de prender, no
                // cliente): com o machado na mão, pede para ele largar por conta própria (sem ele preso, ou puxando, nada muda)
                if (NaMao == Item.Machado) SolteOCaboRpc();
                return;
            }
            _temPreso = false;
            var mundo = MundoDeLakewood.DasArvores;
            if (mundo != null && mundo.CravarPeloAnfitriao(this, _presoId, _presoChave, _presoDeitado, _presoInicio, _presoPos, _presoGiro, _presoEscala, out bool noChao))
                LargouOMachadoRpc(noChao);
        }

        [Rpc(SendTo.Owner)]
        void SolteOCaboRpc()
        {
            if (_arma != null) _arma.LargarPedidoPeloAnfitriao();
        }

        [Rpc(SendTo.Owner)]
        void LargouOMachadoRpc(bool noChao)
        {
            if (_arma != null) _arma.LargouPeloAnfitriao(noChao);
        }

        /// <summary>Só no anfitrião: o machado ficou cravado num zumbi vivo (Zombies/ZombieManager.Machados.cs): o dono fica sabendo.</summary>
        public void AvisarDoMachadoNoZumbi()
        {
            if (!IsServer || !IsSpawned) return;
            MachadoNoZumbiRpc();
            if (_rede != null) _rede.AnunciarSoltarNoZumbi();   // (08/12/2026: o Machado_Soltar_Zumbi em todas as máquinas)
        }

        [Rpc(SendTo.Owner)]
        void MachadoNoZumbiRpc() => AvisoLocal("O machado ficou cravado no zumbi: mate-o, e ele cai no chão, do lado do corpo");
    }
}
