using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O convite para o refúgio no objeto Mundo (10/12/2026, a Parte B do Docs/32: a etapa 6): o RefugioDoMundo posto no
    /// Awake (PorORefugio), os pedidos da conversa ao anfitrião (convidar e desistir) e o save dos candidatos. A regra fica no
    /// RefugioDoMundo (RefugioDoMundo.Recrutamento.cs); aqui só a rede: quem pede, a distância e a resposta (toda saída
    /// responde: o cliente nunca fica no "...").
    /// </summary>
    public partial class SobreviventesDoMundo
    {
        /// <summary>A distância máxima de quem convida (no plano e em altura: a do Vector3).</summary>
        const float PertoParaConvidar = 5f;

        partial void PorORefugio()
        {
            if (GetComponent<RefugioDoMundo>() == null) gameObject.AddComponent<RefugioDoMundo>();
        }

        /// <summary>Em qualquer máquina (a conversa): o convite com o argumento. A resposta volta pelo Responder.</summary>
        public void PedirConvite(ChaveDoNpc chave, byte argumento)
        {
            if (IsSpawned) ConviteRpc(chave, argumento);
        }

        /// <summary>Em qualquer máquina (a conversa): quem esperava vaga não espera mais.</summary>
        public void PedirDesistir(ChaveDoNpc chave)
        {
            if (IsSpawned) DesistirRpc(chave);
        }

        [Rpc(SendTo.Server)]
        void ConviteRpc(ChaveDoNpc chave, byte argumento, RpcParams parametros = default)
        {
            ulong cliente = parametros.Receive.SenderClientId;
            var r = RefugioDoMundo.Instancia;
            if (r == null || !RegrasDaParteB.Ligada || argumento > (byte)ArgumentoDoRecrutamento.Presente)
            {
                Responder(cliente, "Agora não.");
                return;
            }
            var s = QuemConvida(cliente, chave, out var jogador, out var inv, out bool longe);
            if (s == null)
            {
                Responder(cliente, longe ? "Chega mais perto para conversar." : "...");
                return;
            }
            Responder(cliente, r.Convidar(s, (ArgumentoDoRecrutamento)argumento, jogador, inv));
        }

        [Rpc(SendTo.Server)]
        void DesistirRpc(ChaveDoNpc chave, RpcParams parametros = default)
        {
            ulong cliente = parametros.Receive.SenderClientId;
            var r = RefugioDoMundo.Instancia;
            if (r == null)
            {
                Responder(cliente, "Tudo bem. Eu entendo.");
                return;
            }
            if (QuemConvida(cliente, chave, out _, out _, out bool longe) == null && longe)
            {
                Responder(cliente, "Chega mais perto para conversar.");
                return;
            }
            Responder(cliente, r.Desistir(chave));
        }

        // no anfitrião: o Sobrevivente vivo com essa chave (a chave inteira) a até 5 m do jogador de quem pediu. Null: não
        // achou (longe: achou, mas a mais de 5 m)
        Sobrevivente QuemConvida(ulong clienteId, ChaveDoNpc chave, out JogadorRede jogador, out InventarioJogador inv, out bool longe)
        {
            jogador = null;
            inv = null;
            longe = false;
            if (NetworkManager == null || !NetworkManager.ConnectedClients.TryGetValue(clienteId, out var cliente) || cliente.PlayerObject == null) return null;
            jogador = cliente.PlayerObject.GetComponent<JogadorRede>();
            inv = cliente.PlayerObject.GetComponent<InventarioJogador>();
            var onde = cliente.PlayerObject.transform.position;
            foreach (var s in Sobrevivente.Todos)
            {
                if (s == null || !s.IsSpawned || s.Morto || !s.Chave.Equals(chave)) continue;
                if ((s.transform.position - onde).sqrMagnitude > PertoParaConvidar * PertoParaConvidar)
                {
                    longe = true;
                    continue;
                }
                return s;
            }
            return null;
        }

        // ------------------------------------------------------------------ o save (só no anfitrião; SobreviventesDoMundo.ParteB.cs chama)

        partial void CopiarOsCandidatos(Salvar.MundoSalvo m)
        {
            var r = RefugioDoMundo.Instancia;
            if (r != null) r.CopiarParaOSave(m);
        }

        partial void RestaurarOsCandidatos(Salvar.MundoSalvo m)
        {
            var r = RefugioDoMundo.Instancia;
            if (r != null) r.GuardarDoSave(m);
        }
    }
}
