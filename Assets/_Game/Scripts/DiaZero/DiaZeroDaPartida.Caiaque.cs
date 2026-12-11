using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.DiaZero
{
    /// <summary>
    /// O caiaque da loja de pesca (02/12/2026, a etapa 1 do Docs/27-O-D0-Cheio-e-o-Drey-Rey.md; o Pedro: "Podemos dar a opção de
    /// compra aqui para os jogadores, apenas estético. Após os 5 anos, o caiaque poderia aparecer na loja como destruído [...]
    /// Quem não comprou [...] vai desbloquear futuramente em uma missão"). O anfitrião cobra os $5.000 da carteira do Dia 0 e
    /// manda o resultado a quem comprou; lá, o caiaque fica marcado no personagem (e o personagem é gravado na hora).
    /// </summary>
    public partial class DiaZeroDaPartida
    {
        /// <summary>O jogador local pede o caiaque da vitrine (<see cref="CaiaqueNaVitrine"/>).</summary>
        public void PedirOCaiaque()
        {
            if (IsSpawned && MundoNoDiaZero) ComprarOCaiaqueRpc();
        }

        [Rpc(SendTo.Server)]
        void ComprarOCaiaqueRpc(RpcParams parametros = default)
        {
            ulong cliente = parametros.Receive.SenderClientId;
            var alvo = RpcTarget.Single(cliente, RpcTargetUse.Temp);
            if (!MundoNoDiaZero)
            {
                CaiaqueRpc(false, 0, alvo);
                return;
            }
            int k = Carteira(cliente);
            if (k < 0)
            {
                _carteiras.Add(new CarteiraDoDia { cliente = cliente, dinheiro = PrecosDoDiaZero.Economias });
                k = _carteiras.Count - 1;
            }
            var carteira = _carteiras[k];
            int preco = PrecosDoDiaZero.PrecoDoCaiaque;
            if (carteira.dinheiro < preco)
            {
                CaiaqueRpc(false, carteira.dinheiro, alvo);
                return;
            }
            carteira.dinheiro -= preco;
            carteira.gasto += preco;
            _carteiras[k] = carteira;
            Debug.Log($"[Dia 0] O jogador {cliente} comprou o caiaque ({PrecosDoDiaZero.Dinheiro(preco)}); sobraram {PrecosDoDiaZero.Dinheiro(carteira.dinheiro)}.");
            CaiaqueRpc(true, carteira.dinheiro, alvo);
        }

        /// <summary>Anfitrião → quem pediu: comprado (marca no personagem) ou faltou dinheiro.</summary>
        [Rpc(SendTo.SpecifiedInParams)]
        void CaiaqueRpc(bool comprado, int sobrou, RpcParams parametros = default)
        {
            if (!comprado)
            {
                InventarioJogador.AvisoLocal($"O caiaque custa {PrecosDoDiaZero.Dinheiro(PrecosDoDiaZero.PrecoDoCaiaque)}: você tem {PrecosDoDiaZero.Dinheiro(sobrou)}.");
                return;
            }
            var p = Salvar.EscolhaDoPersonagem.Atual;
            if (p != null && !UI.MenuOnline.Bot)
            {
                p.caiaque = true;
                p.Gravar();
            }
            InventarioJogador.AvisoLocal("Caiaque comprado! Ele fica reservado no seu personagem.");
        }
    }
}
