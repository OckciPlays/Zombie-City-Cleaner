using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// A cena das animações do Mixamo, o antes e o depois (26/11/2026, a pedido do Pedro: "Monte uma cena separada do jogo com
    /// essas novas animações, também comparadas com as antigas"; Scenes/Exemplos/AnimacoesDoMixamo.unity, montada pelo menu
    /// Zombie City Cleaner > Exemplos > Animações do Mixamo (antes e depois)). Cada quadro é uma comparação: à esquerda o de
    /// hoje (o que o jogo tocava antes), à direita o novo, andando pelo mesmo caminho e na mesma velocidade do jogo; no fim,
    /// as que baixamos e ainda não têm lugar no jogo. Sem a rede, a IA nem o jogador: só os corpos tocando os clipes (pelos
    /// Playables, sem controlador) e andando pelo caminho de cada um.
    /// No Play: ← e → (ou 1 a 9) trocam o quadro; Espaço pausa; − e + mudam a velocidade (de 0,1× a 2×); R recomeça; o mouse
    /// (um botão segurado) gira a câmera em volta e a roda aproxima; H esconde o texto.
    /// </summary>
    public class VitrineDoMixamo : MonoBehaviour
    {
        public enum Caminho { Parado, Reto, Girando, PuloNovo, PuloAntigo, Curva }

        [System.Serializable]
        public class Figura
        {
            public Animator animador;
            [Tooltip("O nome embaixo dela.")] public string nome;
            [Tooltip("Os clipes, misturados pelos pesos (o correr na diagonal: dois).")] public AnimationClip[] clipes;
            public float[] pesos;
            [Tooltip("O ritmo dos clipes (o da árvore da locomoção do jogo).")] public float ritmo = 1f;
            public Caminho caminho;
            [Tooltip("Reto: m/s, no espaço da figura.")] public Vector3 velocidade;
            [Tooltip("Reto: anda isso e volta ao começo.")] public float distancia = 3f;
            [Tooltip("Girando: graus por segundo.")] public float giro;
            [Tooltip("Os que não andam em laço: parados no último quadro por esse tempo antes de recomeçar.")] public float pausa = 0.8f;
            [Tooltip("Curva: o quanto a raiz andou em cada quadro (30 por segundo), no espaço da figura (o caminho do quadril que o Blender tirou do clipe).")]
            public Vector3[] curva;
            [Tooltip("Os braços (do peito para cima), como no jogo: a camada da arma ou do item na mão, por cima das pernas. Vazio: o corpo todo do clipe.")]
            public AnimationClip bracos;
            public AvatarMask mascaraDosBracos;
            [System.NonSerialized] public AnimationClipPlayable tocandoOsBracos;
            [System.NonSerialized] public Vector3 inicio;
            [System.NonSerialized] public Quaternion giroInicial;
            [System.NonSerialized] public PlayableGraph grafo;
            [System.NonSerialized] public List<AnimationClipPlayable> tocando;
            [System.NonSerialized] public float tempo;
        }

        [System.Serializable]
        public class Quadro
        {
            public string titulo;
            [TextArea] public string explicacao;
            public Transform foco;
            public float distancia = 8f;
            public Figura[] figuras;
        }

        public Quadro[] quadros;
        public Camera cameraDaCena;

        int _atual;
        float _velocidade = 1f, _giro, _inclinacao = 12f, _dist = 8f;
        bool _pausado, _semTexto;
        Vector3 _alvo;
        GUIStyle _titulo, _texto, _nome;

        // o pulo novo como no jogo: a janela típica (o peito a 45 cm da parede, a parede de 20 cm, o peitoril a 85 cm)
        static readonly PuloDaJanela.Janela JanelaTipica = new PuloDaJanela.Janela { distancia = 0.45f, parede = 0.20f, peitoril = 0.85f };
        // o pulo de antes (o PuloDaJanela até 26/11/2026): a raiz ia 1,15 m pela SmoothStep em 1,25 s, a janela a 40 cm
        const float DuracaoDoAntigo = 30f / 24f, FrenteDoAntigo = 0.40f + 0.20f + 0.55f;

        void Start()
        {
            foreach (var q in quadros)
                foreach (var f in q.figuras)
                {
                    if (f.animador == null) continue;
                    f.inicio = f.animador.transform.position;
                    f.giroInicial = f.animador.transform.rotation;
                    f.animador.applyRootMotion = false;
                    f.grafo = PlayableGraph.Create("Vitrine " + f.nome);
                    f.grafo.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var saida = AnimationPlayableOutput.Create(f.grafo, "corpo", f.animador);
                    var mistura = AnimationMixerPlayable.Create(f.grafo, f.clipes.Length);
                    f.tocando = new List<AnimationClipPlayable>();
                    for (int i = 0; i < f.clipes.Length; i++)
                    {
                        var p = AnimationClipPlayable.Create(f.grafo, f.clipes[i]);
                        p.SetApplyFootIK(false);
                        f.grafo.Connect(p, 0, mistura, i);
                        mistura.SetInputWeight(i, f.pesos != null && i < f.pesos.Length ? f.pesos[i] : 1f / f.clipes.Length);
                        f.tocando.Add(p);
                    }
                    if (f.bracos != null && f.mascaraDosBracos != null)
                    {
                        // a camada dos braços, como a "Braços" do controlador do corpo (a máscara do peito para cima)
                        var camadas = AnimationLayerMixerPlayable.Create(f.grafo, 2);
                        f.grafo.Connect(mistura, 0, camadas, 0);
                        f.tocandoOsBracos = AnimationClipPlayable.Create(f.grafo, f.bracos);
                        f.grafo.Connect(f.tocandoOsBracos, 0, camadas, 1);
                        camadas.SetInputWeight(0, 1f);
                        camadas.SetInputWeight(1, 1f);
                        camadas.SetLayerMaskFromAvatarMask(1, f.mascaraDosBracos);
                        saida.SetSourcePlayable(camadas);
                    }
                    else saida.SetSourcePlayable(mistura);
                    f.grafo.Play();
                }
            Mostrar(0);
        }

        void OnDestroy()
        {
            if (quadros == null) return;
            foreach (var q in quadros)
                foreach (var f in q.figuras)
                    if (f.grafo.IsValid()) f.grafo.Destroy();
        }

        void Mostrar(int i)
        {
            if (quadros == null || quadros.Length == 0) return;
            _atual = (i % quadros.Length + quadros.Length) % quadros.Length;
            var q = quadros[_atual];
            _dist = q.distancia;
            _giro = 0f;
            _inclinacao = 12f;
            Recomecar(q);
            if (q.foco != null) _alvo = q.foco.position;
        }

        static void Recomecar(Quadro q)
        {
            foreach (var f in q.figuras) f.tempo = 0f;
        }

        void Update()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k != null)
            {
                if (k.rightArrowKey.wasPressedThisFrame) Mostrar(_atual + 1);
                if (k.leftArrowKey.wasPressedThisFrame) Mostrar(_atual - 1);
                for (int n = 0; n < 9; n++)
                    if (k[Key.Digit1 + n].wasPressedThisFrame && n < quadros.Length) Mostrar(n);
                if (k.spaceKey.wasPressedThisFrame) _pausado = !_pausado;
                if (k.rKey.wasPressedThisFrame) Recomecar(quadros[_atual]);
                if (k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame) _velocidade = Mathf.Max(0.1f, _velocidade - 0.1f);
                if (k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame) _velocidade = Mathf.Min(2f, _velocidade + 0.1f);
                if (k.hKey.wasPressedThisFrame) _semTexto = !_semTexto;
            }
            if (m != null)
            {
                if (m.leftButton.isPressed || m.rightButton.isPressed)
                {
                    var d = m.delta.ReadValue();
                    _giro += d.x * 0.25f;
                    _inclinacao = Mathf.Clamp(_inclinacao - d.y * 0.2f, -5f, 70f);
                }
                float roda = m.scroll.ReadValue().y;
                if (Mathf.Abs(roda) > 0.01f) _dist = Mathf.Clamp(_dist * (roda > 0f ? 0.9f : 1.1f), 2f, 40f);
            }

            float dt = _pausado ? 0f : Time.deltaTime * _velocidade;
            foreach (var q in quadros)
                foreach (var f in q.figuras)
                    if (f.animador != null && f.grafo.IsValid()) Animar(f, q == quadros[_atual] ? dt : Time.deltaTime);

            if (cameraDaCena != null)
            {
                var q = quadros[_atual];
                if (q.foco != null) _alvo = Vector3.Lerp(_alvo, q.foco.position, 1f - Mathf.Exp(-6f * Time.deltaTime));
                var giro = Quaternion.Euler(_inclinacao, _giro, 0f);
                cameraDaCena.transform.SetPositionAndRotation(_alvo + giro * new Vector3(0f, 0f, -_dist), giro);
            }
        }

        // o tempo de cada um, o caminho e o clipe nesse tempo
        static void Animar(Figura f, float dt)
        {
            f.tempo += dt;
            var t = f.animador.transform;
            switch (f.caminho)
            {
                case Caminho.Reto:
                {
                    float vel = f.velocidade.magnitude;
                    float volta = vel > 0.01f ? f.distancia / vel : 1f;
                    float tc = f.tempo % volta;
                    t.SetPositionAndRotation(f.inicio + f.giroInicial * (f.velocidade * tc), f.giroInicial);
                    TocarEmLaco(f, f.tempo * f.ritmo);
                    break;
                }
                case Caminho.Girando:
                    t.SetPositionAndRotation(f.inicio, f.giroInicial * Quaternion.Euler(0f, f.giro * f.tempo, 0f));
                    TocarEmLaco(f, f.tempo * f.ritmo);
                    break;
                case Caminho.PuloNovo:
                {
                    float ciclo = PuloDaJanela.Duracao + f.pausa, tj = Mathf.Min(f.tempo % ciclo, PuloDaJanela.Duracao);
                    var c = PuloDaJanela.CaminhoDaRaiz(JanelaTipica, tj);
                    t.SetPositionAndRotation(f.inicio + f.giroInicial * new Vector3(0f, c.y, c.x), f.giroInicial);
                    TocarNoTempo(f, tj);
                    break;
                }
                case Caminho.PuloAntigo:
                {
                    float ciclo = DuracaoDoAntigo + f.pausa, tj = Mathf.Min(f.tempo % ciclo, DuracaoDoAntigo);
                    float a = FrenteDoAntigo * Mathf.SmoothStep(0f, 1f, tj / DuracaoDoAntigo);
                    t.SetPositionAndRotation(f.inicio + f.giroInicial * new Vector3(0f, 0f, a), f.giroInicial);
                    TocarNoTempo(f, tj);
                    break;
                }
                case Caminho.Curva when f.curva != null && f.curva.Length > 1:
                {
                    float duracao = f.clipes[0].length, ciclo = duracao + f.pausa, tj = Mathf.Min(f.tempo % ciclo, duracao);
                    float q = Mathf.Clamp(tj * 30f, 0f, f.curva.Length - 1.001f);
                    int i = (int)q;
                    var andou = Vector3.Lerp(f.curva[i], f.curva[i + 1], q - i);
                    t.SetPositionAndRotation(f.inicio + f.giroInicial * andou, f.giroInicial);
                    TocarNoTempo(f, tj);
                    break;
                }
                default:
                    t.SetPositionAndRotation(f.inicio, f.giroInicial);
                    TocarEmLaco(f, f.tempo * f.ritmo);
                    break;
            }
            if (f.tocandoOsBracos.IsValid()) f.tocandoOsBracos.SetTime(f.tempo % Mathf.Max(0.01f, f.bracos.length));
            f.grafo.Evaluate(0f);
        }

        // em laço; os que não são laço param no último quadro por um tempo e recomeçam
        static void TocarEmLaco(Figura f, float t)
        {
            for (int i = 0; i < f.tocando.Count; i++)
            {
                var c = f.clipes[i];
                float tempo = c.isLooping ? t % Mathf.Max(0.01f, c.length) : Mathf.Min(t % (c.length + f.pausa), c.length);
                f.tocando[i].SetTime(tempo);
            }
        }

        static void TocarNoTempo(Figura f, float t)
        {
            foreach (var p in f.tocando) p.SetTime(t);
        }

        void OnGUI()
        {
            if (quadros == null || quadros.Length == 0) return;
            if (_titulo == null)
            {
                _titulo = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, wordWrap = true };
                _titulo.normal.textColor = Color.white;
                _texto = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.UpperCenter, wordWrap = true };
                _texto.normal.textColor = new Color(0.85f, 0.87f, 0.9f);
                _nome = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, wordWrap = true };
                _nome.normal.textColor = new Color(1f, 0.92f, 0.6f);
            }
            if (_semTexto) return;
            var q = quadros[_atual];
            float w = Screen.width;
            Sombra(new Rect(40f, 16f, w - 80f, 40f), $"{_atual + 1} de {quadros.Length}: {q.titulo}", _titulo);
            Sombra(new Rect(80f, 58f, w - 160f, 90f), q.explicacao, _texto);
            if (cameraDaCena != null)
                foreach (var f in q.figuras)
                {
                    if (f.animador == null) continue;
                    var tela = cameraDaCena.WorldToScreenPoint(f.inicio + Vector3.down * 0.15f);
                    if (tela.z <= 0f) continue;
                    Sombra(new Rect(tela.x - 130f, Screen.height - tela.y, 260f, 60f), f.nome, _nome);
                }
            Sombra(new Rect(40f, Screen.height - 34f, w - 80f, 28f),
                   $"← → trocam o quadro · Espaço {(_pausado ? "continua" : "pausa")} · − + velocidade {_velocidade:0.0}× · R recomeça · o mouse gira, a roda aproxima · H esconde o texto", _texto);
        }

        static void Sombra(Rect r, string s, GUIStyle estilo)
        {
            var cor = estilo.normal.textColor;
            estilo.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), s, estilo);
            estilo.normal.textColor = cor;
            GUI.Label(r, s, estilo);
        }
    }
}
