using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// A fumaça de longe dos acampamentos da mata (10/12/2026, a Parte B do Docs/32: a etapa 5): o que faz o jogador achar os
    /// acampamentos sem o mapa. Local (cada máquina monta a sua, pela lista da rede), sem rede nova. A cada 1 s olha a câmera:
    ///  - de dia e sem chuva: uma coluna de fumaça cinza (partículas grandes, alfa baixo, subindo uns 40 m) em cima da
    ///    fogueira dos acampamentos entre 150 m e 700 m;
    ///  - no escuro: sem fumaça, um ponto de luz alaranjada a 1 m da fogueira, entre 150 m e 400 m;
    ///  - até 3 ao mesmo tempo (as mais perto); o Vazio e a fogueira apagada pela chuva não têm nada. Mais perto que 150 m, a
    ///    fogueira de verdade (das peças) já aparece.
    /// As colunas são desligadas (não destruídas) quando sobram. O F1 liga todas, ignorando os 150 m (para a foto).
    /// (10/12/2026, o conserto da fumaça: ela não aparecia em foto nenhuma) Como o resto do clima (ClimaNaTela):
    ///  - a câmera só desenha até 150 m (90 na Média, 70 na Baixa): a coluna e o brilho de longe são desenhados trazidos para
    ///    perto (a 0,85 do far, na mesma linha do olho e menores na mesma conta: o mesmo tamanho na tela), como o raio longe;
    ///  - o material é o ClimaParticula (o ponto macio), com a neblina só em parte (a de 0,017 por metro apagava tudo a 90 m);
    ///  - o cone sobe (a forma Cone sai no +Z dela: a fumaça corria deitada, rente ao chão, 40 m para o lado);
    ///  - no escuro, além da luz de ponto (que só acende o chão perto, que de longe nem é desenhado), um brilho que soma luz.
    /// </summary>
    public class FumacaDaMata : MonoBehaviour
    {
        const float Perto = 150f, LongeDeDia = 700f, LongeNoEscuro = 400f;
        const int Colunas = 3;
        // (10/12/2026, o conserto) o alfa da fumaça (o ponto macio cobre bem menos que o quadrado cheio de antes) e quanto da
        // neblina ela pega, de 150 m a 700 m (o brilho, de 150 m a 400 m)
        const float AlfaDaFumaca = 0.6f;
        const float NeblinaPerto = 0.25f, NeblinaLonge = 0.55f, NeblinaDoBrilhoPerto = 0.2f, NeblinaDoBrilhoLonge = 0.5f;
        static readonly int NeblinaId = Shader.PropertyToID("_Neblina");

        /// <summary>F1: todas as colunas desta máquina, sem a distância mínima e sem o limite de 3.</summary>
        public static bool MostrarTodas;

        sealed class Coluna
        {
            public GameObject go;
            public ParticleSystem fumaca;
            public Light brilho;
            public int acampamento = -1;   // o acampamento de agora (-1: livre)
            // (10/12/2026, o conserto) o que é desenhado trazido para perto da câmera (a fumaça e o brilho de longe), o brilho
            // que soma luz e os materiais desta coluna (a neblina de cada uma depende da distância)
            public Transform longe;
            public ParticleSystem brilhoLonge;
            public Material materialDaFumaca, materialDoBrilho;
            public float distancia;
        }

        readonly List<Coluna> _colunas = new List<Coluna>();
        readonly List<(float d, int a)> _candidatos = new List<(float, int)>(16);
        static Shader _shader;
        float _proxima, _proximoLog = -999f;
        int _visiveisLogadas = 0;   // (10/12/2026, o teste C0.02) começava em -1: o "0 colunas" saía no menu e no Dia 0

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            MostrarTodas = false;
            _shader = null;
        }

        // (10/12/2026, o conserto) a cada quadro, as colunas ligadas vão para a linha do olho, a 0,85 do far, na escala dele: a
        // câmera não desenha além do far, e o shader ainda segura o que passa (ClimaParticula). Mais perto que isso, no lugar.
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var olho = cam.transform.position;
            float perto = cam.farClipPlane * 0.85f;
            foreach (var c in _colunas)
            {
                if (c.longe == null || !c.go.activeSelf) continue;
                var real = c.go.transform.position;
                float dist = Vector3.Distance(olho, real);
                float k = dist > perto ? perto / dist : 1f;
                c.longe.position = olho + (real - olho) * k;
                c.longe.localScale = new Vector3(k, k, k);
            }
        }

        void Update()
        {
            if (Time.time < _proxima) return;
            _proxima = Time.time + 1f;
            int visiveis = Conferir();
            // o log: quando o número muda, no máximo uma linha a cada 10 s
            if (visiveis != _visiveisLogadas && Time.time - _proximoLog >= 10f)
            {
                _proximoLog = Time.time;
                _visiveisLogadas = visiveis;
                Debug.Log($"[Mata] Fumaça: {visiveis} {(visiveis == 1 ? "coluna visível" : "colunas visíveis")} desta máquina.");
            }
        }

        int Conferir()
        {
            var cam = Camera.main;
            var m = AcampamentosDaMata.Instancia;
            _candidatos.Clear();
            bool escuro = RegrasDaParteB.Escuro;
            bool chovendo = World.Tempo.Chuva > ConstrucoesNoMundo.ChuvaQueMolha || (m != null && m.FogueirasApagadas);
            if (cam != null && m != null && RegrasDaParteB.Ligada && !(chovendo && !escuro))
            {
                float longe = escuro ? LongeNoEscuro : LongeDeDia;
                float minimo = MostrarTodas ? 0f : Perto;
                var olho = cam.transform.position;
                for (int a = 0; a < m.Quantos; a++)
                {
                    var d = m.Dados(a);
                    if (d.estado == (byte)EstadoDaMata.Vazio) continue;
                    float dx = d.centro.x - olho.x, dz = d.centro.z - olho.z;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist < minimo || (!MostrarTodas && dist > longe)) continue;
                    _candidatos.Add((dist, a));
                }
                if (escuro && chovendo) _candidatos.Clear();   // (a chuva apaga a fogueira: no escuro, nem o brilho)
                _candidatos.Sort((x, y) => x.d.CompareTo(y.d));
            }
            int quantas = MostrarTodas ? _candidatos.Count : Mathf.Min(Colunas, _candidatos.Count);
            // cada coluna fica com o acampamento dela enquanto ele continua entre os escolhidos (as partículas ficam no
            // mundo: trocar a coluna de lugar deixava o resto da fumaça velha no outro acampamento)
            foreach (var c in _colunas)
            {
                bool continua = false;
                for (int k = 0; k < quantas && !continua; k++) continua = _candidatos[k].a == c.acampamento;
                if (!continua) c.acampamento = -1;
            }
            for (int k = 0; k < quantas; k++)
            {
                int a = _candidatos[k].a;
                var c = ColunaDo(a);
                var d = m.Dados(a);
                c.go.transform.position = d.centro;
                c.distancia = _candidatos[k].d;
                if (!c.go.activeSelf) c.go.SetActive(true);
                bool fumaca = !escuro;
                if (c.fumaca != null)
                {
                    if (fumaca && !c.fumaca.isPlaying) c.fumaca.Play();
                    else if (!fumaca && c.fumaca.isPlaying) c.fumaca.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                if (c.brilho != null && c.brilho.enabled == fumaca) c.brilho.enabled = !fumaca;
                if (c.brilhoLonge != null)
                {
                    if (!fumaca && !c.brilhoLonge.isPlaying) c.brilhoLonge.Play();
                    else if (fumaca && c.brilhoLonge.isPlaying) c.brilhoLonge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                // a neblina: trazida para perto, a coluna pegaria a neblina de uns 130 m (quase nada sobra com 0,017 por metro):
                // só uma parte, e mais quanto mais longe ela está de verdade
                if (c.materialDaFumaca != null) c.materialDaFumaca.SetFloat(NeblinaId, Mathf.Lerp(NeblinaPerto, NeblinaLonge, Mathf.InverseLerp(Perto, LongeDeDia, c.distancia)));
                if (c.materialDoBrilho != null) c.materialDoBrilho.SetFloat(NeblinaId, Mathf.Lerp(NeblinaDoBrilhoPerto, NeblinaDoBrilhoLonge, Mathf.InverseLerp(Perto, LongeNoEscuro, c.distancia)));
            }
            foreach (var c in _colunas)
            {
                if (c.acampamento >= 0 || !c.go.activeSelf) continue;
                if (c.fumaca != null) c.fumaca.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (c.brilhoLonge != null) c.brilhoLonge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                c.go.SetActive(false);
            }
            return quantas;
        }

        // a coluna que já é do acampamento; senão, uma livre (limpa: a fumaça velha era de outro lugar); senão, uma nova
        Coluna ColunaDo(int a)
        {
            foreach (var c in _colunas) if (c.acampamento == a) return c;
            foreach (var c in _colunas)
            {
                if (c.acampamento >= 0) continue;
                if (c.fumaca != null) c.fumaca.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (c.brilhoLonge != null) c.brilhoLonge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                c.acampamento = a;
                return c;
            }
            var nova = NovaColuna(_colunas.Count);
            nova.acampamento = a;
            _colunas.Add(nova);
            return nova;
        }

        Coluna NovaColuna(int k)
        {
            var go = new GameObject($"Fumaça da mata {k}");
            go.transform.SetParent(transform, false);
            var c = new Coluna { go = go };

            // (10/12/2026, o conserto) o que se vê de longe fica num filho que o LateUpdate traz para perto da câmera, na escala
            // da distância: a simulação é local e a escala é a da hierarquia, para a coluna inteira encolher junto
            var longe = new GameObject("De longe").transform;
            longe.SetParent(go.transform, false);
            c.longe = longe;

            // a fumaça: partículas grandes, cinza claro com alfa baixo, subindo a 2 m/s por uns 20 s (uns 40 m)
            var fumacaGo = new GameObject("Fumaça");
            fumacaGo.transform.SetParent(longe, false);
            fumacaGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var ps = fumacaGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 5f;
            main.startLifetime = 20f;
            main.startSpeed = 2f;
            main.startSize = new ParticleSystem.MinMaxCurve(4f, 10f);
            main.startColor = new Color(0.62f, 0.62f, 0.62f, AlfaDaFumaca);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.gravityModifier = 0f;
            var emissao = ps.emission;
            emissao.rateOverTime = 2f;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Cone;
            forma.angle = 6f;
            forma.radius = 0.6f;
            forma.rotation = new Vector3(-90f, 0f, 0f);   // (o cone sai no +Z dele: virado para cima)
            var cor = ps.colorOverLifetime;
            cor.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.75f, 0.75f, 0.75f), 0f), new GradientColorKey(new Color(0.85f, 0.85f, 0.85f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            cor.color = g;
            var tamanho = ps.sizeOverLifetime;
            tamanho.enabled = true;
            tamanho.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));   // (abrindo no alto)
            var r = fumacaGo.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            c.materialDaFumaca = NovoMaterial("Fumaça da mata", new Color(0.8f, 0.8f, 0.8f, 1f), 1f, NeblinaPerto, false);
            r.sharedMaterial = c.materialDaFumaca;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.Distance;
            c.fumaca = ps;

            // o brilho no escuro: uma luz de ponto alaranjada, fraca, sem sombra, a 1 m da fogueira
            var luzGo = new GameObject("Brilho");
            luzGo.transform.SetParent(go.transform, false);
            luzGo.transform.localPosition = new Vector3(0f, 1f, 0f);
            var luz = luzGo.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.range = 12f;
            luz.intensity = 1.4f;
            luz.color = new Color(1f, 0.55f, 0.2f);
            luz.shadows = LightShadows.None;
            luz.enabled = false;
            c.brilho = luz;

            // (10/12/2026, o conserto) o brilho de longe: a luz de ponto só acende o chão em volta, e de longe esse chão nem é
            // desenhado; um clarão alaranjado que soma luz (como as faíscas do ClimaNaTela), tremendo devagar, a 3 m da fogueira
            var brilhoGo = new GameObject("Brilho de longe");
            brilhoGo.transform.SetParent(longe, false);
            brilhoGo.transform.localPosition = new Vector3(0f, 3f, 0f);
            var pb = brilhoGo.AddComponent<ParticleSystem>();
            pb.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var mb = pb.main;
            mb.loop = true;
            mb.playOnAwake = false;
            mb.duration = 2f;
            mb.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            mb.startSpeed = 0f;
            mb.startSize = new ParticleSystem.MinMaxCurve(8f, 12f);
            mb.startColor = new Color(1f, 1f, 1f, 0.6f);
            mb.maxParticles = 4;
            mb.simulationSpace = ParticleSystemSimulationSpace.Local;
            mb.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var eb = pb.emission;
            eb.rateOverTime = 1.5f;
            var fb = pb.shape;
            fb.shapeType = ParticleSystemShapeType.Sphere;
            fb.radius = 0.4f;
            var cb = pb.colorOverLifetime;
            cb.enabled = true;
            var gb = new Gradient();
            gb.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            cb.color = gb;
            var rb = brilhoGo.GetComponent<ParticleSystemRenderer>();
            rb.renderMode = ParticleSystemRenderMode.Billboard;
            c.materialDoBrilho = NovoMaterial("Brilho da mata", new Color(3.5f, 1.5f, 0.4f, 1f), 0f, NeblinaDoBrilhoPerto, true);
            rb.sharedMaterial = c.materialDoBrilho;
            rb.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rb.receiveShadows = false;
            c.brilhoLonge = pb;

            go.SetActive(false);
            return c;
        }

        // (10/12/2026, o conserto) o material das partículas do clima (ClimaParticula: o ponto macio, a luz da cena, a neblina em
        // parte; fica numa pasta Resources, vai no build), um por coluna (a neblina de cada uma muda com a distância). Antes era o
        // M_Fumaca do cigarro: sem textura (o cigarro usa malhas de icosfera), cada partícula virava um quadrado chapado.
        static Material NovoMaterial(string nome, Color cor, float luz, float neblina, bool soma)
        {
            if (_shader == null) _shader = Shader.Find("ZombieCityCleaner/ClimaParticula");
            if (_shader == null) _shader = Resources.Load<Shader>("ClimaParticula");
            if (_shader == null)
            {
                var reserva = Shader.Find("Sprites/Default");
                return reserva != null ? new Material(reserva) { name = nome + " (reserva)", color = new Color(0.75f, 0.75f, 0.75f, 0.35f) } : null;
            }
            var m = new Material(_shader) { name = nome };
            m.SetColor("_Cor", cor);
            m.SetFloat("_Forma", 0f);
            m.SetFloat("_Luz", luz);
            m.SetFloat(NeblinaId, neblina);
            m.SetFloat("_Origem", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_Destino", (float)(soma ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            return m;
        }

        void OnDestroy()
        {
            foreach (var c in _colunas)
            {
                if (c.go != null) Destroy(c.go);
                if (c.materialDaFumaca != null) Destroy(c.materialDaFumaca);
                if (c.materialDoBrilho != null) Destroy(c.materialDoBrilho);
            }
            _colunas.Clear();
        }
    }
}
