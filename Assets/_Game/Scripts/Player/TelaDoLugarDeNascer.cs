using System.Collections;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Network;
using ZombieCityCleaner.UI;
using ZombieCityCleaner.Video;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A tela do lugar de nascer (10/12/2026, a etapa 2 do Docs/32-Os-Dois-Modos-e-o-Mapa.md, a pedido do Pedro: "uma nova
    /// tela, onde vai aparecer o local de spawn que você deseja. Isso deveria ocorrer também quando morre e você não tem um
    /// lugar de spawn (que seria a cama, ou a base). Ai o mapa seria dividido em regiões e a região que você escolheria daria
    /// um spawn aleatório"). No dono, no jogador local (posta na hora): o mapa do condado (a imagem do M) com as regiões
    /// (<see cref="LugaresDeNascer"/>) e a lista delas ao lado; clicar numa (no mapa ou na lista) escolhe. Ela abre:
    /// <list type="bullet">
    /// <item>na sobrevivência, quando o personagem chega num mundo sem um lugar salvo nele (o anfitrião avisa:
    /// <see cref="MundoDeLakewood.VigiarOsQueChegam"/>);</item>
    /// <item>no renascer, nos dois modos, sem cama e sem base (<see cref="VidaJogador.PedirRenascer"/>); na campanha, com o
    /// bunker como a primeira escolha.</item>
    /// </list>
    /// É uma tela obrigatória (<see cref="MenuOnline.Tela"/>): sem fechar até escolher. Escolhida a região, o jogador vai para
    /// o lugar sorteado e espera parado lá até o chão carregar (<see cref="IrPara"/>), como a volta do save.
    /// </summary>
    public class TelaDoLugarDeNascer : MonoBehaviour
    {
        /// <summary>A região do bunker da comunidade (a campanha, no renascer).</summary>
        public const int OBunker = -1;

        enum Motivo { Comeco, Renascer }

        bool _aberta;
        Motivo _motivo;
        bool _comBunker;
        VidaJogador _vida;
        int _sobre = -2;
        GUIStyle _titulo, _sub, _nome, _detalhe, _rotulo;
        float _u;

        /// <summary>A tela está aberta nesta máquina.</summary>
        public static bool Aberta { get; private set; }

        /// <summary>A tela do jogador local (posta nele, se ainda não tem).</summary>
        static TelaDoLugarDeNascer DoLocal()
        {
            var j = JogadorRede.Local;
            if (j == null) return null;
            var t = j.GetComponent<TelaDoLugarDeNascer>();
            return t != null ? t : j.gameObject.AddComponent<TelaDoLugarDeNascer>();
        }

        /// <summary>No dono (o anfitrião manda, ou o F1): o começo na sobrevivência, sem um lugar salvo neste mundo.</summary>
        public static void AbrirNoComeco()
        {
            var t = DoLocal();
            if (t == null) return;
            t.Abrir(Motivo.Comeco, false, null);
        }

        /// <summary>
        /// No dono, no botão de renascer: sem cama e sem base, no Lakewood depois do Dia 0 e da fuga, ele escolhe a região
        /// (e, na campanha, o bunker). Falso: o renascer de sempre (a cama, a base ou o nascimento).
        /// </summary>
        public static bool PrecisaEscolher(VidaJogador vida, ulong dono, out bool comBunker)
        {
            comBunker = false;
            var m = MundoDeLakewood.Instancia;
            var lw = LakewoodNaCena.Instancia;
            if (m == null || !m.IsSpawned || lw == null || !LugaresDeNascer.Prontas) return false;
            if (m.NoDiaZero || m.NaFuga || LakewoodNaCena.NoAntes) return false;
            if (ConstrucoesNoMundo.CamaDe(dono, out _) || ConstrucoesNoMundo.NucleoDe(dono, out _)) return false;
            comBunker = !m.NaSobrevivencia && lw.Bunker != null;
            return true;
        }

        /// <summary>No dono: abre a escolha para renascer (a tela de morte fica embaixo).</summary>
        public static void AbrirAoRenascer(VidaJogador vida, bool comBunker)
        {
            var t = DoLocal();
            if (t == null) return;
            t.Abrir(Motivo.Renascer, comBunker, vida);
        }

        /// <summary>No dono: leva o jogador local ao lugar sorteado da região (o renascer, depois do anfitrião).</summary>
        public static void IrParaARegiao(int regiao)
        {
            var t = DoLocal();
            if (t != null) t.StartCoroutine(t.IrPara(regiao));
        }

        void Abrir(Motivo motivo, bool comBunker, VidaJogador vida)
        {
            _motivo = motivo;
            _comBunker = comBunker;
            _vida = vida;
            _sobre = -2;
            if (_aberta) return;
            _aberta = Aberta = true;
            MenuOnline.Tela(this, true, true);
            Debug.Log($"[Nascer] A tela das regiões abriu ({(motivo == Motivo.Comeco ? "o começo" : "o renascer")}{(comBunker ? ", com o bunker" : "")}).");
        }

        void Fechar()
        {
            if (!_aberta) return;
            _aberta = Aberta = false;
            MenuOnline.Tela(this, false);
        }

        void OnDisable() => Fechar();

        void Escolher(int regiao)
        {
            string nome = regiao == OBunker ? "o bunker" : LugaresDeNascer.Todas[regiao].nome;
            Debug.Log($"[Nascer] Escolhida: {nome} ({(_motivo == Motivo.Comeco ? "o começo" : "o renascer")}).");
            Fechar();
            if (_motivo == Motivo.Renascer)
            {
                // o anfitrião faz renascer; a volta (VidaJogador.VoltarRpc) traz o jogador para a região
                if (_vida != null) _vida.RenascerNaRegiao(regiao);
                return;
            }
            if (regiao != OBunker) StartCoroutine(IrPara(regiao));
        }

        // ------------------------------------------------------------------ a ida

        // os jogadores, os braços, os zumbis, os corpos, o retrato e o Ignore Raycast não contam como chão (o do Salvamento)
        const int MascaraDoChao = ~((1 << 2) | (1 << 6) | (1 << 7) | (1 << 8) | (1 << 9) | (1 << 10));

        /// <summary>
        /// No dono: vai para o lugar sorteado da região e espera parado lá (<see cref="MovimentoPrimeiraPessoa.Esperando"/>) até o
        /// chão de lá carregar; depois, o chão de verdade embaixo dos pés (sem telhado nem copa de árvore, sem nada em volta do
        /// corpo), tentando em volta se o primeiro ponto não serve.
        /// </summary>
        IEnumerator IrPara(int regiao)
        {
            var mov = GetComponent<MovimentoPrimeiraPessoa>();
            var lw = LakewoodNaCena.Instancia;
            if (mov == null || lw == null || lw.ChaoNoMundo == null) yield break;
            var acaso = new System.Random(unchecked(System.Environment.TickCount * 31 + (int)(JogadorRede.Local != null ? JogadorRede.Local.OwnerClientId : 0)));
            if (!LugaresDeNascer.Sortear(regiao, acaso, out var noMapa))
            {
                Debug.LogWarning($"[Nascer] {LugaresDeNascer.Todas[regiao].nome}: nenhum lugar seguro sorteado; fica no nascimento.");
                yield break;
            }
            var pos = OrigemDeLakewood.NoMundo(noMapa);
            float giro = (float)acaso.NextDouble() * 360f;
            float comecou = Time.unscaledTime;
            mov.Teleportar(pos + Vector3.up * 0.1f, giro);
            mov.Esperando = true;
            IChaoDosZumbis chao = lw;
            bool avisou = false;
            while (!chao.Pronto(pos, 12f) && Time.unscaledTime < comecou + 60f)
            {
                if (!avisou && Time.unscaledTime - comecou > 0.5f)
                {
                    avisou = true;
                    InventarioJogador.AvisoLocal($"Indo para {LugaresDeNascer.Todas[regiao].nome}...");
                }
                yield return null;
            }
            // o chão de verdade: o primeiro ponto; senão, em volta, cada vez mais longe (até uns 50 m)
            Vector3 achado = pos;
            bool ok = false;
            for (int k = 0; k < 30 && !ok; k++)
            {
                var q = pos;
                if (k > 0)
                {
                    float ang = (float)acaso.NextDouble() * Mathf.PI * 2f, dist = 3f + k * 1.6f;
                    q += new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * dist;
                    q.y = lw.ChaoNoMundo.Altura(q.x, q.z);
                }
                if (!Physics.Raycast(q + Vector3.up * 40f, Vector3.down, out var hit, 80f, MascaraDoChao, QueryTriggerInteraction.Ignore)) continue;
                if (hit.point.y > q.y + 2.5f || hit.normal.y < 0.75f) continue;   // um telhado, uma copa, um barranco
                if (lw.ChaoNoMundo.Agua(hit.point.x, hit.point.z, out _, 2f)) continue;
                if (Physics.CheckCapsule(hit.point + Vector3.up * 0.45f, hit.point + Vector3.up * 1.6f, 0.35f, MascaraDoChao, QueryTriggerInteraction.Ignore)) continue;
                achado = hit.point;
                ok = true;
            }
            mov.Teleportar(achado + Vector3.up * 0.1f, giro);
            mov.Esperando = false;
            var m = OrigemDeLakewood.NoMapa(achado);
            Debug.Log($"[Nascer] {LugaresDeNascer.Todas[regiao].nome}: em ({m.x:F0}; {m.z:F0}) do mapa, setor {lw.Mapa.NomeDoSetorEm(m.x, m.z)}, " +
                      $"depois de {Time.unscaledTime - comecou:F1} s esperando o chão{(ok ? "" : " (sem um chão livre: o ponto do sorteio)")}.");
        }

        // ------------------------------------------------------------------ a tela

        void Estilos(float u)
        {
            if (_titulo != null && Mathf.Approximately(_u, u)) return;
            _u = u;
            _titulo = EstilosDoHud.Rotulo(Mathf.RoundToInt(34 * u), FontStyle.Bold, TextAnchor.MiddleLeft);
            _titulo.normal.textColor = new Color(0.93f, 0.9f, 0.84f);
            _sub = EstilosDoHud.Rotulo(Mathf.RoundToInt(16 * u), FontStyle.Normal, TextAnchor.UpperLeft);
            _sub.wordWrap = true;
            _sub.normal.textColor = new Color(0.7f, 0.66f, 0.6f);
            _nome = EstilosDoHud.Rotulo(Mathf.RoundToInt(19 * u), FontStyle.Bold, TextAnchor.UpperLeft);
            _nome.normal.textColor = new Color(0.93f, 0.9f, 0.84f);
            _detalhe = EstilosDoHud.Rotulo(Mathf.RoundToInt(13 * u), FontStyle.Normal, TextAnchor.UpperLeft);
            _detalhe.normal.textColor = new Color(0.66f, 0.62f, 0.56f);
            _rotulo = EstilosDoHud.Rotulo(Mathf.RoundToInt(15 * u), FontStyle.Bold, TextAnchor.MiddleCenter);
            _rotulo.normal.textColor = Color.white;
        }

        static void Caixa(Rect r, Color cor)
        {
            var antes = GUI.color;
            GUI.color = cor;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = antes;
        }

        static void Moldura(Rect r, Color cor, float e)
        {
            Caixa(new Rect(r.x, r.y, r.width, e), cor);
            Caixa(new Rect(r.x, r.yMax - e, r.width, e), cor);
            Caixa(new Rect(r.x, r.y, e, r.height), cor);
            Caixa(new Rect(r.xMax - e, r.y, e, r.height), cor);
        }

        static readonly Color Vermelho = new Color(0.77f, 0.14f, 0.14f);

        void OnGUI()
        {
            if (!_aberta || ModoVideo.Ligado || MenuOnline.Pausado) return;
            GUI.depth = -50;
            float u = Mathf.Min(Screen.height / 720f, Screen.width / 1280f);
            Estilos(u);
            float ox = (Screen.width - 1280f * u) / 2f, oy = (Screen.height - 720f * u) / 2f;
            Rect R(float x, float y, float w, float h) => new Rect(ox + x * u, oy + y * u, w * u, h * u);
            Caixa(new Rect(0, 0, Screen.width, Screen.height), new Color(0.06f, 0.06f, 0.06f, 0.97f));
            var e = Event.current;

            GUI.Label(R(40, 18, 900, 46), _motivo == Motivo.Comeco ? "ONDE VOCÊ COMEÇA" : "ONDE VOCÊ RECOMEÇA", _titulo);
            GUI.Label(R(40, 62, 1200, 40), _motivo == Motivo.Comeco
                ? "Escolha uma região do condado. O lugar dentro dela é sorteado: em terra, longe das bases e fora da água."
                : "Você não tem uma cama nem uma base. Escolha onde recomeçar: o lugar dentro da região é sorteado.", _sub);

            // à esquerda, o mapa (12 × 10 km: a imagem do M, se já foi pintada)
            var mapaR = R(40, 100, 720, 600);
            Caixa(mapaR, new Color(0.12f, 0.12f, 0.11f));
            var mapa = LakewoodNaCena.Instancia != null ? LakewoodNaCena.Instancia.Mapa : null;
            var tela = MapaDoMundo.Instancia;
            if (tela != null && tela.Textura != null) GUI.DrawTexture(mapaR, tela.Textura, ScaleMode.StretchToFill, false);
            else GUI.Label(new Rect(mapaR.x, mapaR.center.y - 12 * u, mapaR.width, 24 * u), "O mapa ainda está sendo pintado...", _rotulo);
            Moldura(mapaR, new Color(0.3f, 0.29f, 0.27f), 1f);

            int clicada = -2;
            int sobre = -2;
            // as regiões no mapa: o nome numa plaquinha no meio de cada uma
            if (mapa != null)
                for (int i = 0; i < LugaresDeNascer.Todas.Length; i++)
                {
                    var c = LugaresDeNascer.Centro(i);
                    var pt = new Vector2(mapaR.x + c.x / mapa.largura * mapaR.width, mapaR.yMax - c.y / mapa.comprimento * mapaR.height);
                    string n = LugaresDeNascer.Todas[i].nome;
                    var tam = _rotulo.CalcSize(new GUIContent(n));
                    var placa = new Rect(pt.x - tam.x / 2f - 8 * u, pt.y - tam.y / 2f - 3 * u, tam.x + 16 * u, tam.y + 6 * u);
                    bool emCima = placa.Contains(e.mousePosition) || _sobre == i;
                    if (placa.Contains(e.mousePosition)) sobre = i;
                    Caixa(placa, emCima ? new Color(Vermelho.r, Vermelho.g, Vermelho.b, 0.95f) : new Color(0f, 0f, 0f, 0.72f));
                    Moldura(placa, emCima ? Color.white : new Color(1f, 1f, 1f, 0.35f), 1f);
                    GUI.Label(placa, n, _rotulo);
                    if (e.type == EventType.MouseDown && e.button == 0 && placa.Contains(e.mousePosition)) clicada = i;
                }

            // à direita, a lista
            float y = 100f;
            if (_comBunker)
            {
                if (Linha(R(790, y, 450, 56), "O bunker", "a sala de operações, com a comunidade", OBunker, e, ref sobre)) clicada = OBunker;
                y += 62f;
            }
            float alto = _comBunker ? 54f : 60f, vao = _comBunker ? 4f : 6f;
            for (int i = 0; i < LugaresDeNascer.Todas.Length; i++)
            {
                var r = LugaresDeNascer.Todas[i];
                if (Linha(R(790, y, 450, alto), r.nome, r.descricao, i, e, ref sobre)) clicada = i;
                y += alto + vao;
            }
            if (e.type == EventType.Repaint) _sobre = sobre;
            if (clicada != -2)
            {
                e.Use();
                Escolher(clicada);
            }
        }

        bool Linha(Rect r, string nome, string detalhe, int regiao, Event e, ref int sobre)
        {
            bool emCima = r.Contains(e.mousePosition) || _sobre == regiao;
            if (r.Contains(e.mousePosition)) sobre = regiao;
            Caixa(r, emCima ? new Color(0.24f, 0.1f, 0.09f) : new Color(0.13f, 0.13f, 0.12f));
            Moldura(r, emCima ? Vermelho : new Color(0.3f, 0.29f, 0.27f), emCima ? 1.6f : 1f);
            GUI.Label(new Rect(r.x + 14 * _u, r.y + 6 * _u, r.width - 28 * _u, 24 * _u), nome, _nome);
            GUI.Label(new Rect(r.x + 14 * _u, r.y + 30 * _u, r.width - 28 * _u, 20 * _u), detalhe, _detalhe);
            return e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition);
        }
    }
}
