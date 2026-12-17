using System;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10a, o projeto 7.3) A silhueta de longe do Fort Crowley (o <see cref="LongeDoLugar"/>,
    /// pela mãe): o arco do hangar e a cauda do avião partido, nas posições do S3 (o <see cref="ArranjoDoForte"/>), no quadro do
    /// S3 (o centro do setor no chão, o giro 0). Cores nos vértices (o linear das cores do kit), ≤ 3.000 triângulos (~260). O
    /// casco do S3 montado troca a silhueta pela de verdade (o TrocaASilhueta dele).
    /// </summary>
    public static class SilhuetaDoForte
    {
        /// <summary>O setor do hangar e do avião (o casco dele troca a silhueta).</summary>
        public const int SetorDaSilhueta = 3;
        public const int Teto = 3000;

        /// <summary>
        /// A silhueta no quadro do S3 (o pé no chão do centro do setor). 'altura'(u, v): o chão sobre esse pé (null: plano).
        /// 'topo': a cumeeira do hangar (a ponta da linha de visada); 'meio': o meio do hangar (a distância da silhueta).
        /// </summary>
        public static SilhuetaDeLonge Fazer(Func<Vector2, float> altura, out Vector3 topo, out Vector3 meio)
        {
            var s = new SilhuetaDeLonge();
            var q = ArranjoDoForte.Quadros(SetorDaSilhueta, altura);
            Color32 chapa = Linear(108, 112, 108), escuro = Linear(28, 28, 30), concreto = Linear(128, 126, 120), aviao = Linear(122, 124, 128);
            // o hangar: o arco (12 painéis ao longo de 30 m), o fundo fechado e a boca escura
            int ih = ArranjoDoForte.IndiceDe(SetorDaSilhueta, ArranjoDoForte.Coisa.Hangar);
            var H = ih >= 0 ? q[ih] : Matrix4x4.identity;
            float a = KitDoForte.BocaDoHangar * 0.5f, hz = KitDoForte.FundoDoHangar * 0.5f, h = KitDoForte.AlturaDoHangar;
            const int segs = 12;
            Vector3 Arco(int i, float z)
            {
                float f = Mathf.PI * i / segs;
                return H.MultiplyPoint3x4(new Vector3(a * Mathf.Cos(f), 0.1f + h * Mathf.Sin(f), z));
            }
            var fundo = new Vector3[segs + 1];
            var boca = new Vector3[segs + 1];
            for (int i = 0; i < segs; i++)
            {
                float f = Mathf.PI * (i + 0.5f) / segs;
                var fora = H.MultiplyVector(new Vector3(Mathf.Cos(f), Mathf.Sin(f), 0f));
                s.Quad(Arco(i, -hz), Arco(i + 1, -hz), Arco(i + 1, hz), Arco(i, hz), fora, chapa);
            }
            for (int i = 0; i <= segs; i++)
            {
                fundo[i] = Arco(i, hz);
                boca[i] = Arco(i, -hz + 0.6f);
            }
            s.Face(fundo, H.MultiplyVector(Vector3.forward), chapa);
            s.Face(boca, H.MultiplyVector(Vector3.back), escuro);
            var laje = H.MultiplyPoint3x4(new Vector3(0f, 0.05f, 0f));
            s.Quad(H.MultiplyPoint3x4(new Vector3(-a - 0.5f, 0.1f, -hz - 0.5f)), H.MultiplyPoint3x4(new Vector3(a + 0.5f, 0.1f, -hz - 0.5f)),
                   H.MultiplyPoint3x4(new Vector3(a + 0.5f, 0.1f, hz + 0.5f)), H.MultiplyPoint3x4(new Vector3(-a - 0.5f, 0.1f, hz + 0.5f)), Vector3.up, concreto);
            topo = Arco(segs / 2, 0f);
            meio = new Vector3(laje.x, laje.y + h * 0.5f, laje.z);
            // o avião: a fuselagem (com o nariz), a cauda separada e torta (~17°), a deriva e os estabilizadores
            int ia = ArranjoDoForte.IndiceDe(SetorDaSilhueta, ArranjoDoForte.Coisa.Aviao);
            var A = ia >= 0 ? q[ia] : Matrix4x4.identity;
            const float yc = 2f;
            Tubo(s, A.MultiplyPoint3x4(new Vector3(0f, yc + 0.25f, -12f)), A.MultiplyPoint3x4(new Vector3(0f, yc, 6f)), 1.2f, 2.3f, aviao);
            var T = A * Matrix4x4.Translate(new Vector3(1.5f, 0f, 13f)) * ArranjoDoForte.GiroY(17f);
            Tubo(s, T.MultiplyPoint3x4(new Vector3(0f, yc, -4f)), T.MultiplyPoint3x4(new Vector3(0f, yc + 0.9f, 4f)), 2.2f, 1.3f, aviao);
            Vector3 D(float z, float y) => T.MultiplyPoint3x4(new Vector3(0f, yc + 2f + y, z - 1f));
            var lado = T.MultiplyVector(Vector3.right);
            s.Quad(D(0f, 0f), D(3.6f, 0f), D(4.4f, 5.2f), D(2.6f, 5.2f), lado, aviao);
            s.Quad(D(0f, 0f), D(3.6f, 0f), D(4.4f, 5.2f), D(2.6f, 5.2f), -lado, aviao);
            Vector3 E(float x, float z) => T.MultiplyPoint3x4(new Vector3(x, yc + 1.7f, z));
            s.Quad(E(-5f, 1.3f), E(5f, 1.3f), E(5f, 3.7f), E(-5f, 3.7f), T.MultiplyVector(Vector3.up), aviao);
            s.Quad(E(-5f, 1.3f), E(5f, 1.3f), E(5f, 3.7f), E(-5f, 3.7f), T.MultiplyVector(Vector3.down), aviao);
            return s;
        }

        // um tubo de 8 lados de a (raio ra) até b (raio rb), sem as pontas
        static void Tubo(SilhuetaDeLonge s, Vector3 a, Vector3 b, float ra, float rb, Color32 cor)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            var eixo = d.normalized;
            var u = Vector3.Cross(eixo, Mathf.Abs(eixo.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var w = Vector3.Cross(eixo, u);
            const int lados = 8;
            for (int i = 0; i < lados; i++)
            {
                float a0 = i * Mathf.PI * 2f / lados, a1 = (i + 1) * Mathf.PI * 2f / lados, am = (a0 + a1) * 0.5f;
                Vector3 o0 = u * Mathf.Cos(a0) + w * Mathf.Sin(a0), o1 = u * Mathf.Cos(a1) + w * Mathf.Sin(a1);
                s.Quad(a + o0 * ra, a + o1 * ra, b + o1 * rb, b + o0 * rb, u * Mathf.Cos(am) + w * Mathf.Sin(am), cor);
            }
        }

        // de sRGB para o espaço linear (os vértices chegam ao shader assim, como as cores do kit); a conta à mão (o
        // Mathf.GammaToLinearSpace é nativo: o teste do rascunho roda fora da Unity)
        static Color32 Linear(int r, int g, int b) => new Color32(UmLinear(r), UmLinear(g), UmLinear(b), 255);

        static byte UmLinear(int c)
        {
            float x = c / 255f;
            float l = x <= 0.04045f ? x / 12.92f : Mathf.Pow((x + 0.055f) / 1.055f, 2.4f);
            return (byte)Mathf.Clamp(Mathf.RoundToInt(l * 255f), 0, 255);
        }
    }
}
