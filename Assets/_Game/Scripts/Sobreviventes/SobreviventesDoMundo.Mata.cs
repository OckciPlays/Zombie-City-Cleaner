using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// A rede e o save dos acampamentos da mata (10/12/2026, a Parte B do Docs/32: a etapa 5). O SobreviventesDoMundo já
    /// está na cena e na rede: os pedidos da conversa (entregar, limpar, a dica) vêm por aqui, o anfitrião confere se quem
    /// pede está a até 5 m de uma pessoa viva do acampamento, e a resposta volta só para ele (o Responder). O
    /// AcampamentosDaMata (o MonoBehaviour do mesmo objeto) é posto pelo PorAMata, no Awake.
    /// </summary>
    public partial class SobreviventesDoMundo
    {
        const float PertoParaFalarNaMata = 5f;

        partial void PorAMata()
        {
            if (GetComponent<AcampamentosDaMata>() == null) gameObject.AddComponent<AcampamentosDaMata>();
        }

        // ------------------------------------------------------------------ os pedidos da conversa (de qualquer máquina)

        public void PedirEntregaNaMata(int a)
        {
            if (IsSpawned && a >= 0 && a <= byte.MaxValue) EntregaNaMataRpc((byte)a);
        }

        public void PedirLimparNaMata(int a)
        {
            if (IsSpawned && a >= 0 && a <= byte.MaxValue) LimparNaMataRpc((byte)a);
        }

        public void PedirDicaNaMata(int a)
        {
            if (IsSpawned && a >= 0 && a <= byte.MaxValue) DicaNaMataRpc((byte)a);
        }

        [Rpc(SendTo.Server)]
        void EntregaNaMataRpc(byte a, RpcParams parametros = default)
        {
            var m = AcampamentosDaMata.Instancia;
            if (!RegrasDaParteB.Ligada || m == null) return;
            ulong cliente = parametros.Receive.SenderClientId;
            var inv = QuemFalaNaMata(cliente, a, out var j, out var perto);
            if (inv == null) return;
            Responder(cliente, m.Entregar(a, j, inv, perto));
        }

        [Rpc(SendTo.Server)]
        void LimparNaMataRpc(byte a, RpcParams parametros = default)
        {
            var m = AcampamentosDaMata.Instancia;
            if (!RegrasDaParteB.Ligada || m == null) return;
            ulong cliente = parametros.Receive.SenderClientId;
            if (QuemFalaNaMata(cliente, a, out var j, out _) == null) return;
            Responder(cliente, m.ComecarALimpar(a, j));
        }

        [Rpc(SendTo.Server)]
        void DicaNaMataRpc(byte a, RpcParams parametros = default)
        {
            var m = AcampamentosDaMata.Instancia;
            if (!RegrasDaParteB.Ligada || m == null) return;
            ulong cliente = parametros.Receive.SenderClientId;
            if (QuemFalaNaMata(cliente, a, out _, out _) == null) return;
            Responder(cliente, m.DarDica(a));
        }

        // quem pede: o inventário dele, se está a até 5 m de uma pessoa viva do acampamento (o molde do QuemFala do carro)
        InventarioJogador QuemFalaNaMata(ulong clienteId, int a, out JogadorRede jogador, out Sobrevivente maisPerto)
        {
            jogador = null;
            maisPerto = null;
            var m = AcampamentosDaMata.Instancia;
            if (m == null || NetworkManager == null) return null;
            if (!NetworkManager.ConnectedClients.TryGetValue(clienteId, out var cliente) || cliente.PlayerObject == null) return null;
            var g = m.GrupoDe(a);
            if (g == null) return null;
            var onde = cliente.PlayerObject.transform.position;
            float menor = PertoParaFalarNaMata;
            foreach (var s in g.membros)
            {
                if (s == null || s.Morto) continue;
                float d = Vector3.Distance(s.transform.position, onde);
                if (d >= menor) continue;
                menor = d;
                maisPerto = s;
            }
            if (maisPerto == null) return null;
            jogador = cliente.PlayerObject.GetComponent<JogadorRede>();
            return cliente.PlayerObject.GetComponent<InventarioJogador>();
        }

        // ------------------------------------------------------------------ o save (só no anfitrião)

        partial void CopiarAMata(Salvar.MundoSalvo m)
        {
            var lista = ListaDaMata;
            if (m == null || lista == null || lista.Count == 0) return;   // (desligado: nada a gravar; o save de antes fica)
            if (m.acampamentosDaMata == null) m.acampamentosDaMata = new List<Salvar.AcampamentoDaMataSalvo>();
            m.acampamentosDaMata.Clear();
            foreach (var a in lista)
            {
                // o "Limpar" em andamento volta ao pedido (a horda não fica no save)
                int estado = a.estado == (byte)EstadoDaMata.Limpando ? (int)EstadoDaMata.Pedindo : a.estado;
                m.acampamentosDaMata.Add(new Salvar.AcampamentoDaMataSalvo
                {
                    centro = a.centro, giro = a.giro, desde = a.desde, semente = a.semente, tipo = a.tipo, pessoas = a.pessoas,
                    estado = estado, mortos = a.mortos, saidos = a.saidos, pedido = a.pedido, item = (int)a.item, quantos = a.quantos,
                    dica = a.dica, descoberto = a.descoberto,
                });
            }
        }

        partial void RestaurarAMata(Salvar.MundoSalvo m)
        {
            var salvos = m != null ? m.acampamentosDaMata : null;   // (o save antigo não tem a lista: null ou vazia, e sorteia)
            if (salvos == null || salvos.Count == 0) return;
            var lista = new List<AcampamentoDaMata>(salvos.Count);
            foreach (var s in salvos)
            {
                if (s == null) continue;
                lista.Add(new AcampamentoDaMata
                {
                    centro = s.centro, giro = s.giro, desde = s.desde, semente = s.semente,
                    tipo = (byte)Mathf.Clamp(s.tipo, 0, (int)TipoDaMata.Fugitivos),
                    pessoas = (byte)Mathf.Clamp(s.pessoas, 2, 4),
                    estado = (byte)Mathf.Clamp(s.estado, 0, (int)EstadoDaMata.Vazio),
                    mortos = (byte)Mathf.Clamp(s.mortos, 0, 255),
                    saidos = (byte)Mathf.Clamp(s.saidos, 0, 255),
                    pedido = (byte)Mathf.Clamp(s.pedido, 0, (int)TipoDePedido.Limpar),
                    item = (Item)s.item,
                    quantos = (byte)Mathf.Clamp(s.quantos, 0, 255),
                    dica = (byte)(s.dica != 0 ? 1 : 0),
                    descoberto = (byte)(s.descoberto != 0 ? 1 : 0),
                });
            }
            if (lista.Count == 0) return;
            // (11/12/2026, a Parte C, lote 1: o C5; o projeto, 13.4) o acampamento que ficou dentro de um lugar da Parte C (a caixa
            // dele mais 80 m: um save de antes das 8 fazendas) é sorteado de novo, com o estado inicial
            AcampamentosDaMata.ForaDosLugares(lista);
            var acampamentos = AcampamentosDaMata.Instancia;
            if (acampamentos != null) acampamentos.GuardarDoSave(lista);
            else Debug.LogWarning("[Mata] O save tem acampamentos da mata, mas o AcampamentosDaMata não está no objeto do mundo.");
        }
    }
}
