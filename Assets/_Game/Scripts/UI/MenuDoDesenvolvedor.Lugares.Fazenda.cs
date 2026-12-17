using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 1: o C3) A parte do C3 na aba "Lugares" do F1 (a seção 17 do projeto): a linha do
    /// milharal, do espantalho e dos moinhos; as ações 30 (a frente da casa da Sullivan), 31 (o meio do milharal dela,
    /// agachado), 32 (a 15 m do espantalho, olhando para ele), 33 (acorda ou prende o espantalho), 34 (n Ocos no milharal mais
    /// perto), 35 (o milharal mais perto: alto/colhido/queimado/desligado, só na sessão), 36 (o moinho mais perto para ou
    /// gira), 37 (o rastejante do trator agora), 38 (a n m do silo da Sullivan, 400 por padrão, olhando para ele) e 39 (a
    /// régua da fazenda: 20 s). Os teleportes valem para o jogador do anfitrião; o 35, o 36 e o 39 mexem no que se vê na
    /// máquina do anfitrião.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        static readonly string[] NomesDoMilharal = { "alto", "colhido", "queimado", "desligado" };

        partial void LinhasDosLugaresFazenda(StringBuilder sb)
        {
            var mi = MilharalDoMundo.Instancia;
            sb.Append(mi != null ? mi.Linha() : "Milharal: sem o MilharalDoMundo nesta cena").Append('\n');
            var pe = PoseDoEspantalho.Instancia;
            int girando = 0;
            foreach (var g in GiraDoMoinho.Todos) if (g != null && g.Girando) girando++;
            sb.Append($"Espantalho: postes {(pe != null ? pe.Postes : 0)}, com o Oco {(pe != null ? pe.ComOco : 0)}; moinhos {GiraDoMoinho.Todos.Count} (girando {girando})\n");
        }

        partial void SecaoDosLugaresFazenda(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int n = NDosLugares;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Frente da Sullivan", _botao)) TesteDosLugaresRpc(30, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "No milho, agachado", _botao)) TesteDosLugaresRpc(31, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ver o espantalho", _botao)) TesteDosLugaresRpc(32, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Acorda/prende", _botao)) TesteDosLugaresRpc(33, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"{Mathf.Clamp(n, 1, 30)} Ocos no milho", _botao)) TesteDosLugaresRpc(34, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), $"Milho {NomesDoMilharal[Mathf.Clamp(n, 0, 3)]}", _botao)) TesteDosLugaresRpc(35, n);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Moinho para/gira", _botao)) TesteDosLugaresRpc(36, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Rastejante agora", _botao)) TesteDosLugaresRpc(37, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"A {(n > 0 ? n : 400)} m do silo", _botao)) TesteDosLugaresRpc(38, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Régua da fazenda", _botao)) TesteDosLugaresRpc(39, 0);
            y += 34 * u;
        }

        partial void AcaoDosLugaresFazenda(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            string meu;
            switch (acao)
            {
                case 30: meu = IrAFrenteDaSullivan(); break;
                case 31: meu = IrAoMilharal(); break;
                case 32: meu = VerOEspantalho(); break;
                case 33: meu = AcordarOuPrender(); break;
                case 34: meu = OcosNoMilho(n, quem); break;
                case 35: meu = MilharalForcado(n, quem); break;
                case 36: meu = MoinhoParaOuGira(quem); break;
                case 37: meu = RastejanteAgora(); break;
                case 38: meu = IrAoSilo(n > 0 ? n : 400); break;
                case 39: meu = MilharalDoMundo.Instancia != null ? MilharalDoMundo.Instancia.ComecarARegua(20f) : "Sem o MilharalDoMundo nesta cena."; break;
                default: return;
            }
            aviso = string.IsNullOrEmpty(aviso) ? meu : $"{aviso}; {meu}";
        }

        // a Sullivan (a Farm 1) no registro, e o lote da casa dela
        LugarDaParteC Sullivan(out ChaoDeLakewood chao)
        {
            chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null) return null;
            foreach (var l in chao.Lugares)
                if (l.Tipo == TipoDoLugarC.Fazenda && l.Numero == 1) return l;
            return null;
        }

        static LoteDoMapa LoteDoLugar(ChaoDeLakewood chao, LugarDaParteC l, int qual)
        {
            if (chao == null || l == null || l.Lotes == null || l.Lotes.Length <= qual) return null;
            int i = l.Lotes[qual];
            return i >= 0 && i < chao.TodosOsLotes.Count ? chao.TodosOsLotes[i] : null;
        }

        Vector3 NoMundoDoMapa(ChaoDeLakewood chao, Vector2 m) => OrigemDeLakewood.NoMundo(new Vector3(m.x, chao.Altura(m.x, m.y), m.y));

        // a ação 30
        string IrAFrenteDaSullivan()
        {
            var l = Sullivan(out var chao);
            if (l == null) return "A Sullivan não está no registro (o menu do Editor, \"Docs 33: as 8 fazendas\", ainda não rodou?).";
            var casa = LoteDoLugar(chao, l, 0);
            if (casa == null) return "A Sullivan sem o lote da casa.";
            string aviso = null;
            if (!IrNoMapaDosLugares(casa.MeioDaFrente + casa.Frente * 10f, casa.meio, ref aviso)) return aviso;
            return $"na frente da casa d{l.NaFrase}, a 10 m da beira do lote";
        }

        // a ação 31
        string IrAoMilharal()
        {
            var l = Sullivan(out _);
            if (l == null || !MilharalDoMundo.MeioDoMilharal(l, out var meio)) return "A Sullivan (ou o milharal dela) não está no registro.";
            string aviso = null;
            if (!IrNoMapaDosLugares(meio, meio + l.EixoV * 10f, ref aviso)) return aviso;
            var mov = Movimento;
            bool abaixou = mov != null && mov.PedirAbaixar(true);
            return $"no meio do milharal d{l.NaFrase}{(abaixou ? ", agachado" : " (não abaixou)")}";
        }

        // a ação 32
        string VerOEspantalho()
        {
            var l = Sullivan(out _);
            if (l == null || !LugaresNaCena.PosteDoEspantalhoNoPar(l, out var uv, out _)) return "A Sullivan (ou o poste do espantalho) não está no registro.";
            var a = KitDaFazenda.Arranjo(l.Desenho);
            var paraACasa = (a.Casa - uv).normalized;
            var poste = l.DoPar(uv);
            string aviso = null;
            if (!IrNoMapaDosLugares(l.DoPar(uv + paraACasa * 15f), poste, ref aviso)) return aviso;
            return "a 15 m do espantalho, olhando para ele (do lado da casa)";
        }

        // a ação 33: o espantalho preso solta; sem ele, um Oco novo é preso no poste da Sullivan
        static string AcordarOuPrender()
        {
            var zm = ZombieManager.Instancia;
            if (zm == null) return "Sem o ZombieManager nesta cena.";
            foreach (var z in zm.Ativos)
                if (z != null && z.Preso && z.ModoPreso == Zumbi.Espantalho)
                {
                    z.SoltarSePreso("F1 (a ação 33)");
                    return "o espantalho acordou (solto do poste)";
                }
            var lw = LakewoodNaCena.Instancia;
            LugarDaParteC l = null;
            if (lw != null && lw.ChaoNoMapa != null)
                foreach (var x in lw.ChaoNoMapa.Lugares)
                    if (x.Tipo == TipoDoLugarC.Fazenda && x.Numero == 1) { l = x; break; }
            if (l == null || !LugaresNaCena.PosteDoEspantalho(l, out var poste, out float giro)) return "Sem o poste do espantalho (a Sullivan não está no registro).";
            var rot = Quaternion.Euler(0f, giro, 0f);
            var ponto = poste + rot * KitDaFazenda.PeDoOcoNoPoste;
            var z0 = MaisPertoLivre(zm, ponto, 1f);
            if (z0 == null)
            {
                if (!zm.CriarUm(ponto, giro + 180f, false)) return "O Oco não nasceu no poste (sem NavMesh perto dele ainda?).";
                z0 = MaisPertoLivre(zm, ponto, 3f);
            }
            if (z0 == null) return "O Oco nasceu, mas não foi achado perto do poste.";
            z0.Prender(Zumbi.Espantalho, ponto, giro + 180f);
            return "um Oco preso no poste do espantalho";
        }

        // o zumbi ativo, não preso e vivo, mais perto do ponto (até 'ate' m)
        static Zumbi MaisPertoLivre(ZombieManager zm, Vector3 ponto, float ate)
        {
            Zumbi melhor = null;
            float d = ate;
            foreach (var z in zm.Ativos)
            {
                if (z == null || z.Morto || z.Preso) continue;
                float dz = Vector3.Distance(z.transform.position, ponto);
                if (dz <= d) { d = dz; melhor = z; }
            }
            return melhor;
        }

        // a fazenda com milharal mais perto do jogador
        LugarDaParteC FazendaComMilhoPerto(Vector3 p, out ChaoDeLakewood chao)
        {
            chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null) return null;
            var aqui = OrigemDeLakewood.NoMapa(new Vector2(p.x, p.z));
            LugarDaParteC melhor = null;
            float d = float.MaxValue;
            foreach (var l in chao.Lugares)
            {
                if (l.Tipo != TipoDoLugarC.Fazenda || l.Milharal.width <= 0f) continue;
                float dl = Vector2.Distance(aqui, l.DoPar(l.Milharal.center));
                if (dl < d) { d = dl; melhor = l; }
            }
            return melhor;
        }

        // a ação 34
        string OcosNoMilho(int n, JogadorRede quem)
        {
            var zm = ZombieManager.Instancia;
            if (zm == null) return "Sem o ZombieManager nesta cena.";
            if (quem == null) return "Sem o jogador que pediu.";
            var l = FazendaComMilhoPerto(quem.transform.position, out var chao);
            if (l == null) return "Nenhum milharal no registro.";
            n = Mathf.Clamp(n, 1, 30);
            var r = l.Milharal;
            int feitos = 0;
            for (int k = 0; k < n * 3 && feitos < n; k++)
            {
                var uv = new Vector2(Random.Range(r.xMin + 1f, r.xMax - 1f), Random.Range(r.yMin + 1f, r.yMax - 1f));
                if (zm.CriarUm(NoMundoDoMapa(chao, l.DoPar(uv)), Random.Range(0f, 360f), false)) feitos++;
            }
            return $"{feitos} de {n} Ocos no milharal d{l.NaFrase}";
        }

        // a ação 35
        static string MilharalForcado(int n, JogadorRede quem)
        {
            var mi = MilharalDoMundo.Instancia;
            if (mi == null) return "Sem o MilharalDoMundo nesta cena.";
            return mi.Forcar(quem != null ? quem.transform.position : Vector3.zero, Mathf.Clamp(n, 0, 3));
        }

        // a ação 36
        static string MoinhoParaOuGira(JogadorRede quem)
        {
            var g = GiraDoMoinho.MaisPerto(quem != null ? quem.transform.position : Vector3.zero, out float d);
            if (g == null) return "Nenhum moinho na cena (a obra do celeiro monta a até ~200 m).";
            g.ParadoNoTeste = !g.ParadoNoTeste;
            return $"o moinho a {d:0} m {(g.Girando ? "girando" : g.ParadoNoTeste ? "parado" : "parado (a fazenda queimada)")}";
        }

        // a ação 37: o rastejante ao lado do trator da Sullivan (o ponto da vaga 1), já preso
        string RastejanteAgora()
        {
            var zm = ZombieManager.Instancia;
            if (zm == null) return "Sem o ZombieManager nesta cena.";
            var l = Sullivan(out var chao);
            if (l == null) return "A Sullivan não está no registro.";
            var a = KitDaFazenda.Arranjo(l.Desenho);
            if (!a.TemTrator) return "A Sullivan sem trator.";
            // (o mesmo ponto do ZumbisDoLugarC: o lado +x do trator, 1,1 m, a cabeça para fora)
            float g = a.GiroDoTrator * Mathf.Deg2Rad, c = Mathf.Cos(g), s = Mathf.Sin(g);
            var lado = new Vector2(c, -s);
            var ponto = NoMundoDoMapa(chao, l.DoPar(a.Trator + lado * 1.1f));
            float giro = l.GiroDoPar + a.GiroDoTrator + 90f;
            if (!zm.CriarUm(ponto, giro, false)) return "O Oco não nasceu ao lado do trator (sem NavMesh perto dele ainda?).";
            var z = MaisPertoLivre(zm, ponto, 3f);
            if (z == null) return "O Oco nasceu, mas não foi achado perto do trator.";
            z.Prender(Zumbi.Rastejante, ponto, giro);
            return "o rastejante ao lado do trator d" + l.NaFrase + " (sem a vaga: só o teste)";
        }

        // a ação 38
        string IrAoSilo(int dist)
        {
            var l = Sullivan(out _);
            if (l == null) return "A Sullivan não está no registro.";
            var a = KitDaFazenda.Arranjo(l.Desenho);
            if (a.Silos == null || a.Silos.Length == 0) return "A Sullivan sem silo.";
            var silo = l.DoPar(a.Silos[0]);
            string aviso = null;
            if (!IrNoMapaDosLugares(silo - l.EixoV * dist, silo, ref aviso)) return aviso;
            return $"a {dist} m do silo d{l.NaFrase} (do lado da estrada), olhando para ele";
        }
    }
}
