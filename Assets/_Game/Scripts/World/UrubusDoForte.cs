using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10a, o projeto 7.6) Os 6 urubus de enfeite do Fort Crowley, nesta máquina (sem rede,
    /// sem som, sem colisão), na peça "Urubus" da mãe (montada a 1.500 m: o sinal de longe da base). De dia, rodando a 45–65 m
    /// de altura em volta do S1 (0,15 rad/s, cada um num raio de 20–40 m e numa fase); de noite (das 19h às 6h), pousados e
    /// parados nos 6 pontos de cima do hangar (S3) e do helicóptero (S4). Desenhados pelo Graphics.RenderMesh com a malha do kit
    /// (<see cref="KitDoForte.Urubu"/>: 24 triângulos de asa aberta, 12 pousado; 144 no total) e o material da peça. Além de
    /// 0,85 do far da câmera, trazidos para dentro (a técnica do <see cref="LongeDoLugar"/>: o mesmo tamanho na tela) e
    /// aumentados até 3 vezes (de 400 m em diante), para o ponto preto se ver; somem na neblina (≥ 0,92).
    /// </summary>
    public sealed class UrubusDoForte : MonoBehaviour
    {
        public const int Quantos = 6;
        public const float AlturaDe = 45f, AlturaAte = 65f, RaioDe = 20f, RaioAte = 40f, Giro = 0.15f;
        public const float NoiteDas = 19f, NoiteAte = 6f;
        /// <summary>Os poleiros da noite: 4 na cumeeira do hangar (S3) e 2 em cima do helicóptero (S4), no quadro de cada um.</summary>
        public static readonly Vector3[] PoleirosNoHangar = { new Vector3(0f, 12.2f, -10f), new Vector3(0.4f, 12.2f, -3f), new Vector3(-0.3f, 12.2f, 4f), new Vector3(0f, 12.2f, 11f) };
        public static readonly Vector3[] PoleirosNoHelicoptero = { new Vector3(-0.1f, 2.25f, -1.4f), new Vector3(0.1f, 2.25f, 2.6f) };

        Mesh _voando, _pousado;
        Material _material;
        readonly float[] _altura = new float[Quantos], _raio = new float[Quantos], _fase = new float[Quantos];
        readonly Vector3[] _poleiro = new Vector3[Quantos];
        readonly float[] _giroNoPoleiro = new float[Quantos];
        Vector3 _meio;
        int _layer;

        /// <summary>Os urubus estão pousados agora (o F1).</summary>
        public static bool Pousados { get; private set; }
        /// <summary>Quantos foram desenhados no último quadro (o F1).</summary>
        public static int Desenhados { get; private set; }

        void Start()
        {
            var r = new System.Random(0x0B0B0);
            for (int i = 0; i < Quantos; i++)
            {
                _altura[i] = Mathf.Lerp(AlturaDe, AlturaAte, (float)r.NextDouble());
                _raio[i] = Mathf.Lerp(RaioDe, RaioAte, (float)r.NextDouble());
                _fase[i] = (float)r.NextDouble() * Mathf.PI * 2f;
                _giroNoPoleiro[i] = (float)r.NextDouble() * 360f;
            }
            var mv = new MalhaDeObra(256);
            KitDoForte.Urubu(mv, Matrix4x4.identity, new System.Random(1), false);
            _voando = mv.ParaMesh("Urubu voando");
            var mp = new MalhaDeObra(256);
            KitDoForte.Urubu(mp, Matrix4x4.identity, new System.Random(1), true);
            _pousado = mp.ParaMesh("Urubu pousado");
            var mr = GetComponent<MeshRenderer>();
            _material = mr != null ? mr.sharedMaterial : null;
            if (_material == null)
            {
                var lw = LakewoodNaCena.Instancia;
                if (lw != null) _material = LakewoodNaCena.NaEpoca(lw.materialDasCasas != null ? lw.materialDasCasas : lw.materialDaCidade);
            }
            _meio = transform.position;
            _layer = gameObject.layer;
            AcharOsPoleiros();
            Debug.Log($"[Forte] os urubus: {Quantos} ({_voando.triangles.Length / 3} triângulos cada voando), rodando sobre o S1 em ({_meio.x:0}; {_meio.z:0}); "
                      + $"os poleiros da noite no hangar e no helicóptero.");
        }

        // os 6 poleiros no mundo: o hangar do S3 e o helicóptero do S4, nos mesmos quadros das peças (o ArranjoDoForte)
        void AcharOsPoleiros()
        {
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            int k = 0;
            if (chao != null)
            {
                var H = QuadroNoMundo(chao, 3, ArranjoDoForte.Coisa.Hangar);
                foreach (var p in PoleirosNoHangar) if (k < Quantos) _poleiro[k++] = H.MultiplyPoint3x4(p);
                var C = QuadroNoMundo(chao, 4, ArranjoDoForte.Coisa.Helicoptero);
                foreach (var p in PoleirosNoHelicoptero) if (k < Quantos) _poleiro[k++] = C.MultiplyPoint3x4(p);
            }
            for (; k < Quantos; k++) _poleiro[k] = _meio + new Vector3(k * 1.5f, 0.1f, 0f);
        }

        /// <summary>O quadro (no mundo) da coisa do setor n, o mesmo do casco montado (o pé no chão do centro do setor).</summary>
        public static Matrix4x4 QuadroNoMundo(ChaoDeLakewood chao, int n, ArranjoDoForte.Coisa coisa)
        {
            var s = DesenhoDoLote3.Setor(n);
            float baseY = chao.Altura(s.Centro.x, s.Centro.y);
            var q = ArranjoDoForte.Quadros(n, uv => chao.Altura(s.Centro.x + uv.x, s.Centro.y + uv.y) - baseY);
            int i = ArranjoDoForte.IndiceDe(n, coisa);
            var pe = OrigemDeLakewood.NoMundo(new Vector3(s.Centro.x, baseY, s.Centro.y));
            return Matrix4x4.Translate(pe) * (i >= 0 ? q[i] : Matrix4x4.identity);
        }

        void LateUpdate()
        {
            Desenhados = 0;
            var cam = Camera.main;
            if (cam == null || _material == null || _voando == null) return;
            float h = CicloDoDia.Hora;
            bool noite = h >= NoiteDas || h < NoiteAte;
            Pousados = noite;
            var olho = cam.transform.position;
            float far = cam.farClipPlane, trazida = far * LongeDoLugar.FracaoDoFar;
            float t = Time.time;
            var rp = new RenderParams(_material)
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                layer = _layer,
                camera = cam,
            };
            for (int i = 0; i < Quantos; i++)
            {
                Vector3 pos;
                Quaternion giro;
                if (noite)
                {
                    pos = _poleiro[i];
                    giro = Quaternion.Euler(0f, _giroNoPoleiro[i], 0f);
                }
                else
                {
                    float a = _fase[i] + t * Giro * (i % 2 == 0 ? 1f : -1f);
                    pos = _meio + new Vector3(Mathf.Cos(a) * _raio[i], _altura[i] + Mathf.Sin(t * 0.3f + _fase[i]) * 2f, Mathf.Sin(a) * _raio[i]);
                    // a velocidade (a tangente); a cabeça do urubu é o -z, inclinado para dentro da curva
                    var vel = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (i % 2 == 0 ? 1f : -1f);
                    giro = Quaternion.LookRotation(-vel, Vector3.up) * Quaternion.Euler(0f, 0f, i % 2 == 0 ? -18f : 18f);
                }
                float dist = Vector3.Distance(olho, pos);
                if (LongeDoLugar.Neblina(dist) >= LongeDoLugar.NeblinaQueSome) continue;
                float aumento = Mathf.Clamp(dist / 400f, 1f, 3f);
                var M = Matrix4x4.TRS(pos, giro, Vector3.one * aumento);
                if (dist >= trazida)
                {
                    float k = trazida / Mathf.Max(dist, 1f);
                    M = Matrix4x4.Translate(olho) * Matrix4x4.Scale(new Vector3(k, k, k)) * Matrix4x4.Translate(-olho) * M;
                }
                Graphics.RenderMesh(rp, noite ? _pousado : _voando, 0, M);
                Desenhados++;
            }
        }

        void OnDestroy()
        {
            if (_voando != null) Destroy(_voando);
            if (_pousado != null) Destroy(_pousado);
        }
    }
}
