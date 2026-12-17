using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o C2a) A parte do perigo na aba "Lugares" do F1: os zumbis do lugar. As
    /// ações 10 e 11 (a parte dos zumbis do lugar de teste; as peças, o farol e o Centro são do C2c), 13, 14, 15, 18, 19, 22 e
    /// 23 (o projeto, 17). Cada uma só põe o aviso dela (o Rpc chama os módulos em ordem; os outros não mexem no aviso daqui).
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void LinhasDosLugaresPerigo(StringBuilder sb)
        {
            var zm = ZombieManager.Instancia;
            if (zm == null || !zm.IsSpawned) return;
            sb.Append(zm.LinhaDosLugares()).Append('\n');
        }

        // os botões das ações do C2a, dois por linha (o 10 e o 11 ficam com os botões do C2c, que é o dono do lugar de teste)
        partial void SecaoDosLugaresPerigo(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int n = NDosLugares;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Oco preso à frente", _botao)) TesteDosLugaresRpc(13, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Soltar os presos", _botao)) TesteDosLugaresRpc(14, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Chefe no teste", _botao)) TesteDosLugaresRpc(15, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Lugares esquecem", _botao)) TesteDosLugaresRpc(18, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Matar os do lugar", _botao)) TesteDosLugaresRpc(19, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), $"Reforço em {Mathf.Clamp(n, 0, 60)} dias", _botao)) TesteDosLugaresRpc(22, n);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"Oco passa ({(n > 0 ? Mathf.Clamp(n, 2, 80) : 20)} m)", _botao)) TesteDosLugaresRpc(23, n);
            y += 34 * u;
        }

        partial void AcaoDosLugaresPerigo(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao != 10 && acao != 11 && acao != 13 && acao != 14 && acao != 15 && acao != 18 && acao != 19 && acao != 22 && acao != 23) return;
            var zm = ZombieManager.Instancia;
            if (zm == null || !zm.IsSpawned)
            {
                aviso = "Sem os zumbis nesta partida.";
                return;
            }
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            LugarDaParteC teste = null;
            if (chao != null)
                foreach (var l in chao.Lugares) if (l.Tipo == TipoDoLugarC.Teste) teste = l;
            Vector3 pes = quem != null ? quem.transform.position : transform.position;
            Vector3 frente = quem != null ? quem.transform.forward : transform.forward;
            switch (acao)
            {
                case 10:
                {
                    // o mesmo Centro do C2c: 30 m à frente de quem pediu (o C2c o põe no Teste logo depois desta parte)
                    frente.y = 0f;
                    if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
                    var centro = pes + frente.normalized * 30f;
                    var dados = ChaoDosZumbis.Atual;
                    if (dados != null) centro.y = dados.Altura(centro.x, centro.z);
                    aviso = zm.PedirOTeste(centro, teste);
                    break;
                }
                case 11:
                    aviso = zm.ApagarOTeste(teste);
                    break;
                case 13:
                    aviso = zm.PresoDeTeste(pes, frente);
                    break;
                case 14:
                    aviso = zm.SoltarOsPresos();
                    break;
                case 15:
                    aviso = zm.ChefeNoTeste(teste);
                    break;
                case 18:
                    zm.EsquecerOsLugares();
                    aviso = "Os lugares se esqueceram (povoam de novo; os troféus já dados não voltam).";
                    break;
                case 19:
                case 22:
                {
                    if (chao == null) { aviso = "Sem o Lakewood nesta cena."; break; }
                    var aqui = OrigemDeLakewood.NoMapa(new Vector2(pes.x, pes.z));
                    var l = LugarMaisPerto(chao, aqui, out float d);
                    if (l == null) { aviso = "Nenhum lugar no registro."; break; }
                    aviso = acao == 19 ? zm.MatarOsDoLugar(l.Indice) : zm.MarcarOReforco(l.Indice, n);
                    aviso += $" (a {d:0} m)";
                    break;
                }
                case 23:
                    aviso = zm.AndanteDeTeste(pes, frente, n);
                    break;
            }
        }
    }
}
