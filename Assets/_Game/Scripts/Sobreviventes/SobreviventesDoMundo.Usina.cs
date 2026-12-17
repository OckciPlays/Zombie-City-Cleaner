using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (12-13/12/2026, a Parte C, lote 3, onda 2: o F13, o projeto 12.2) O galão no gerador da masmorra da usina, no anfitrião (o
    /// corpo do <c>PorGalaoNoGerador</c> do F0): a gasolina do galão mais cheio da mochila de quem pediu vira tempo de gerador,
    /// 360 s por galão cheio (10 L), na proporção dos litros, somado ao que falta (ou a partir de agora, com ele parado), até
    /// 20 min à frente. O galão fica, vazio ou com a sobra (o mesmo do gerador do refúgio: o TirarDoGalao). Sem galão, o aviso.
    /// </summary>
    public partial class SobreviventesDoMundo
    {
        /// <summary>O aviso de quem não tem galão com gasolina (a lista do E e o anfitrião).</summary>
        public const string SemGalaoNoGerador = "Sem galão.";

        /// <summary>(16/12/2026, o conserto do Play, D3 da usina) A distância horizontal até o pé do gerador da masmorra (sem a usina: longe).</summary>
        public const float AlcanceDoGeradorDaUsina = 5f;

        static bool PertoDoGeradorDaUsina(Vector3 p, out float dist)
        {
            dist = float.PositiveInfinity;
            var lw = ZombieCityCleaner.World.LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            var usina = chao != null ? chao.Usina : null;
            if (usina == null || !usina.Tem) return false;
            var g = ZombieCityCleaner.Mundo.KitDaUsina.GeradorDaMasmorra;
            var pe = ZombieCityCleaner.Mundo.OrigemDeLakewood.NoMundo(usina.NoMundo(ZombieCityCleaner.Mundo.UsinaDeLakewood.L(g.x, usina.PisoDoSalao, -g.z)));
            dist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(pe.x, pe.z));
            return dist <= AlcanceDoGeradorDaUsina;
        }

        partial void PorGalaoNoGerador(ulong quem)
        {
            if (!IsServer || NetworkManager == null) return;
            if (!NetworkManager.ConnectedClients.TryGetValue(quem, out var cliente) || cliente.PlayerObject == null) return;
            var inv = cliente.PlayerObject.GetComponent<InventarioJogador>();
            if (inv == null) return;
            // (16/12/2026, o conserto do Play, D3 da usina) só quem está junto ao gerador da masmorra (o pé dele a até 5 m, na
            // horizontal); o servidor aceitava o galão de qualquer ponto do mapa
            if (!PertoDoGeradorDaUsina(cliente.PlayerObject.transform.position, out float dist))
            {
                Debug.Log($"[Gerador] galão: o cliente {quem} longe do gerador ({dist:0.0} m); recusado.");
                return;
            }
            if (!GalaoDaUsina(inv, out var galao))
            {
                inv.AvisarDono(SemGalaoNoGerador);
                Debug.Log($"[Gerador] galão: o cliente {quem} sem galão com gasolina.");
                return;
            }
            float litros = InventarioJogador.LitrosDe(galao);
            double agora = TempoDaRede, de = System.Math.Max(agora, Lote3.geradorAte);
            double teto = agora + RegrasDoLote3.GeradorNoMaximo;
            if (de >= teto - 1d)
            {
                inv.AvisarDono("O gerador está cheio.");
                return;
            }
            // os litros que cabem até o teto (o resto fica no galão)
            float porLitro = RegrasDoLote3.SegundosPorGalao / Itens.LitrosDoGalao;
            float poe = Mathf.Min(litros, (float)((teto - de) / porLitro));
            if (poe <= 0.01f) return;
            inv.TirarDoGalao(galao.id, poe);
            double ate = de + poe * porLitro;
            MudarOLote3(x => { x.geradorAte = ate; return x; });
            Debug.Log($"[Gerador] galão: até {ate - agora:0} s (+{poe:0.0} L do cliente {quem}; o teto {RegrasDoLote3.GeradorNoMaximo:0} s).");
        }

        /// <summary>
        /// Só no anfitrião (a ação 213 do F1): o gerador da usina ganha 'segundos' (sem galão), a partir do que falta ou de agora,
        /// até o teto. Devolve o texto do aviso.
        /// </summary>
        internal string GeradorSemGalao(float segundos)
        {
            if (!IsServer || !IsSpawned) return "Só no anfitrião.";
            double agora = TempoDaRede, de = System.Math.Max(agora, Lote3.geradorAte);
            double ate = System.Math.Min(de + segundos, agora + RegrasDoLote3.GeradorNoMaximo);
            MudarOLote3(x => { x.geradorAte = ate; return x; });
            string texto = $"O gerador da usina até {ate - agora:0} s (+{segundos:0} s, sem galão; o teto {RegrasDoLote3.GeradorNoMaximo:0} s).";
            Debug.Log("[Gerador] " + texto);
            return texto;
        }

        /// <summary>Quanto falta para o gerador da usina parar (s; 0 parado), em qualquer máquina.</summary>
        public static float GeradorFalta => (float)System.Math.Max(0d, Lote3.geradorAte - TempoDaRede);

        /// <summary>O galão com mais gasolina da mochila (o mesmo do refúgio). Qualquer máquina (a lista do E também usa).</summary>
        public static bool GalaoDaUsina(InventarioJogador inv, out ItemNaMochila galao)
        {
            galao = default;
            if (inv == null || inv.Mochila == null) return false;
            float melhor = 0f;
            var m = inv.Mochila;
            for (int i = 0; i < m.Count; i++)
            {
                var it = m[i];
                if (it.item != Item.Galao || it.desgaste >= 100) continue;
                float l = InventarioJogador.LitrosDe(it);
                if (l > melhor) { melhor = l; galao = it; }
            }
            return melhor > 0.01f;
        }
    }
}
