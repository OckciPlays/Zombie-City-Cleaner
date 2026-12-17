using System.Collections.Generic;
using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10b, o projeto 19) As ações 180–188 da aba "Lugares" do F1: os zumbis e o saque do Fort
    /// Crowley. O n é o setor (1 a 5; fora disso, o setor mais perto de quem pediu). Todas no anfitrião (o TesteDosLugaresRpc);
    /// o aviso fica null nas ações que não são deste módulo.
    /// <list type="bullet">
    /// <item>180 limpar o setor n (o "CLEAR"); 181 o reforço do setor n hoje; 182 sortear 20 caixotes de armas (o teste no papel);</item>
    /// <item>185 os soldados a 100 m; 186 um soldado a 8 m, de frente; 187 o chefe do heliponto e os do mundo; 188 as vagas do setor n.</item>
    /// </list>
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        /// <summary>As sementes de teste da ação 182 (20 caixotes de armas).</summary>
        const int CaixotesDeTeste = 20, SementeDosCaixotesDeTeste = 0x0F07C5;

        partial void AcaoDoF10b(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao < 180 || acao > 189) return;
            if (acao == 182)
            {
                aviso = SortearCaixotesDeArmas();
                return;
            }
            var zm = ZombieManager.Instancia;
            if (zm == null || !zm.IsSpawned)
            {
                aviso = "Sem os zumbis nesta partida.";
                return;
            }
            Vector3 pes = quem != null ? quem.transform.position : transform.position;
            Vector3 frente = quem != null ? quem.transform.forward : transform.forward;
            switch (acao)
            {
                case 180: aviso = zm.LimparOSetor(SetorDoF10b(n, pes)); break;
                case 181: aviso = zm.ReforcoDoSetorHoje(SetorDoF10b(n, pes)); break;
                case 185: aviso = zm.SoldadosPerto(pes, 100f); break;
                case 186: aviso = zm.SoldadoNaFrente(pes, frente); break;
                case 187: aviso = zm.ChefeDoHeliponto(); break;
                case 188: aviso = zm.VagasDoSetor(SetorDoF10b(n, pes)); break;
                default: aviso = $"A ação {acao} não existe (o F10b tem a 180, 181, 182 e 185–188)."; break;
            }
        }

        // (12/12/2026, o juntar da onda 1) o "vazia" da ação 176 do F10a: a mesma conta do JogadorRede.ParteC ao abrir a caixa
        static partial void VaziaDaCaixaDoForte(int unidade, int semente, ref int vazia) => vazia = SaqueDoLugar.AbreVazia(unidade, semente) ? 1 : 0;

        // o setor n (1 a 5) ou, fora disso, o mais perto de quem pediu
        static LugarDaParteC SetorDoF10b(int n, Vector3 pes)
        {
            if (n >= 1 && n <= DesenhoDoLote3.QuantosSetores) return ZumbisDoLugarC.SetorDoForte(n);
            return ZumbisDoLugarC.SetorMaisPerto(OrigemDeLakewood.NoMapa(new Vector2(pes.x, pes.z)));
        }

        // 182: 20 caixotes de armas pelas sementes de teste, sem a regra da caixa vazia (as vazias contadas à parte): as armas, as
        // longas e as caixas de munição, uma linha por caixote no log (o teste no papel do Docs/33: ~10 armas, ~1,5 munição cada)
        static string SortearCaixotesDeArmas()
        {
            var sb = new StringBuilder();
            var lista = new List<ItemDoSaque>();
            var porArma = new Dictionary<string, int>();
            int armas = 0, longas = 0, municoes = 0, balas = 0, vazias = 0;
            for (int k = 0; k < CaixotesDeTeste; k++)
            {
                int semente = SementeDosCaixotesDeTeste ^ (k * 7919);
                lista.Clear();
                SaqueDoLugar.SortearOCaixoteDeArmas(semente, lista);
                bool vazia = SaqueDoLugar.AbreVazia(PontoDeMovel.MilitarForte, semente);
                if (vazia) vazias++;
                var partes = new List<string>();
                foreach (var it in lista)
                {
                    var c = SaqueDoLugar.DoCatalogo(it.nome);
                    bool arma = c != null && (c.especie & (EspecieDoSaque.ArmaCurta | EspecieDoSaque.ArmaLonga)) != 0;
                    if (arma)
                    {
                        armas++;
                        if ((c.especie & EspecieDoSaque.ArmaLonga) != 0) longas++;
                        porArma[it.nome] = porArma.TryGetValue(it.nome, out int q) ? q + 1 : 1;
                        partes.Add($"{it.nome} (desgaste {it.desgaste}, o pente {it.pente:0.00})");
                    }
                    else
                    {
                        municoes++;
                        balas += it.qtd;
                        partes.Add($"{it.nome} ({it.qtd})");
                    }
                }
                sb.Append($"\n  {k + 1}. a semente {semente}: {(partes.Count > 0 ? string.Join(" + ", partes) : "nada")}{(vazia ? " (pela regra dos 25%, abriria vazia)" : "")}");
            }
            var resumo = new StringBuilder();
            foreach (var kv in porArma) resumo.Append(resumo.Length > 0 ? ", " : "").Append($"{kv.Key} {kv.Value}");
            string texto = $"{CaixotesDeTeste} caixotes de armas: {armas} armas ({longas} longas{(resumo.Length > 0 ? $"; {resumo}" : "")}), {municoes} caixas de munição "
                + $"({municoes / (float)CaixotesDeTeste:0.0} por caixote, {balas} balas); {vazias} abririam vazios pela regra";
            Debug.Log($"[Setor] caixa: {texto}:{sb}");
            return texto + ". O resto no log.";
        }

        partial void LinhasDoF10b(StringBuilder sb)
        {
            var zm = ZombieManager.Instancia;
            if (zm == null || !zm.IsSpawned || !zm.IsServer) return;
            string linha = zm.LinhaDoForte();
            if (!string.IsNullOrEmpty(linha)) sb.Append(linha).Append('\n');
        }

        partial void SecaoDoF10b(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int n = NDosLugares;
            string setor = n >= 1 && n <= DesenhoDoLote3.QuantosSetores ? $"S{n}" : "o setor perto";
            GUI.Label(new Rect(x, y, w, 20 * u), "Forte: os zumbis e o saque (180–188)", _texto);
            y += 22 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"Limpar {setor} (180)", _botao)) TesteDosLugaresRpc(180, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), $"Reforço {setor} hoje (181)", _botao)) TesteDosLugaresRpc(181, n);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "20 caixotes de armas (182)", _botao)) TesteDosLugaresRpc(182, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Soldados a 100 m (185)", _botao)) TesteDosLugaresRpc(185, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Soldado na frente (186)", _botao)) TesteDosLugaresRpc(186, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Chefe do heliponto (187)", _botao)) TesteDosLugaresRpc(187, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"Vagas de {setor} (188)", _botao)) TesteDosLugaresRpc(188, n);
            y += 34 * u;
        }
    }
}
