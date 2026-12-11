using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// Os recrutados na rede (10/12/2026, a Parte B do Docs/32: a etapa 8, o M8), no objeto Mundo: os pedidos da conversa ao
    /// anfitrião (o trabalho, a dispensa, e a conversa que abre e fecha: o corpo para e olha para quem fala) e o save das
    /// fichas. A regra fica no RefugioDoMundo (RefugioDoMundo.Trabalhos.cs); aqui só a rede: quem pede, a distância (até 5 m
    /// do corpo) e a resposta.
    /// </summary>
    public partial class SobreviventesDoMundo
    {
        /// <summary>A distância máxima de quem pede ao recrutado (a do Vector3).</summary>
        const float PertoDoRecrutado = 5f;
        /// <summary>A conversa que fecha: quem pede pode já ter se afastado um pouco (a tela fecha a 4,5 m).</summary>
        const float PertoParaFecharAConversa = 12f;

        /// <summary>Em qualquer máquina (a conversa): o trabalho do recrutado muda. A resposta volta pelo Responder.</summary>
        public void PedirTrabalho(ushort id, TrabalhoDoRecrutado trabalho)
        {
            if (IsSpawned) TrabalhoRpc(id, (byte)trabalho);
        }

        /// <summary>Em qualquer máquina (a conversa): o recrutado deixa o refúgio.</summary>
        public void PedirDispensar(ushort id)
        {
            if (IsSpawned) DispensarRpc(id);
        }

        /// <summary>Em qualquer máquina (a conversa abriu ou fechou): o corpo para e olha para quem fala, ou volta ao trabalho.</summary>
        public void PedirConversaDoRecrutado(ushort id, bool comecou)
        {
            if (IsSpawned) ConversaDoRecrutadoRpc(id, comecou);
        }

        [Rpc(SendTo.Server)]
        void TrabalhoRpc(ushort id, byte trabalho, RpcParams parametros = default)
        {
            ulong cliente = parametros.Receive.SenderClientId;
            var r = RefugioDoMundo.Instancia;
            if (r == null || trabalho > (byte)TrabalhoDoRecrutado.Guarda)
            {
                Responder(cliente, "Agora não.");
                return;
            }
            if (RecrutadoPerto(cliente, id, PertoDoRecrutado, out _, out bool longe) == null)
            {
                Responder(cliente, longe ? "Chega mais perto para conversar." : "...");
                return;
            }
            Responder(cliente, r.MudarOTrabalho(id, (TrabalhoDoRecrutado)trabalho));
        }

        [Rpc(SendTo.Server)]
        void DispensarRpc(ushort id, RpcParams parametros = default)
        {
            ulong cliente = parametros.Receive.SenderClientId;
            var r = RefugioDoMundo.Instancia;
            if (r == null)
            {
                Responder(cliente, "Agora não.");
                return;
            }
            if (RecrutadoPerto(cliente, id, PertoDoRecrutado, out _, out bool longe) == null)
            {
                Responder(cliente, longe ? "Chega mais perto para conversar." : "...");
                return;
            }
            // (a resposta "Entendi. Boa sorte para vocês." já saiu na conversa; só a recusa volta)
            if (!r.Dispensar(id)) Responder(cliente, "Agora não dá.");
        }

        [Rpc(SendTo.Server)]
        void ConversaDoRecrutadoRpc(ushort id, bool comecou, RpcParams parametros = default)
        {
            ulong cliente = parametros.Receive.SenderClientId;
            var s = RecrutadoPerto(cliente, id, comecou ? PertoDoRecrutado : PertoParaFecharAConversa, out var jogador, out _);
            if (s == null || jogador == null) return;
            // (quem dorme responde "Hã?... Fala baixo" e continua deitado: a conversa não o levanta)
            if (comecou && s.Atividade == AtividadeDoNpc.Dormindo) return;
            if (comecou) s.ComecarAConversa(jogador);
            else s.AcabarAConversa(jogador);
        }

        // no anfitrião: o corpo vivo do recrutado com esta ficha a até 'perto' m do jogador de quem pediu. Null: não achou
        // (longe: achou, mas mais longe)
        Sobrevivente RecrutadoPerto(ulong clienteId, ushort id, float perto, out JogadorRede jogador, out bool longe)
        {
            jogador = null;
            longe = false;
            if (id == 0 || NetworkManager == null || !NetworkManager.ConnectedClients.TryGetValue(clienteId, out var cliente) || cliente.PlayerObject == null)
                return null;
            jogador = cliente.PlayerObject.GetComponent<JogadorRede>();
            var onde = cliente.PlayerObject.transform.position;
            foreach (var s in Sobrevivente.Todos)
            {
                if (s == null || !s.IsSpawned || s.Morto || s.Partindo || s.Identidade.Value.papel != PapelDoSobrevivente.Recrutado || s.FichaNaRede != id) continue;
                if ((s.transform.position - onde).sqrMagnitude > perto * perto)
                {
                    longe = true;
                    continue;
                }
                return s;
            }
            return null;
        }

        // ------------------------------------------------------------------ o save (só no anfitrião; SobreviventesDoMundo.ParteB.cs chama)

        partial void CopiarOsRecrutados(Salvar.MundoSalvo m)
        {
            var r = RefugioDoMundo.Instancia;
            if (r != null) r.CopiarOsRecrutadosParaOSave(m);
        }

        partial void RestaurarOsRecrutados(Salvar.MundoSalvo m)
        {
            var r = RefugioDoMundo.Instancia;
            if (r != null) r.GuardarOsRecrutados(m);
        }
    }
}
