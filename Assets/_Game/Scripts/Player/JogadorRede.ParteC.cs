using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: a seção 8.2 do projeto) O baú e o caixote dos lugares: o dono segurou o E
    /// numa <see cref="CaixaNaMira"/> fechada e o pedido vai ao anfitrião (o molde do RevirarLixoRpc, JogadorRede.Fauna.cs),
    /// que confere quem pediu, a Parte B, a distância, a chave e o lugar; abre o que sobrou, ou marca a caixa como revirada,
    /// sorteia o que vai dentro (<see cref="SaqueDoLugar"/>), guarda num recipiente da caixa (<see cref="TipoDeRecipiente.Caixa"/>,
    /// salvo com as mochilas no chão) e abre a tela do saque na máquina de quem abriu.
    /// </summary>
    public partial class JogadorRede
    {
        /// <summary>A distância máxima (no plano) entre os pés de quem pede e a caixa, m.</summary>
        public const float AlcanceDaCaixa = 3.2f;

        /// <summary>O dono pede para abrir a caixa (no anfitrião, direto; no cliente, o Rpc).</summary>
        public void PedirAbrirCaixa(int chave, Vector3 pos, int unidade, byte forma)
        {
            if (!IsSpawned || unidade < 0 || unidade > ushort.MaxValue) return;
            if (IsServer) AbrirCaixaNoAnfitriao(chave, pos, unidade, forma);
            else AbrirCaixaRpc(chave, pos, (ushort)unidade, forma);
        }

        [Rpc(SendTo.Server)]
        void AbrirCaixaRpc(int chave, Vector3 pos, ushort unidade, byte forma, RpcParams parametros = default)
        {
            if (parametros.Receive.SenderClientId != OwnerClientId) return;
            AbrirCaixaNoAnfitriao(chave, pos, unidade, forma);
        }

        // só no anfitrião
        void AbrirCaixaNoAnfitriao(int chave, Vector3 pos, int unidade, byte forma)
        {
            if (!IsServer) return;
            if (forma > SaqueDoLugar.CaixoteDeArmas) forma = SaqueDoLugar.Bau;   // (12/12/2026, a Parte C, lote 3: o F10b, o caixote de armas é a forma 2)
            if (!RegrasDaParteB.Ligada)
            {
                RecusarACaixa("sem a Parte B");
                return;
            }
            if (float.IsNaN(pos.x) || float.IsNaN(pos.y) || float.IsNaN(pos.z) || float.IsInfinity(pos.x) || float.IsInfinity(pos.z))
            {
                RecusarACaixa("posição");
                return;
            }
            var pes = transform.position;
            float d = Vector2.Distance(new Vector2(pes.x, pes.z), new Vector2(pos.x, pos.z));
            if (d > AlcanceDaCaixa || Mathf.Abs(pes.y - pos.y) > 3f)
            {
                RecusarACaixa($"longe ({d:0.0} m)");
                return;
            }
            var noMapa = OrigemDeLakewood.NoMapa(new Vector2(pos.x, pos.z));
            if (SaqueDoLugar.ChaveDaCaixa(noMapa) != chave)
            {
                RecusarACaixa("chave");
                return;
            }
            var lugar = CaixaNaMira.LugarDaCaixa(noMapa, unidade);
            if (lugar == null && !CaixaNaMira.DoTeste(chave, unidade))
            {
                RecusarACaixa("lugar");
                return;
            }
            if (CaixaNaMira.Saqueada(lugar))
            {
                RecusarACaixa("saqueada");
                return;
            }
            var sdm = SobreviventesDoMundo.Instancia;
            var mochilas = MochilasNoChao.Instancia;
            var inv = Inventario;
            if (sdm == null || mochilas == null || inv == null)
            {
                RecusarACaixa("sem o mundo");
                return;
            }
            // (as caixas reviradas do save entram no primeiro quadro com a Parte B: antes disso, marcar uma se perderia)
            if (!sdm.CaixasAplicadas)
            {
                RecusarACaixa("o save ainda não entrou");
                return;
            }
            // o que sobrou dentro dela abre de novo
            if (mochilas.AcharDaCaixa(chave, out var dentro))
            {
                AbrirSaque(dentro.id);
                return;
            }
            bool caixote = forma != SaqueDoLugar.Bau;   // (F10b: o caixote de armas também é um caixote)
            if (!sdm.MarcarCaixa(chave))
            {
                inv.AvisarDono(caixote ? "Esse caixote já foi revirado: não sobrou nada." : "Esse baú já foi revirado: não sobrou nada.");
                RecusarACaixa("já revirada");
                return;
            }
            var sorteados = new List<ItemDoSaque>();
            int semente = chave ^ (lugar != null ? lugar.Semente : 0x5EED17);
            SaqueDoLugar.SortearACaixa(unidade, forma, semente, sorteados);
            // (F10b) a caixa do forte que abriu vazia pela regra dos 25% (a linha do E depois diz "revirado")
            if (sorteados.Count == 0 && SaqueDoLugar.AbreVazia(unidade, semente)) Debug.Log($"[Setor] caixa {unidade} vazia (arrombada): a chave {chave}, {SaqueDoLugar.NomeDaCaixa(unidade, forma)}.");
            var itens = new List<ItemNaMochila>();
            foreach (var s in sorteados)
            {
                var item = (Loot.Item)s.item;
                if (!Itens.NoJogo(item)) continue;
                int qtd = Itens.EhArma(item) ? Mathf.RoundToInt(s.pente * Itens.QuantidadePadrao(item))
                        : Itens.EmPilha(item) ? Itens.Quantos(item, s.qtd) : Itens.QuantidadePadrao(item);
                itens.Add(new ItemNaMochila { item = item, qtd = (ushort)Mathf.Clamp(qtd, 0, ushort.MaxValue), desgaste = (byte)Mathf.Clamp(s.desgaste, 0, 100) });
            }
            Zombies.ZombieManager.Cheiro(pos, 8f);   // (o cheiro chama os zumbis de perto, como o lixo revirado)
            inv.GanharXp(1, "saque");
            ushort id = itens.Count > 0
                ? mochilas.CriarRecipiente(TipoDeRecipiente.Caixa, chave, pos, 0f, SaqueDoLugar.NomeDaCaixa(unidade, forma), SaqueDoLugar.GradeDa(forma), Loot.Item.Nada, itens)
                : (ushort)0;
            Debug.Log($"[Caixa] {NomeNoLogDaCaixa} abriu a caixa {chave} (unidade {unidade}): {itens.Count} itens.");
            if (id != 0) AbrirSaque(id);
            else inv.AvisarDono(caixote ? "O caixote estava vazio." : "O baú estava vazio.");
        }

        string NomeNoLogDaCaixa => Criado ? Aparencia.Value.nome.ToString() : $"o jogador {OwnerClientId}";

        static void RecusarACaixa(string porque) => Debug.Log($"[Caixa] Pedido recusado: {porque}.");
    }
}
