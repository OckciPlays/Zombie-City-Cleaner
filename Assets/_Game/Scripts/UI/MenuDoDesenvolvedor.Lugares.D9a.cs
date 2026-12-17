using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D9a, o projeto 19) As ações da pedreira na aba "Lugares" do F1: 140 o alambrado (a
    /// trilha do norte, olhando para dentro), 141 o portão (60 m fora, na Quarry Road), 142 a borda (dentro, na beira norte, o
    /// fogo segurado por 30 s), 144 a volta por fora (12 pontos a 20 m do contorno: o raio para dentro e as árvores perto), 147
    /// o estado da pedreira (Hostil → Vazio → Conquistado → Hostil) e 148 o holofote (23h, a 600 m, olhando para ela). As
    /// outras ações deixam o aviso null.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        /// <summary>A volta por fora (a ação 144): quantos pontos, a distância do contorno, a altura do raio e o raio das árvores (m).</summary>
        public const int PontosDaVolta = 12;
        public const float AfastadoDaVolta = 20f, AlturaDoRaioDaVolta = 1.5f, ArvoresDaVolta = 30f;
        /// <summary>O holofote (a ação 148): a hora e a distância do centro da pedreira (m).</summary>
        public const float HoraDoHolofote = 23f, LongeDoHolofote = 600f;

        partial void AcaoDoD9a(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao != 140 && acao != 141 && acao != 142 && acao != 144 && acao != 147 && acao != 148) return;
            var pedreira = PedreiraDoMundo.Instancia;
            LugarDaParteC l = null;
            EstadoDoLugar estado = EstadoDoLugar.Fechado;
            if (pedreira == null || !pedreira.Pedreira(out l, out estado))
            {
                aviso = "Sem a pedreira (o lugar \"Pedreira\" do registro, o D0) nesta cena.";
                return;
            }
            switch (acao)
            {
                case 140:
                    if (IrNoMapaDosLugares(l.DoPar(KitDaPedreira.Entradas.Trilha), l.DoPar(Vector2.zero), ref aviso))
                        aviso = $"Na trilha do alambrado norte, olhando para dentro (a pedreira {estado}).";
                    break;
                case 141:
                {
                    var fora = KitDaPedreira.PortaoDeAcoNoPar + new Vector2(0f, 60f);
                    if (IrNoMapaDosLugares(l.DoPar(fora), l.DoPar(KitDaPedreira.PortaoDeAcoNoPar), ref aviso))
                        aviso = $"60 m fora do portão de aço (a Quarry Road), olhando para ele (a pedreira {estado}).";
                    break;
                }
                case 142:
                    if (IrNoMapaDosLugares(l.DoPar(KitDaPedreira.Entradas.DentroDoAlambrado), l.DoPar(Vector2.zero), ref aviso))
                    {
                        pedreira.SegurarOFogo(PedreiraDoMundo.FogoSeguradoNoTeste);
                        aviso = $"Dentro, na beira norte: os guardas seguram o fogo por {PedreiraDoMundo.FogoSeguradoNoTeste:0} s.";
                    }
                    break;
                case 144:
                    aviso = VoltaPorFora(l);
                    break;
                case 147:
                {
                    var sdm = SobreviventesDoMundo.Instancia;
                    if (sdm == null)
                    {
                        aviso = "Sem o SobreviventesDoMundo.";
                        break;
                    }
                    var novo = estado == EstadoDoLugar.Hostil ? EstadoDoLugar.Vazio : estado == EstadoDoLugar.Vazio ? EstadoDoLugar.Conquistado : EstadoDoLugar.Hostil;
                    int i = SobreviventesDoMundo.IndiceDoLugar(LugaresDaParteC.NomeDaPedreira);
                    aviso = sdm.MudarOEstado(i, novo)
                        ? $"A pedreira: {estado} → {novo}{(RegrasDaParteC.Ligada ? "" : $" (a Parte C {RegrasDaParteC.PorQue}: nada aparece)")}."
                        : "O estado não mudou (a lista dos lugares ainda não foi enchida, ou fora do anfitrião).";
                    break;
                }
                case 148:
                {
                    var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
                    var c = CicloDoDia.Instancia;
                    if (chao == null || c == null)
                    {
                        aviso = "Sem o Lakewood ou o relógio do mundo.";
                        break;
                    }
                    // o primeiro rumo (a partir do oeste, a Quarry Road) com chão seco a 600 m
                    var centro = l.DoPar(Vector2.zero);
                    var ponto = centro + l.EixoV * LongeDoHolofote;
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * 45f * Mathf.Deg2Rad;
                        var q = centro + (l.EixoV * Mathf.Cos(a) + l.EixoU * Mathf.Sin(a)) * LongeDoHolofote;
                        if (chao.Agua(q.x, q.y, out _, 2f)) continue;
                        ponto = q;
                        break;
                    }
                    if (!IrNoMapaDosLugares(ponto, centro, ref aviso)) break;
                    int d = CicloDoDia.Dia;
                    if (CicloDoDia.Hora >= HoraDoHolofote) d++;
                    c.Definir(HoraDoHolofote, d);
                    aviso = $"Dia {d}, {HoraDoHolofote:00} h, a {LongeDoHolofote:0} m da pedreira olhando para ela: o feixe do farol preto (a pedreira {estado}).";
                    break;
                }
            }
        }

        // a ação 144: 12 pontos a 20 m do contorno, um raio para dentro em cada, até 1,5 m acima do chão do muro (passa do muro);
        // loga os que passam (buracos) e as árvores a menos de 30 m do contorno. (12/12/2026, o TB: o raio era horizontal, a 1,5 m
        // do chão do ponto; onde o chão de fora é 2,4–5,7 m mais alto que o do muro (o sul e o leste) ele passava por cima do muro
        // e dava "PASSOU" sem buraco nenhum: andando contra o muro nesses 4 pontos o jogador ficou barrado)
        string VoltaPorFora(LugarDaParteC l)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null) return "Sem o Lakewood nesta cena.";
            var r = PedreiraDoMundo.Contorno;
            float perimetro = 2f * (r.width + r.height);
            int barrados = 0, passaram = 0, comArvore = 0;
            int mascara = ~((1 << JogadorRede.CamadaJogador) | (1 << JogadorRede.CamadaBracos) | (1 << 2));
            for (int k = 0; k < PontosDaVolta; k++)
            {
                // o ponto no contorno (de (u0, v0) no sentido sul → leste → norte → oeste) e a normal para fora
                float s = (k + 0.5f) * perimetro / PontosDaVolta;
                Vector2 noContorno, fora;
                if (s < r.height) { noContorno = new Vector2(r.xMin, r.yMin + s); fora = Vector2.left; }
                else if ((s -= r.height) < r.width) { noContorno = new Vector2(r.xMin + s, r.yMax); fora = Vector2.up; }
                else if ((s -= r.width) < r.height) { noContorno = new Vector2(r.xMax, r.yMax - s); fora = Vector2.right; }
                else { s -= r.height; noContorno = new Vector2(r.xMax - s, r.yMin); fora = Vector2.down; }
                var uv = noContorno + fora * AfastadoDaVolta;
                var mp = l.DoPar(uv);
                var origem = OrigemDeLakewood.NoMundo(new Vector3(mp.x, chao.Altura(mp.x, mp.y) + AlturaDoRaioDaVolta, mp.y));
                var muroMp = l.DoPar(noContorno);
                var noMuro = OrigemDeLakewood.NoMundo(new Vector3(muroMp.x, chao.Altura(muroMp.x, muroMp.y) + AlturaDoRaioDaVolta, muroMp.y));
                var dir = (noMuro - origem).normalized;
                string lado = fora == Vector2.left ? "sul" : fora == Vector2.up ? "oeste" : fora == Vector2.right ? "norte" : "leste";
                string resultado;
                if (Physics.Raycast(origem, dir, out var hit, AfastadoDaVolta + 8f, mascara, QueryTriggerInteraction.Ignore))
                {
                    barrados++;
                    var pai = hit.collider.transform.parent;
                    resultado = $"barrado a {hit.distance:0.0} m por {(pai != null ? pai.name : hit.collider.transform.root.name)}/{hit.collider.name}";
                }
                else
                {
                    passaram++;
                    resultado = "PASSOU (buraco, ou a peça do lado não está montada)";
                }
                string arvore = "";
                if (ArvoresDoMundo.MaisPerto(noMuro, ArvoresDaVolta, out _, out var pe, out _))
                {
                    comArvore++;
                    arvore = $"; uma árvore a {Vector2.Distance(new Vector2(pe.x, pe.z), new Vector2(noMuro.x, noMuro.z)):0} m do contorno";
                }
                Debug.Log($"[Pedreira] Volta por fora, ponto {k + 1} ({lado}, u {uv.x:0}, v {uv.y:0}): {resultado}{arvore}.");
            }
            return $"A volta por fora: {PontosDaVolta} pontos, {barrados} barrados, {passaram} passaram, {comArvore} com árvore a < {ArvoresDaVolta:0} m do contorno (o log [Pedreira]).";
        }

        partial void LinhasDoD9a(StringBuilder sb)
        {
            var p = PedreiraDoMundo.Instancia;
            if (p != null) sb.Append(p.Resumo()).Append('\n');
        }

        partial void SecaoDoD9a(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Pedreira: alambrado (140)", _botao)) TesteDosLugaresRpc(140, NDosLugares);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Pedreira: portão (141)", _botao)) TesteDosLugaresRpc(141, NDosLugares);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Pedreira: borda (142)", _botao)) TesteDosLugaresRpc(142, NDosLugares);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Volta por fora (144)", _botao)) TesteDosLugaresRpc(144, NDosLugares);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Estado da pedreira (147)", _botao)) TesteDosLugaresRpc(147, NDosLugares);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Holofote, 23h (148)", _botao)) TesteDosLugaresRpc(148, NDosLugares);
            y += 34 * u;
        }
    }
}
