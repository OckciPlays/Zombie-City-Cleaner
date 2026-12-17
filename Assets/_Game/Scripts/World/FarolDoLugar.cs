using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D9a, o projeto 13.3) O jeito do farol: a fogueira (a fumaça cinza de dia, o brilho
    /// alaranjado no escuro) ou o preto (a pedreira do clã: a fumaça preta, mais alta e vista de mais longe, e de noite o feixe
    /// do holofote no lugar do brilho).
    /// </summary>
    public enum EstiloDoFarol : byte { Fogueira, Preto }

    /// <summary>
    /// (11/12/2026, a Parte C, lote 1: o C2c, o projeto 9.5) O farol de um lugar da Parte C: a FumacaDaMata generalizada, local
    /// (cada máquina, sem rede). Por lugar, 0 ou 1 farol, querido pelo <see cref="LugaresNaCena"/> (pelo estado do lugar; no
    /// lote 1, só o lugar de teste tem farol: as fazendas não têm gente). A cada 1 s, pela câmera:
    ///  - de dia: a coluna de fumaça cinza (o ParticleSystem com o cone virado para cima e o ClimaParticula), até 700 m;
    ///  - no escuro: o brilho alaranjado (o clarão que soma luz, de longe) até 400 m, e a luz de ponto sem sombra até 150 m.
    /// O que se vê de longe é desenhado trazido para perto da câmera (a 0,85 do far, na linha do olho e menor na mesma conta:
    /// o mesmo tamanho na tela), como a fumaça da mata. A chuva não apaga o farol (é a chaminé de um lugar com gente; a
    /// fogueira da mata é outra coisa).
    /// </summary>
    public sealed class FarolDoLugar : MonoBehaviour
    {
        const float LuzAte = 150f, LongeDeDia = 700f, LongeNoEscuro = 400f;
        // (11/12/2026, a Parte C, lote 2: o D9a) o farol preto: o alcance (de dia, de noite), a coluna 1,4 × mais alta e o
        // feixe (o comprimento, os diâmetros, a inclinação do vertical, o giro em volta do vertical, a altura sobre o pé)
        const float PretoDeDia = 1500f, PretoNoEscuro = 1200f, AlturaDoPreto = 1.4f;
        const float FeixeComprimento = 140f, FeixeDiametroNaBase = 1f, FeixeDiametroNaPonta = 14f, FeixeInclinacao = 60f, FeixeGiro = 18f, FeixeAltura = 12f;
        const int FeixeLados = 16;
        const float AlfaDaFumaca = 0.6f;
        const float NeblinaPerto = 0.25f, NeblinaLonge = 0.55f, NeblinaDoBrilhoPerto = 0.2f, NeblinaDoBrilhoLonge = 0.5f;
        static readonly int NeblinaId = Shader.PropertyToID("_Neblina");
        static Shader _shader;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() => _shader = null;

        sealed class Farol
        {
            public string Nome;
            public bool Querido;
            public GameObject go;
            public Transform longe;
            public ParticleSystem fumaca, brilhoLonge;
            public Light brilho;
            public Material materialDaFumaca, materialDoBrilho;
            public string Modo = "";
            public float Distancia;
            // (11/12/2026, a Parte C, lote 2: o D9a) o estilo e o feixe do farol preto (null no da fogueira)
            public EstiloDoFarol Estilo;
            public Transform feixe;
            public Material materialDoFeixe;
            public Mesh malhaDoFeixe;
            public float LongeDeDia => Estilo == EstiloDoFarol.Preto ? PretoDeDia : FarolDoLugar.LongeDeDia;
            public float LongeNoEscuro => Estilo == EstiloDoFarol.Preto ? PretoNoEscuro : FarolDoLugar.LongeNoEscuro;
        }

        readonly Dictionary<int, Farol> _farois = new Dictionary<int, Farol>();
        float _proxima;

        /// <summary>Quantos faróis estão acesos (com a fumaça ou o brilho) nesta máquina.</summary>
        public int Acesos { get; private set; }

        /// <summary>
        /// O farol do lugar fica querido, no ponto dado (no mundo: o pé da fumaça). (11/12/2026, a Parte C, lote 2: o D9a) No
        /// <paramref name="estilo"/> dado: trocar o estilo de um farol que já existe refaz o farol.
        /// </summary>
        public void Querer(LugarDaParteC l, Vector3 ponto, EstiloDoFarol estilo = EstiloDoFarol.Fogueira)
        {
            if (l == null) return;
            if (_farois.TryGetValue(l.Indice, out var velho) && velho.Estilo != estilo)
            {
                Destruir(velho);
                _farois.Remove(l.Indice);
            }
            if (!_farois.TryGetValue(l.Indice, out var f))
            {
                f = NovoFarol(l.Nome, estilo);
                _farois[l.Indice] = f;
            }
            if (!f.Querido || (f.go.transform.position - ponto).sqrMagnitude > 0.01f)
            {
                // (no lugar novo, a fumaça velha some: as partículas ficam no quadro da coluna)
                Parar(f);
                f.Modo = "";
            }
            f.Querido = true;
            f.go.transform.position = ponto;
            _proxima = 0f;
        }

        /// <summary>O farol do lugar apaga (e fica guardado para a próxima vez).</summary>
        public void Largar(int lugar)
        {
            if (!_farois.TryGetValue(lugar, out var f) || !f.Querido) return;
            f.Querido = false;
            Mudar(f, "", f.Distancia);
        }

        public bool Querido(int lugar) => _farois.TryGetValue(lugar, out var f) && f.Querido;

        // (como a FumacaDaMata) a cada quadro, os faróis acesos vão para a linha do olho, a 0,85 do far, na escala dele
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var olho = cam.transform.position;
            float perto = cam.farClipPlane * 0.85f;
            foreach (var f in _farois.Values)
            {
                if (f.longe == null || !f.go.activeSelf) continue;
                var real = f.go.transform.position;
                float dist = Vector3.Distance(olho, real);
                float k = dist > perto ? perto / dist : 1f;
                f.longe.position = olho + (real - olho) * k;
                f.longe.localScale = new Vector3(k, k, k);
                // (11/12/2026, a Parte C, lote 2: o D9a) o feixe do farol preto gira em volta do vertical
                if (f.feixe != null && f.feixe.gameObject.activeSelf) f.feixe.localRotation = Quaternion.Euler(0f, Time.time * FeixeGiro % 360f, 0f);
            }
        }

        void Update()
        {
            if (Time.time < _proxima) return;
            _proxima = Time.time + 1f;
            var cam = Camera.main;
            bool escuro = RegrasDaParteB.Escuro;
            int acesos = 0;
            foreach (var f in _farois.Values)
            {
                float dist = cam != null ? Vector3.Distance(cam.transform.position, f.go.transform.position) : float.MaxValue;
                string modo = "";
                // (11/12/2026, a Parte C, lote 2: o D9a) o alcance pelo estilo (o preto vai mais longe)
                if (f.Querido && cam != null)
                    modo = escuro ? (dist <= f.LongeNoEscuro ? "brilho" : "") : (dist <= f.LongeDeDia ? "fumaça" : "");
                Mudar(f, modo, dist);
                if (f.Modo.Length > 0)
                {
                    acesos++;
                    if (f.brilho != null) f.brilho.enabled = f.Modo == "brilho" && dist <= LuzAte;
                    // a neblina: trazida para perto, só uma parte (como a fumaça da mata), mais quanto mais longe de verdade
                    if (f.materialDaFumaca != null) f.materialDaFumaca.SetFloat(NeblinaId, Mathf.Lerp(NeblinaPerto, NeblinaLonge, Mathf.InverseLerp(LuzAte, f.LongeDeDia, dist)));
                    if (f.materialDoBrilho != null) f.materialDoBrilho.SetFloat(NeblinaId, Mathf.Lerp(NeblinaDoBrilhoPerto, NeblinaDoBrilhoLonge, Mathf.InverseLerp(LuzAte, f.LongeNoEscuro, dist)));
                    if (f.materialDoFeixe != null) f.materialDoFeixe.SetFloat(NeblinaId, Mathf.Lerp(NeblinaDoBrilhoPerto, NeblinaDoBrilhoLonge, Mathf.InverseLerp(LuzAte, f.LongeNoEscuro, dist)));
                }
            }
            Acesos = acesos;
        }

        // o modo do farol ("", "fumaça", "brilho"); o log quando ele muda
        void Mudar(Farol f, string modo, float dist)
        {
            f.Distancia = dist;
            if (modo == f.Modo) return;
            f.Modo = modo;
            if (modo.Length == 0)
            {
                Parar(f);
                f.go.SetActive(false);
                Debug.Log($"[Farol] {f.Nome}: apagado{(f.Querido ? $" (longe, {dist:0} m)" : "")}.");
                return;
            }
            if (!f.go.activeSelf) f.go.SetActive(true);
            bool fumaca = modo == "fumaça";
            if (f.fumaca != null)
            {
                if (fumaca && !f.fumaca.isPlaying) f.fumaca.Play();
                else if (!fumaca && f.fumaca.isPlaying) f.fumaca.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (f.brilhoLonge != null)
            {
                if (!fumaca && !f.brilhoLonge.isPlaying) f.brilhoLonge.Play();
                else if (fumaca && f.brilhoLonge.isPlaying) f.brilhoLonge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (f.brilho != null && fumaca) f.brilho.enabled = false;
            if (f.feixe != null) f.feixe.gameObject.SetActive(!fumaca);   // (11/12/2026, a Parte C, lote 2: o D9a) o feixe, de noite
            Debug.Log($"[Farol] {f.Nome}: ligado ({(f.feixe != null && !fumaca ? "o feixe" : modo)}{(f.Estilo == EstiloDoFarol.Preto ? ", preto" : "")}) a {dist:0} m.");
        }

        static void Parar(Farol f)
        {
            if (f.fumaca != null) f.fumaca.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (f.brilhoLonge != null) f.brilhoLonge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (f.brilho != null) f.brilho.enabled = false;
            if (f.feixe != null) f.feixe.gameObject.SetActive(false);   // (11/12/2026, a Parte C, lote 2: o D9a)
        }

        // a coluna (a cópia da FumacaDaMata.NovaColuna, com o nome do lugar). (11/12/2026, a Parte C, lote 2: o D9a) O preto: a
        // fumaça preta, a coluna 1,4 × mais alta, sem a luz de ponto e sem o brilho (no lugar dele, o feixe)
        Farol NovoFarol(string nome, EstiloDoFarol estilo = EstiloDoFarol.Fogueira)
        {
            bool preto = estilo == EstiloDoFarol.Preto;
            var go = new GameObject($"Farol: {nome}{(preto ? " (preto)" : "")}");
            go.transform.SetParent(transform, false);
            var f = new Farol { Nome = nome, go = go, Estilo = estilo };

            var longe = new GameObject("De longe").transform;
            longe.SetParent(go.transform, false);
            f.longe = longe;

            // a fumaça: partículas grandes, cinza claro com alfa baixo, subindo a 2 m/s por uns 20 s (uns 40 m)
            var fumacaGo = new GameObject("Fumaça");
            fumacaGo.transform.SetParent(longe, false);
            fumacaGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var ps = fumacaGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 5f;
            main.startLifetime = preto ? 20f * AlturaDoPreto : 20f;   // (o preto: a coluna 1,4 × mais alta)
            main.startSpeed = 2f;
            main.startSize = new ParticleSystem.MinMaxCurve(4f, 10f);
            main.startColor = preto ? new Color(0.12f, 0.11f, 0.10f, 0.75f) : new Color(0.62f, 0.62f, 0.62f, AlfaDaFumaca);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = preto ? 56 : 40;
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
            g.SetKeys(preto
                          ? new[] { new GradientColorKey(new Color(0.18f, 0.18f, 0.18f), 0f), new GradientColorKey(new Color(0.35f, 0.35f, 0.35f), 1f) }
                          : new[] { new GradientColorKey(new Color(0.75f, 0.75f, 0.75f), 0f), new GradientColorKey(new Color(0.85f, 0.85f, 0.85f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            cor.color = g;
            var tamanho = ps.sizeOverLifetime;
            tamanho.enabled = true;
            tamanho.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
            var r = fumacaGo.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            f.materialDaFumaca = NovoMaterial($"Farol: {nome} (fumaça{(preto ? " preta" : "")})", preto ? new Color(0.45f, 0.43f, 0.4f, 1f) : new Color(0.8f, 0.8f, 0.8f, 1f), 1f, NeblinaPerto, false);
            r.sharedMaterial = f.materialDaFumaca;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.Distance;
            f.fumaca = ps;

            // (11/12/2026, a Parte C, lote 2: o D9a) o preto não tem a luz de ponto nem o brilho: de noite, o feixe
            if (preto)
            {
                NovoFeixe(f, longe, nome);
                go.SetActive(false);
                return f;
            }

            // a luz de ponto alaranjada, fraca, sem sombra, a 1 m do pé (só perto: ela acende o chão em volta)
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
            f.brilho = luz;

            // o brilho de longe: o clarão alaranjado que soma luz, tremendo devagar, a 3 m do pé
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
            f.materialDoBrilho = NovoMaterial($"Farol: {nome} (brilho)", new Color(3.5f, 1.5f, 0.4f, 1f), 0f, NeblinaDoBrilhoPerto, true);
            rb.sharedMaterial = f.materialDoBrilho;
            rb.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rb.receiveShadows = false;
            f.brilhoLonge = pb;

            go.SetActive(false);
            return f;
        }

        // o material das partículas do clima (o ClimaParticula, numa pasta Resources: vai no build), um por farol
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

        // (11/12/2026, a Parte C, lote 2: o D9a) o feixe do farol preto, no "De longe" (trazido para perto como a fumaça): o
        // cone de 16 lados, de Ø 1 m a Ø 14 m em 140 m, ao longo do +y do cone, inclinado 60° do vertical e girado em volta do
        // vertical pelo LateUpdate; o material soma a luz (a cor nos vértices: cheia no pé, nada na ponta). É só decoração.
        void NovoFeixe(Farol f, Transform longe, string nome)
        {
            var pivo = new GameObject("Feixe").transform;
            pivo.SetParent(longe, false);
            pivo.localPosition = new Vector3(0f, FeixeAltura, 0f);
            var cone = new GameObject("Cone");
            cone.transform.SetParent(pivo, false);
            cone.transform.localRotation = Quaternion.Euler(FeixeInclinacao, 0f, 0f);
            var v = new Vector3[FeixeLados * 2];
            var c = new Color[FeixeLados * 2];
            var uv = new Vector2[FeixeLados * 2];
            var tri = new int[FeixeLados * 6];
            float r0 = FeixeDiametroNaBase * 0.5f, r1 = FeixeDiametroNaPonta * 0.5f;
            for (int i = 0; i < FeixeLados; i++)
            {
                float a = i * Mathf.PI * 2f / FeixeLados, cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                v[i] = new Vector3(cx * r0, 0f, cz * r0);
                v[FeixeLados + i] = new Vector3(cx * r1, FeixeComprimento, cz * r1);
                c[i] = Color.white;
                c[FeixeLados + i] = new Color(1f, 1f, 1f, 0f);
                uv[i] = new Vector2(i / (float)FeixeLados, 0f);
                uv[FeixeLados + i] = new Vector2(i / (float)FeixeLados, 1f);
                int j = (i + 1) % FeixeLados, k = i * 6;
                tri[k] = i; tri[k + 1] = FeixeLados + i; tri[k + 2] = FeixeLados + j;
                tri[k + 3] = i; tri[k + 4] = FeixeLados + j; tri[k + 5] = j;
            }
            var malha = new Mesh { name = $"Farol: {nome} (feixe)" };
            malha.vertices = v;
            malha.colors = c;
            malha.uv = uv;
            malha.triangles = tri;
            malha.RecalculateBounds();
            cone.AddComponent<MeshFilter>().sharedMesh = malha;
            var r = cone.AddComponent<MeshRenderer>();
            // (a cor (0,9; 0,9; 0,8) × 0,25, somando luz; o ClimaParticula desenha as duas faces: o _Cull dele começa em 0)
            f.materialDoFeixe = NovoMaterial($"Farol: {nome} (feixe)", new Color(0.9f * 0.25f, 0.9f * 0.25f, 0.8f * 0.25f, 1f), 0f, NeblinaDoBrilhoPerto, true);
            if (f.materialDoFeixe != null) f.materialDoFeixe.SetFloat("_Forma", 1f);   // (liso: a cor dos vértices faz o fim)
            r.sharedMaterial = f.materialDoFeixe;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            f.feixe = pivo;
            f.malhaDoFeixe = malha;
            pivo.gameObject.SetActive(false);
        }

        // (11/12/2026, a Parte C, lote 2: o D9a) o farol sai de vez (a troca de estilo e o OnDestroy)
        static void Destruir(Farol f)
        {
            if (f.go != null) Destroy(f.go);
            if (f.materialDaFumaca != null) Destroy(f.materialDaFumaca);
            if (f.materialDoBrilho != null) Destroy(f.materialDoBrilho);
            if (f.materialDoFeixe != null) Destroy(f.materialDoFeixe);
            if (f.malhaDoFeixe != null) Destroy(f.malhaDoFeixe);
        }

        void OnDestroy()
        {
            foreach (var f in _farois.Values) Destruir(f);
            _farois.Clear();
        }
    }
}
