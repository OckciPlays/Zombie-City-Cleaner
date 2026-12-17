using System.Collections;
using System.Text;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (15/12/2026, a Parte C, lote 3, onda 2: o F12, o projeto 19) As ações 200–206 da aba "Lugares" do F1: a arena da pedreira.
    /// Todas no anfitrião (o TesteDosLugaresRpc); o aviso fica null nas ações que não são deste módulo.
    /// <list type="bullet">
    /// <item>200 luta agora (o ComecarALuta: ignora a hora e as noites); 201 pular a fase; 202 soltar a corrente;</item>
    /// <item>203 matar o chefe da arena (o troféu pela regra); 204 ir ao mirante (no piso, olhando pela luneta);</item>
    /// <item>205 30 Ocos no fosso (no fundo, longe do chefe; o log conta a cada 10 s por 3 min quantos acima de −14 m);</item>
    /// <item>206 ir ao fundo do fosso, longe do chefe (o teste da saída pela jaula 2 e a escada).</item>
    /// </list>
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void AcaoDoF12(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao < 200 || acao > 209) return;
            var ped = PedreiraDoMundo.Instancia;
            if (ped == null || !ped.Pedreira(out var l, out var estado))
            {
                aviso = "Sem a pedreira neste mapa (ou sem o lugar no registro).";
                return;
            }
            int indice = l.Indice;
            var zm = ZombieManager.Instancia;
            switch (acao)
            {
                case 200: aviso = ped.LutaAgora(); break;
                case 201: aviso = ped.PularAFaseDaArena(); break;
                case 202:
                    aviso = zm != null && zm.IsSpawned ? zm.ArrebentarACorrenteDaArena(indice, "ação 202") : "Sem os zumbis nesta partida.";
                    break;
                case 203:
                    aviso = zm != null && zm.IsSpawned ? zm.MatarOChefeDaArena(indice) : "Sem os zumbis nesta partida.";
                    break;
                case 204:
                {
                    if (!IsOwner) { aviso = "O teleporte da aba Lugares só vale para o jogador do anfitrião."; break; }
                    if (!DesenhoDaArena.MiranteNoMundo(l, out var piso, out float giro)) { aviso = "Sem o Lakewood nesta cena."; break; }
                    var passageiro = GetComponent<PassageiroDoCarro>();
                    if (passageiro != null) passageiro.Soltar();
                    // no piso do mirante, atrás da luneta, olhando o fosso; a luneta abre 3 quadros depois (o pé já no lugar)
                    var olhar = DesenhoDaArena.EstacaNoMundo(l) - piso;
                    float yaw = olhar.x * olhar.x + olhar.z * olhar.z > 0.01f ? Mathf.Atan2(olhar.x, olhar.z) * Mathf.Rad2Deg : giro;
                    Movimento.Teleportar(piso + Vector3.up * 0.3f, yaw);
                    StartCoroutine(AbrirALunetaDoMirante());
                    aviso = $"No mirante (6 m), na luneta: o fosso a {olhar.magnitude:0} m; a pedreira {estado} (E, o clique direito ou andar saem).";
                    break;
                }
                case 205:
                {
                    if (zm == null || !zm.IsSpawned) { aviso = "Sem os zumbis nesta partida."; break; }
                    int nasceram = zm.OcosNoFosso(DesenhoDaArena.NoMundo(l, DesenhoDaArena.FundoLongeDoChefe), 30);
                    ped.ContarOFossoPor(180f);
                    aviso = $"{nasceram} Ocos no fundo do fosso (longe do chefe); o log conta a cada 10 s, por 3 min, quantos passam de −14 m.";
                    break;
                }
                case 206:
                {
                    if (!IsOwner) { aviso = "O teleporte da aba Lugares só vale para o jogador do anfitrião."; break; }
                    var ponto = DesenhoDaArena.NoMundo(l, DesenhoDaArena.FundoLongeDoChefe);
                    var jaula = DesenhoDaArena.NoMundo(l, DesenhoDaArena.Jaula(1).meio);
                    var d = jaula - ponto;
                    var passageiro = GetComponent<PassageiroDoCarro>();
                    if (passageiro != null) passageiro.Soltar();
                    Movimento.Teleportar(ponto + Vector3.up * 0.3f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                    aviso = "No fundo do fosso, longe do chefe, olhando a jaula 2 (a saída: a escada do gladiador). Um jogador no fundo arrebenta a corrente.";
                    break;
                }
                default: aviso = $"A ação {acao} não existe (o F12 tem a 200 a 206)."; break;
            }
        }

        // a ação 204: a luneta do mirante abre no jogador local, com o pé já no piso
        IEnumerator AbrirALunetaDoMirante()
        {
            for (int i = 0; i < 3; i++) yield return null;
            var luneta = Object.FindAnyObjectByType<LunetaNaMira>();
            var arma = GetComponent<ArmaJogador>();
            if (luneta == null || arma == null)
            {
                Debug.Log("[Arena] a ação 204: a luneta ainda não está montada (a peça do mirante monta a 300 m).");
                yield break;
            }
            luneta.Abrir(arma);
        }

        partial void LinhasDoF12(StringBuilder sb)
        {
            var ped = PedreiraDoMundo.Instancia;
            if (ped == null || !IsServer) return;
            sb.Append(ped.LinhaDaArena()).Append('\n');
        }

        partial void SecaoDoF12(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            GUI.Label(new Rect(x, y, w, 20 * u), "Pedreira: a arena (200–206)", _texto);
            y += 22 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Luta agora (200)", _botao)) TesteDosLugaresRpc(200, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Pular a fase (201)", _botao)) TesteDosLugaresRpc(201, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Soltar a corrente (202)", _botao)) TesteDosLugaresRpc(202, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Matar o chefe da arena (203)", _botao)) TesteDosLugaresRpc(203, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir ao mirante (204)", _botao)) TesteDosLugaresRpc(204, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "30 Ocos no fosso (205)", _botao)) TesteDosLugaresRpc(205, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir ao fundo do fosso (206)", _botao)) TesteDosLugaresRpc(206, 0);
            y += 34 * u;
        }
    }
}
