using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ZombieCityCleaner.UI;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O E novo (04/12/2026, a etapa 2 do Docs/28, a pedido do Pedro: "parecido com o gta 6"):
    /// - <b>o alvo:</b> o que está na mira manda (o raio do meio da tela, <see cref="ProcurarAlvo"/>); sem nada na mira, a coisa
    ///   mais à frente a até 1,8 m do peito (o carro, a caçamba, o item no chão), menos as gavetas e o saque dos móveis
    ///   (<see cref="Interagivel.PorPerto"/>). De mãos livres, segurar o direito dá o zoom e o alvo é só o da mira;
    /// - <b>a lista:</b> as opções do alvo (<see cref="Interagivel.Opcoes"/>), presas a ele na tela. Na primeira, o título e o
    ///   subtítulo (a próxima, menor); descendo, três linhas: a de cima pequena, a do meio grande, a de baixo pequena (se
    ///   houver). A roda do mouse (e as setas do controle) anda pela lista, sem dar a volta;
    /// - <b>as bolinhas:</b> um pontinho em cada coisa com o E por perto (uma por móvel); o do alvo vira a lista, e no móvel da
    ///   mira cada porta e gaveta ganha o seu (o da opção escolhida, maior).
    /// Cada opção só chama os pedidos que já existem: nada muda na rede.
    /// </summary>
    public partial class ArmaJogador
    {
        const float RaioPorPerto = 1.8f, AnguloPorPerto = 50f, RaioDasBolinhas = 4f, BolinhasSomemDe = 2.6f;

        readonly List<OpcaoDoE> _opcoes = new List<OpcaoDoE>();
        int _escolha;
        OpcaoDoE _escolhida;
        Interagivel _alvoDaLista;
        bool _alvoPelaMira;
        // (04/12/2026) a escolha feita pela roda fica nela enquanto a mira anda pelo mesmo compartimento (do item A para o item
        // B da mesma gaveta, do item para a porta aberta, passando por um quadro sem nada na mira): o alvo da última lista (que
        // fica mesmo num quadro sem nada) e a última vez que houve lista
        bool _pelaRoda;
        Interagivel _alvoAntes;
        float _listaVistaEm = -10f;
        const float FolgaSemLista = 0.5f;
        // o que se segura agora: a opção (o dono e o id) e o alvo da lista quando começou
        Interagivel _segurandoAlvo;
        int _segurandoId;
        InputAction _anterior, _proxima;

        // as coisas com o E por perto (a busca a cada 0,2 s): as candidatas à proximidade e as bolinhas
        struct Perto { public Interagivel coisa; public Collider colisor; }
        struct Bolinha { public Interagivel coisa; public Object grupo; public Vector3 local; }
        readonly List<Perto> _pertos = new List<Perto>();
        readonly List<Bolinha> _bolinhas = new List<Bolinha>();
        readonly HashSet<Object> _gruposVistos = new HashSet<Object>();
        static readonly Collider[] _sobreposicao = new Collider[512];
        static readonly RaycastHit[] _vista = new RaycastHit[16];
        float _proximaBusca;
        Interagivel _pertoAgora;

        /// <summary>As opções do E agora (a do meio da lista é a <see cref="EscolhaDoE"/>); vazia: nada para usar.</summary>
        public IReadOnlyList<OpcaoDoE> OpcoesDoE => _opcoes;
        /// <summary>A opção escolhida na lista (a que o E usa).</summary>
        public int EscolhaDoE => _escolha;
        /// <summary>O alvo veio da mira (falso: da proximidade).</summary>
        public bool AlvoPelaMira => _alvoPelaMira;
        /// <summary>De mãos livres, o direito segurado: o zoom da terceira pessoa para escolher o armário certo.</summary>
        public bool ZoomDasMaos { get; private set; }

        /// <summary>Anda na lista do E (os testes; a roda faz o mesmo). Devolve se mudou.</summary>
        public bool AndarNaLista(int passo)
        {
            if (_opcoes.Count < 2 || passo == 0) return false;
            int nova = Mathf.Clamp(_escolha + (passo > 0 ? 1 : -1), 0, _opcoes.Count - 1);
            if (nova == _escolha) return false;
            _escolha = nova;
            _escolhida = _opcoes[nova];
            _pelaRoda = true;
            // trocou a opção: o E segurado (de outra) para
            if (_segurando != null) _segurando = null;
            return true;
        }

        void AcoesDaLista(InputActionAsset acoes)
        {
            _anterior = acoes.FindAction("Player/Previous", false);
            _proxima = acoes.FindAction("Player/Next", false);
        }

        // o alvo do E neste quadro: a mira, ou a proximidade; depois as opções dele e a roda
        void EscolherAlvoDoE(Transform cam, bool bot, bool controla)
        {
            ProcurarAlvo(cam);
            _alvoPelaMira = _alvo != null;
            bool dono = !bot && rede != null && rede.IsOwner;
            if (dono) BuscarPorPerto();
            if (_alvo == null && dono && !ZoomDasMaos && !rede.Mirando.Value) PeloPerto(cam);
            else if (_alvo != null) _pertoAgora = null;
            MontarOpcoes();
            if (dono && controla && MenuOnline.Controla && !Montando) RodaDoE();
        }

        bool SemE => rede == null || SemAlvoDoE;

        // nada de alvo nem de lista do E: sentado num carro ou numa moto, na mão de um chefe, (05/12/2026) preso na gosma do
        // Long (o E é para se soltar: antes, o mesmo aperto também abria a porta ou revistava o corpo da lista), sentado no
        // caiaque (o E é para sair: antes, saía e ainda pegava o item do píer), montando uma construção (o E e a roda são do
        // fantasma: a lista aparecia, mas o E não fazia nada) e, pela revisão de 05/12, fazendo um curativo, comendo ou bebendo
        // (o E também não faz nada; o curativo é só do jogador desta máquina, o Tratamento.Local)
        bool SemAlvoDoE => (rede != null && rede.Passageiro != null && rede.Passageiro.NoCarro)
                           || (movimento != null && (movimento.NaMaoDoChefe || movimento.PresoNaGosma))
                           || PassageiroDoCaiaque.Sentado(this) || Montando
                           || (rede != null && rede.IsOwner && Tratando) || Usando;

        void MontarOpcoes()
        {
            _opcoes.Clear();
            if (_alvo != null) _alvo.Opcoes(this, _opcoes);
            if (_opcoes.Count == 0)
            {
                _alvo = null;
                _dica = null;
                _alvoDaLista = null;
                _escolha = 0;
                return;
            }
            bool seguida = Time.time - _listaVistaEm <= FolgaSemLista;
            _listaVistaEm = Time.time;
            var antes = _alvoAntes;
            _alvoAntes = _alvo;
            if (_alvo != _alvoDaLista)
            {
                // (04/12/2026) a mira escorregou para outra coisa do mesmo compartimento (do item A para o item B da mesma
                // gaveta, do item para a porta aberta, de uma porta do carro para a outra) depois de a roda escolher uma opção
                // (o "Fechar a gaveta"): a escolha fica nela, se ela ainda está na lista. Um quadro sem nada na mira no meio do
                // caminho (até meio segundo) não desfaz a escolha da roda. Outra gaveta do mesmo móvel na mira: vale a mira
                int fica = -1;
                var comp = _alvo.CompartimentoDoE;
                if (_pelaRoda && seguida && antes != null && _escolhida.dono != null && comp != null && comp == antes.CompartimentoDoE)
                    for (int i = 0; i < _opcoes.Count; i++)
                        if (_opcoes[i].Mesma(_escolhida)) { fica = i; break; }
                if (fica < 0) _pelaRoda = false;
                // outro alvo: a escolha começa nele (no móvel, a gaveta da mira; a lista segue a ordem das gavetas)
                _alvoDaLista = _alvo;
                _escolha = 0;
                if (fica >= 0) _escolha = fica;
                else
                    for (int i = 0; i < _opcoes.Count; i++)
                        if (_opcoes[i].dono == _alvo) { _escolha = i; break; }
            }
            else
            {
                // o mesmo alvo: a escolha segue a mesma ação ("Abrir" virou "Fechar")
                int achou = -1;
                for (int i = 0; i < _opcoes.Count; i++)
                    if (_opcoes[i].Mesma(_escolhida)) { achou = i; break; }
                _escolha = achou >= 0 ? achou : Mathf.Clamp(_escolha, 0, _opcoes.Count - 1);
            }
            _escolhida = _opcoes[_escolha];
        }

        // (05/12/2026) a roda anda uma opção por dente inteiro: a soma dos pedaços (a roda de alta resolução, a rolagem suave e
        // o touchpad mandam um dente em vários quadros, e antes cada pedaço andava uma opção). A soma zera ao mudar de sentido
        // ou depois de um tempo parada
        float _rodaSoma, _rodaEm = -10f;
        const float RodaParada = 0.35f;

        // quanto vale um dente da roda: 1 no jeito uniforme do Input System (o padrão do projeto); no jeito de cada plataforma,
        // 120 no Windows e 1 no macOS e no Linux (a documentação do InputSettings.ScrollDeltaBehavior)
        static float DenteDaRoda => InputSystem.settings != null
            && InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange
            && (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor) ? 120f : 1f;

        void RodaDoE()
        {
            int passo = 0;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                float roda = mouse.scroll.ReadValue().y, agora = Time.unscaledTime;
                // parada há tempo, mesmo que volte a girar agora (a revisão de 05/12: com a mochila ou o menu abertos, ou
                // montando, isto não roda, e a sobra de antes somava com o giro novo)
                if (agora - _rodaEm > RodaParada) _rodaSoma = 0f;
                if (roda != 0f)
                {
                    if (_rodaSoma != 0f && Mathf.Sign(roda) != Mathf.Sign(_rodaSoma)) _rodaSoma = 0f;
                    _rodaSoma += roda;
                    _rodaEm = agora;
                }
                float dente = DenteDaRoda;
                if (Mathf.Abs(_rodaSoma) >= dente * 0.95f)
                {
                    passo = _rodaSoma < 0f ? 1 : -1;
                    _rodaSoma -= Mathf.Sign(_rodaSoma) * dente;
                    if (Mathf.Abs(_rodaSoma) < dente * 0.05f) _rodaSoma = 0f;
                }
            }
            if (_anterior != null && _anterior.WasPressedThisFrame()) passo = -1;
            if (_proxima != null && _proxima.WasPressedThisFrame()) passo = 1;
            if (passo != 0) AndarNaLista(passo);
        }

        // o E segurado ainda vale: o mesmo alvo e a mesma opção escolhida
        bool SeguraAMesma => _alvo == _segurandoAlvo && _opcoes.Count > 0 && _escolhida.dono == _segurando && _escolhida.id == _segurandoId;

        // ------------------------------------------------------------------ por perto

        // a cada 0,2 s: as coisas com o E a até 4 m (as candidatas à proximidade e as bolinhas)
        void BuscarPorPerto()
        {
            // (a revisão de 05/12) sem o E, as bolinhas somem no mesmo quadro (antes, ficavam até a próxima busca)
            if (SemE)
            {
                _pertos.Clear();
                _bolinhas.Clear();
                _gruposVistos.Clear();
                return;
            }
            if (Time.time < _proximaBusca) return;
            _proximaBusca = Time.time + 0.2f;
            _pertos.Clear();
            _bolinhas.Clear();
            _gruposVistos.Clear();
            Vector3 corpo = transform.position + Vector3.up;
            int n = Physics.OverlapSphereNonAlloc(corpo, RaioDasBolinhas, _sobreposicao, ~0, QueryTriggerInteraction.Collide);
            var cam = rede.cameraMundo != null ? rede.cameraMundo.transform : null;
            for (int i = 0; i < n; i++)
            {
                var c = _sobreposicao[i];
                if (c == null || c == _corpo || c.transform.IsChildOf(transform)) continue;
                var coisa = c.GetComponent<Interagivel>();
                if (coisa == null || !coisa.isActiveAndEnabled) continue;
                _pertos.Add(new Perto { coisa = coisa, colisor = c });
            }
            // as bolinhas: uma por grupo (o móvel), no meio das partes dele que têm o E agora e estão à vista
            if (cam == null) return;
            for (int i = 0; i < _pertos.Count; i++)
            {
                var g = _pertos[i].coisa.Grupo;
                if (g == null || !_gruposVistos.Add(g)) continue;
                Vector3 soma = Vector3.zero;
                int k = 0;
                for (int j = i; j < _pertos.Count; j++)
                {
                    var outra = _pertos[j].coisa;
                    if (outra.Grupo != g || outra.Dica(this) == null) continue;
                    Vector3 a = outra.Ancora;
                    if (!AVista(cam.position, a, _pertos[j].colisor)) continue;
                    soma += a;
                    k++;
                }
                if (k == 0) continue;
                var rep = _pertos[i].coisa;
                _bolinhas.Add(new Bolinha { coisa = rep, grupo = g, local = rep.transform.InverseTransformPoint(soma / k) });
            }
        }

        // sem nada na mira: a coisa mais à frente e mais perto, a até 1,8 m do peito (e à vista da cabeça). O alvo de agora só
        // troca se o novo for bem melhor (para não pular de um para o outro andando)
        void PeloPerto(Transform cam)
        {
            if (SemE || _pertos.Count == 0)
            {
                _pertoAgora = null;
                return;
            }
            Vector3 peito = rede.ossoPeito != null ? rede.ossoPeito.position : transform.position + Vector3.up * 1.2f;
            Vector3 pe = transform.position;
            Vector3 frente = rede.cameraMundo != null ? rede.cameraMundo.transform.forward : cam.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 1e-4f) frente = transform.forward;
            frente.Normalize();
            Interagivel melhor = null;
            float notaMelhor = float.MaxValue, notaAtual = float.MaxValue;
            for (int i = 0; i < _pertos.Count; i++)
            {
                var p = _pertos[i];
                if (p.coisa == null || p.colisor == null || !p.coisa.isActiveAndEnabled || !p.coisa.PorPerto) continue;
                Vector3 ponto = p.colisor.bounds.ClosestPoint(peito);
                float dist = Vector3.Distance(ponto, peito);
                if (dist > RaioPorPerto) continue;
                Vector3 ate = ponto - pe;
                ate.y = 0f;
                float ang = ate.sqrMagnitude < 0.09f ? 0f : Vector3.Angle(frente, ate);
                if (ang > AnguloPorPerto) continue;
                if (p.coisa.Dica(this) == null) continue;
                if (!AVista(cam.position, Vector3.Lerp(ponto, p.colisor.bounds.center, 0.3f), p.colisor)) continue;
                float nota = ang / AnguloPorPerto + dist / RaioPorPerto;
                if (p.coisa == _pertoAgora) notaAtual = Mathf.Min(notaAtual, nota);
                if (nota < notaMelhor)
                {
                    notaMelhor = nota;
                    melhor = p.coisa;
                }
            }
            if (melhor != null && _pertoAgora != null && melhor != _pertoAgora && notaAtual < float.MaxValue && notaMelhor > notaAtual - 0.25f)
                melhor = _pertoAgora;
            _pertoAgora = melhor;
            if (melhor == null) return;
            _alvo = melhor;
            _dica = melhor.Dica(this);
        }

        // nada sólido entre o olho e o ponto (o que fica a menos de 30 cm dele, ou é da própria coisa, não conta)
        bool AVista(Vector3 de, Vector3 ate, Collider dela)
        {
            Vector3 d = ate - de;
            float dist = d.magnitude;
            if (dist < 0.05f) return true;
            int n = Physics.RaycastNonAlloc(de, d / dist, _vista, dist, ~0, QueryTriggerInteraction.Ignore);
            var corpoDela = dela != null ? dela.attachedRigidbody : null;
            for (int i = 0; i < n; i++)
            {
                var h = _vista[i];
                if (h.distance > dist - 0.3f || h.collider == dela || h.collider == _corpo || h.collider.transform.IsChildOf(transform)) continue;
                if (corpoDela != null && h.collider.attachedRigidbody == corpoDela) continue;
                if (dela != null && h.collider.transform.IsChildOf(dela.transform)) continue;
                return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ a tela

        static Texture2D _bolinha;

        // um círculo de 64 px com a borda suave (a bolinha e o anel em volta dela)
        static Texture2D Bolinha64()
        {
            if (_bolinha != null) return _bolinha;
            const int t = 64;
            _bolinha = new Texture2D(t, t, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[t * t];
            for (int y = 0; y < t; y++)
                for (int x = 0; x < t; x++)
                {
                    float dx = x - (t - 1) / 2f, dy = y - (t - 1) / 2f;
                    float a = Mathf.Clamp01(t / 2f - 1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * t + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            _bolinha.SetPixels32(px);
            _bolinha.Apply();
            return _bolinha;
        }

        readonly List<Vector3> _pontosFeitos = new List<Vector3>();

        bool JaTemBolinha(Vector3 w)
        {
            foreach (var f in _pontosFeitos)
                if ((f - w).sqrMagnitude < 0.0009f) return true;
            return false;
        }

        /// <summary>Onde fica a bolinha da opção: o ponto dela (a malha do macaco, a subida da caçamba) ou a âncora do dono.</summary>
        static Vector3 AncoraDa(in OpcaoDoE o)
        {
            if (o.ponto != null)
            {
                if (o.ponto is Interagivel i) return i.Ancora;
                if (o.ponto.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                    return mf.transform.TransformPoint(mf.sharedMesh.bounds.center);
                if (o.ponto is Collider c) return c.bounds.center;
                return o.ponto.transform.position;
            }
            return o.dono != null ? o.dono.Ancora : Vector3.zero;
        }

        static void Bola(Vector2 c, float d, Color cor)
        {
            var antes = GUI.color;
            GUI.color = cor;
            GUI.DrawTexture(new Rect(c.x - d / 2f, c.y - d / 2f, d, d), Bolinha64());
            GUI.color = antes;
        }

        // o ponto do mundo na tela do OnGUI (y para baixo); falso atrás da câmera
        bool NaTela(Camera cam, Vector3 mundo, out Vector2 tela)
        {
            Vector3 sp = cam.WorldToScreenPoint(mundo);
            float escala = (float)Screen.width / Mathf.Max(1, cam.pixelWidth);
            tela = new Vector2(sp.x * escala, Screen.height - sp.y * escala);
            return sp.z > 0.05f;
        }

        readonly GUIContent _linhaDoE = new GUIContent();

        /// <summary>
        /// (05/12/2026, a pedido do Pedro: "existem alguns bugs que parecem sobreposições do texto em alguns lugares (vi isso na
        /// geladeira)") onde a lista do E ficou no último quadro (a tela do OnGUI, y para baixo): os textos do meio da tela (o XP,
        /// o faro, o aviso do carrinho, os nomes) desviam dela. Vazia sem lista (<see cref="AreaDaListaDoEAgora"/>).
        /// </summary>
        public static Rect AreaDaListaDoE { get; private set; }
        static int _quadroDaListaDoE = -10;
        /// <summary>A área da lista do E desenhada neste quadro ou no anterior (os outros OnGUI podem rodar antes); senão, vazia.</summary>
        // (05/12/2026, a revisão) só para a frente: o contador de quadros recomeça a cada Play, e o de um Play antigo (maior)
        // dava a lista de lá por minutos
        public static Rect AreaDaListaDoEAgora
        {
            get
            {
                int d = Time.frameCount - _quadroDaListaDoE;
                return d >= 0 && d <= 1 ? AreaDaListaDoE : Rect.zero;
            }
        }

        // o domínio não recarrega entre um Play e outro (o mesmo da CameraTerceiraPessoa): a lista de um Play não passa ao outro
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAListaDoE()
        {
            AreaDaListaDoE = Rect.zero;
            _quadroDaListaDoE = -10;
        }

        /// <summary>
        /// (05/12/2026) o y para um texto do meio da tela (centrado em 'meioX', com a largura do texto e a altura dele) não ficar
        /// por cima da lista do E: o mesmo, sem cruzar; embaixo dela; ou, sem lugar embaixo, em cima (e, em cima, sem tapar a
        /// mira no meio da tela: mais para cima ainda, nunca acima do alto da tela).
        /// </summary>
        public static float ForaDaListaDoE(float meioX, float largura, float y, float altura)
        {
            var a = AreaDaListaDoEAgora;
            if (a.width <= 0f || !a.Overlaps(new Rect(meioX - largura / 2f, y, largura, altura))) return y;
            float u = Screen.height / 720f;
            float embaixo = a.yMax + 6f * u;
            if (embaixo + altura <= Screen.height - 140f * u) return embaixo;
            // (05/12/2026, a revisão) em cima da lista: o nível novo e duas linhas de XP (80u) caíam em cima da mira
            float emCima = a.yMin - 6f * u - altura, meio = Screen.height / 2f;
            if (emCima < meio + 20f * u && emCima + altura > meio - 20f * u) emCima = meio - 20f * u - altura;
            return Mathf.Max(8f * u, emCima);
        }

        // as bolinhas na tela deste quadro: as de perto (0), as do alvo (1) e a da escolhida (2)
        struct BolaNaTela { public Vector2 p; public float a; public byte tipo; }
        readonly List<BolaNaTela> _bolasNaTela = new List<BolaNaTela>();

        // um lado para a lista: 1 à direita de 'px' (alinhada à esquerda), -1 à esquerda (alinhada à direita), 0 no meio (cx)
        struct LadoDaLista { public int lado; public float px, custo; }
        readonly List<LadoDaLista> _lados = new List<LadoDaLista>(4);

        // as bolinhas, a lista do alvo e a barra do segurar (no lugar da dica de uma linha embaixo da mira)
        // (05/12/2026, a geladeira) primeiro a lista é medida e posta no lado que não cobre as bolinhas do móvel nem a mira;
        // depois as bolinhas (as que ainda caem debaixo das letras, apagadas) e por fim as letras
        void DesenharOE(float cx, float cy, float u)
        {
            // (05/12/2026) na luneta, nada do E por cima do retículo
            if (NaLuneta) return;
            var cam = rede != null ? rede.cameraMundo : null;
            bool comArmaMirando = rede != null && rede.Mirando.Value;
            float s = Mathf.Max(1f, Mathf.Round(1.5f * u));
            var creme = new Color(0.95f, 0.93f, 0.85f);
            Object grupoDoAlvo = _opcoes.Count > 0 && _alvo != null ? _alvo.Grupo : null;
            _bolasNaTela.Clear();
            // as bolinhas das coisas por perto (menos o grupo do alvo), que somem de longe e com a arma mirando
            if (cam != null && !comArmaMirando && !SemAlvoDoE)
            {
                Vector3 corpo = transform.position + Vector3.up;
                foreach (var b in _bolinhas)
                {
                    if (b.coisa == null || b.grupo == grupoDoAlvo) continue;
                    Vector3 w = b.coisa.transform.TransformPoint(b.local);
                    float a = Mathf.InverseLerp(RaioDasBolinhas, BolinhasSomemDe, Vector3.Distance(w, corpo));
                    if (a <= 0f || !NaTela(cam, w, out var p)) continue;
                    _bolasNaTela.Add(new BolaNaTela { p = p, a = a, tipo = 0 });
                }
            }
            if (_opcoes.Count == 0 || _alvo == null)
            {
                DesenharBolas(Rect.zero, u, creme);
                return;
            }
            int e = Mathf.Clamp(_escolha, 0, _opcoes.Count - 1);
            var escolhida = _opcoes[e];
            // no alvo: um pontinho em cada parte com opção (as gavetas do móvel), o da escolhida maior e mais forte
            Vector2 ancora = new Vector2(cx, cy + 46f * u);
            bool presa = false;
            if (cam != null)
            {
                // (cada lugar uma vez só: várias opções no mesmo ponto, como as do porta-malas, têm uma bolinha)
                Vector3 noEscolhido = escolhida.dono != null ? AncoraDa(escolhida) : Vector3.zero;
                _pontosFeitos.Clear();
                foreach (var o in _opcoes)
                {
                    if (o.dono == null) continue;
                    Vector3 w = AncoraDa(o);
                    if ((w - noEscolhido).sqrMagnitude < 0.0009f || JaTemBolinha(w)) continue;
                    _pontosFeitos.Add(w);
                    if (NaTela(cam, w, out var p)) _bolasNaTela.Add(new BolaNaTela { p = p, a = 1f, tipo = 1 });
                }
                if (escolhida.dono != null && NaTela(cam, noEscolhido, out var pe)) _bolasNaTela.Add(new BolaNaTela { p = pe, a = 1f, tipo = 2 });
                // a lista fica presa ao alvo (a coisa da mira), e não à escolhida: andando na lista, ela não pula
                if (NaTela(cam, _alvo.Ancora, out var pa) && pa.x > 0f && pa.x < Screen.width && pa.y > 0f && pa.y < Screen.height)
                {
                    ancora = pa;
                    presa = true;
                }
            }
            // as linhas: a de antes (pequena), a escolhida (grande, com a tecla) e a próxima (pequena), sem dar a volta
            string cima = e > 0 ? _opcoes[e - 1].texto : null;
            string meio = escolhida.ComTecla;
            string baixo = e + 1 < _opcoes.Count ? _opcoes[e + 1].texto : null;
            bool comBarra = _segurando != null && _segurarTempo > 0f && !AindaPodeSerToque;
            string textoDaBarra = comBarra ? _segurando.SegurandoOpcao(this, _segurandoId) : null;
            float larguraMaxima = Mathf.Min(520f * u, Screen.width * 0.45f);
            // os lados possíveis: à direita do ponto, à esquerda dele, e para fora das bolinhas do móvel (à direita da última,
            // à esquerda da primeira); sem o ponto na tela, no meio, em cima da mira (embaixo dela ficam o fôlego, a pesca, o
            // aviso do carrinho e o XP)
            _lados.Clear();
            if (!presa) _lados.Add(new LadoDaLista { lado = 0, px = cx });
            else
            {
                float menor = ancora.x, maior = ancora.x;
                foreach (var b in _bolasNaTela)
                    if (b.tipo > 0) { menor = Mathf.Min(menor, b.p.x); maior = Mathf.Max(maior, b.p.x); }
                bool esquerdaPrimeiro = ancora.x > Screen.width * 0.62f;
                _lados.Add(new LadoDaLista { lado = esquerdaPrimeiro ? -1 : 1, px = ancora.x });
                _lados.Add(new LadoDaLista { lado = esquerdaPrimeiro ? 1 : -1, px = ancora.x, custo = 0.1f });
                if (maior > ancora.x + 1f) _lados.Add(new LadoDaLista { lado = 1, px = maior, custo = 0.3f });
                if (menor < ancora.x - 1f) _lados.Add(new LadoDaLista { lado = -1, px = menor, custo = 0.35f });
            }
            // o quadradinho da mira (os tracinhos vão até 13u do meio)
            var mira = new Rect(cx - 14f * u, cy - 14f * u, 28f * u, 28f * u);
            float melhorCusto = float.MaxValue;
            Rect melhorTexto = default;
            float melhorX = 0f, melhorLargura = 0f, melhorY = 0f, hCima = 0f, hMeio = 0f, hBaixo = 0f;
            int melhorLado = 0;
            foreach (var l in _lados)
            {
                float largura = l.lado == 0 ? larguraMaxima
                    : Mathf.Min(larguraMaxima, l.lado > 0 ? Screen.width - 8f * u - (l.px + 16f * u) : l.px - 16f * u - 8f * u);
                if (largura < 120f * u) continue;
                var al = l.lado == 0 ? TextAnchor.UpperCenter : l.lado < 0 ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
                var grande = EstilosDoHud.Rotulo(Mathf.RoundToInt(18 * u), FontStyle.Bold, al, true);
                var pequena = EstilosDoHud.Rotulo(Mathf.RoundToInt(13 * u), FontStyle.Normal, al, true);
                float x = l.lado == 0 ? l.px - largura / 2f : l.lado < 0 ? l.px - 16f * u - largura : l.px + 16f * u;
                float hm = Altura(grande, meio, largura);
                float hc = cima != null ? Altura(pequena, cima, largura) : 0f;
                float hb = baixo != null ? Altura(pequena, baixo, largura) : 0f;
                float hBarra = 0f;
                if (comBarra)
                {
                    hBarra = 6f * u + Mathf.Max(3f, Mathf.Round(6f * u));
                    if (textoDaBarra != null) hBarra += 4f * u + Altura(EstilosDoHud.Rotulo(Mathf.RoundToInt(14 * u), FontStyle.Normal, al, true), textoDaBarra, largura);
                }
                // dentro da tela: em cima, abaixo do caderno e da barra do chefe; embaixo, acima do aviso, da mão e das legendas
                float yMeio = l.lado == 0 ? cy - 22f * u - hm - hb - hBarra : ancora.y - hm / 2f;
                yMeio = Mathf.Clamp(yMeio, 8f * u + hc, Mathf.Max(8f * u + hc, Screen.height - 140f * u - hm - hb - hBarra));
                // a largura de verdade das letras (as linhas curtas não enchem a caixa)
                float w = Mathf.Min(largura, Largura(grande, meio));
                if (cima != null) w = Mathf.Max(w, Mathf.Min(largura, Largura(pequena, cima)));
                if (baixo != null) w = Mathf.Max(w, Mathf.Min(largura, Largura(pequena, baixo)));
                if (comBarra) w = Mathf.Max(w, Mathf.Min(largura, 200f * u));
                float xTexto = l.lado == 0 ? l.px - w / 2f : l.lado < 0 ? x + largura - w : x;
                var texto = new Rect(xTexto, yMeio - hc, w, hc + hm + hb + hBarra);
                // o custo: a escolhida debaixo das letras pesa mais; as outras bolinhas do móvel, uma cada; as de perto, menos; a mira
                var folga = new Rect(texto.x - 6f * u, texto.y - 4f * u, texto.width + 12f * u, texto.height + 8f * u);
                float custo = l.custo;
                foreach (var b in _bolasNaTela)
                    if (folga.Contains(b.p)) custo += b.tipo == 2 ? 3f : b.tipo == 1 ? 1f : 0.5f * b.a;
                if (texto.Overlaps(mira)) custo += 2f;
                if (custo < melhorCusto)
                {
                    melhorCusto = custo;
                    melhorTexto = texto;
                    melhorLado = l.lado;
                    melhorX = x;
                    melhorLargura = largura;
                    melhorY = yMeio;
                    hCima = hc;
                    hMeio = hm;
                    hBaixo = hb;
                }
            }
            if (melhorCusto == float.MaxValue)
            {
                DesenharBolas(Rect.zero, u, creme);
                return;
            }
            if (rede != null && rede.IsOwner)
            {
                AreaDaListaDoE = melhorTexto;
                _quadroDaListaDoE = Time.frameCount;
            }
            DesenharBolas(melhorTexto, u, creme);
            {
                var al = melhorLado == 0 ? TextAnchor.UpperCenter : melhorLado < 0 ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
                var grande = EstilosDoHud.Rotulo(Mathf.RoundToInt(18 * u), FontStyle.Bold, al, true);
                var pequena = EstilosDoHud.Rotulo(Mathf.RoundToInt(13 * u), FontStyle.Normal, al, true);
                float x = melhorX, largura = melhorLargura, yMeio = melhorY;
                var cinza = new Color(0.86f, 0.84f, 0.77f, 0.78f);
                if (cima != null) Linha(new Rect(x, yMeio - hCima, largura, hCima), cima, pequena, cinza, s);
                Linha(new Rect(x, yMeio, largura, hMeio), meio, grande, creme, s);
                float fundo = yMeio + hMeio;
                if (baixo != null)
                {
                    Linha(new Rect(x, fundo, largura, hBaixo), baixo, pequena, cinza, s);
                    fundo += hBaixo;
                }
                // segurando o E: a barra do tempo (e o que está fazendo), embaixo da lista
                if (comBarra)
                {
                    float atraso = _segurarComToque ? ToqueCurto : 0f;
                    float k = Mathf.Clamp01((Time.time - _segurarDesde - atraso) / Mathf.Max(0.05f, _segurarTempo - atraso));
                    float w = 200f * u, h = Mathf.Max(3f, Mathf.Round(6f * u));
                    float bx = al == TextAnchor.UpperRight ? x + largura - w : al == TextAnchor.UpperCenter ? cx - w / 2f : x;
                    var barra = new Rect(bx, fundo + 6f * u, w, h);
                    Retangulo(barra.x - 1, barra.y - 1, barra.width + 2, barra.height + 2, new Color(0f, 0f, 0f, 0.6f));
                    Retangulo(barra.x, barra.y, barra.width * k, barra.height, new Color(0.95f, 0.85f, 0.45f, 0.95f));
                    if (textoDaBarra != null)
                    {
                        // (05/12/2026: medida, como as outras linhas; a caixa fixa de 24u cortava a segunda linha)
                        var p = EstilosDoHud.Rotulo(Mathf.RoundToInt(14 * u), FontStyle.Normal, al, true);
                        Linha(new Rect(x, barra.yMax + 4f * u, largura, Altura(p, textoDaBarra, largura)), textoDaBarra, p, new Color(0.9f, 0.88f, 0.8f), s);
                    }
                }
            }
        }

        // as bolinhas deste quadro: as que caem debaixo das letras da lista ficam bem apagadas (a da escolhida, não), e as que
        // se encostam na tela (a menos de 9u de uma já posta) ficam uma só: a escolhida primeiro, depois as do alvo e as de perto
        void DesenharBolas(Rect lista, float u, Color creme)
        {
            var folga = lista.width > 0f ? new Rect(lista.x - 4f * u, lista.y - 2f * u, lista.width + 8f * u, lista.height + 4f * u) : Rect.zero;
            _feitasNaTela.Clear();
            _desenharABola.Clear();
            for (int i = 0; i < _bolasNaTela.Count; i++) _desenharABola.Add(false);
            float encostadas = 81f * u * u;
            for (int tipo = 2; tipo >= 0; tipo--)
                for (int i = 0; i < _bolasNaTela.Count; i++)
                {
                    var b = _bolasNaTela[i];
                    if (b.tipo != tipo) continue;
                    bool perto = false;
                    foreach (var f in _feitasNaTela)
                        if ((f - b.p).sqrMagnitude < encostadas) { perto = true; break; }
                    if (perto) continue;
                    _feitasNaTela.Add(b.p);
                    _desenharABola[i] = true;
                }
            // desenhadas de baixo para cima: as de perto, as do alvo e a escolhida por cima de todas
            for (int tipo = 0; tipo < 3; tipo++)
                for (int i = 0; i < _bolasNaTela.Count; i++)
                {
                    var b = _bolasNaTela[i];
                    if (b.tipo != tipo || !_desenharABola[i]) continue;
                    if (tipo == 2)
                    {
                        Bola(b.p, 19f * u, new Color(0f, 0f, 0f, 0.65f));
                        Bola(b.p, 13f * u, new Color(0.98f, 0.86f, 0.42f, 1f));
                        continue;
                    }
                    float a = b.a * (folga.width > 0f && folga.Contains(b.p) ? 0.15f : 1f);
                    // (a borda escura larga: no chão claro e na neblina o pontinho some sem ela, rodada 5 do teste)
                    Bola(b.p, 13f * u, new Color(0f, 0f, 0f, 0.6f * a));
                    Bola(b.p, 8f * u, new Color(creme.r, creme.g, creme.b, 0.9f * a));
                }
        }

        readonly List<Vector2> _feitasNaTela = new List<Vector2>();
        readonly List<bool> _desenharABola = new List<bool>();

        float Largura(GUIStyle estilo, string texto)
        {
            _linhaDoE.text = texto;
            return estilo.CalcSize(_linhaDoE).x;
        }

        float Altura(GUIStyle estilo, string texto, float largura)
        {
            _linhaDoE.text = texto;
            return estilo.CalcHeight(_linhaDoE, largura);
        }

        // uma linha com a sombra embaixo (a do saque tem o nome na cor da raridade: a sombra vai sem a cor)
        static void Linha(Rect r, string texto, GUIStyle estilo, Color cor, float sombra)
        {
            estilo.normal.textColor = new Color(0f, 0f, 0f, 0.8f * cor.a);
            GUI.Label(new Rect(r.x + sombra, r.y + sombra, r.width, r.height), SemCor(texto), estilo);
            estilo.normal.textColor = cor;
            GUI.Label(r, texto, estilo);
        }
    }
}
