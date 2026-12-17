using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    // (11/12/2026, a Parte C, lote 2: o módulo K2) A silhueta de longe da pedreira de Crowley, para o LongeDoLugar (o lote 1):
    // o casco visto de 300 m a 2 km, nas cores da Paleta passadas para o linear: o muro de T-walls como uma faixa contínua de
    // 3,6 m (as duas caras e o topo, em trechos de ~12 m que seguem o chão), o portão de aço escuro, o alambrado do norte (os
    // postes e o tubo de cima) e as 4 torres em caixas (as pernas, a plataforma, os sacos, o teto e os 2 holofotes). A fumaça,
    // não. Pura (sem nada da cena): roda em qualquer thread.

    /// <summary>
    /// A silhueta da pedreira (o projeto do lote 2, seção 12.3): ≤ 3.000 triângulos. No quadro do par do lugar (x = u, z = v,
    /// o y a partir da base que o LongeDoLugar escolhe), o mesmo quadro dos pontos do <see cref="KitDaPedreira"/>.
    /// </summary>
    public static class SilhuetaDaPedreira
    {
        /// <summary>O teto de triângulos do projeto.</summary>
        public const int Teto = 3000;
        /// <summary>O comprimento de cada trecho da faixa do muro (m): cada um segue o chão nas pontas.</summary>
        public const float TrechoDaFaixa = 12f;

        static readonly Color32 Concreto = Linear(106, 106, 100), ConcretoTopo = Linear(156, 154, 146), Metal = Linear(94, 98, 102),
                                Poste = Linear(46, 49, 52), Ferrugem = Linear(138, 75, 46), FerrugemEscura = Linear(90, 52, 36),
                                Sacos = Linear(156, 142, 112), Vidro = Linear(200, 194, 168);

        /// <summary>
        /// A silhueta do lugar <paramref name="l"/> (a pedreira; o desenho é o mesmo em qualquer pedreira, no quadro do par):
        /// <paramref name="perto"/> e <paramref name="inteira"/> são o MESMO objeto (como o do lugar de teste: a pedreira não
        /// tem uma parte que some quando as peças entram; a troca é pela "Torre NO", TrocaASilhueta). <paramref name="topoNoPar"/>:
        /// o teto da torre NO (x = u, y = a altura sobre a base, z = v). <paramref name="chaoNoPar"/>(u, v): a altura do chão
        /// sobre a base (null: plano, tudo em y = 0); o LongeDoLugar passa a do ChaoDeLakewood menos a base.
        /// </summary>
        public static void Fazer(LugarDaParteC l, out SilhuetaDeLonge perto, out SilhuetaDeLonge inteira, out Vector3 topoNoPar,
                                 Func<Vector2, float> chaoNoPar = null)
        {
            Montar(chaoNoPar, out perto, out inteira, out topoNoPar);
        }

        /// <summary>O mesmo do <see cref="Fazer"/>, sem o lugar (a vitrine e o teste do rascunho).</summary>
        public static void Montar(Func<Vector2, float> chaoNoPar, out SilhuetaDeLonge perto, out SilhuetaDeLonge inteira, out Vector3 topoNoPar)
        {
            Func<Vector2, float> chao = chaoNoPar ?? (_ => 0f);
            var s = new SilhuetaDeLonge();
            // o muro e o alambrado
            foreach (var (_, de, ate, alambrado) in KitDaPedreira.Trechos)
            {
                if (alambrado) Alambrado(s, de, ate, chao);
                else Faixa(s, de, ate, chao);
            }
            // o portão de aço (as duas caras escuras e os postes) e o alto-falante
            {
                var p = KitDaPedreira.PortaoDeAcoNoPar;
                float y = chao(p), meia = KitDaPedreira.LarguraDoPortao * 0.5f;
                var a = new Vector3(p.x - meia, y, p.y);
                var b = new Vector3(p.x + meia, y, p.y);
                var h = Vector3.up * KitDaPedreira.AlturaDoPortao;
                s.Quad(a, b, b + h, a + h, Vector3.forward, FerrugemEscura);
                s.Quad(a, b, b + h, a + h, Vector3.back, FerrugemEscura);
                foreach (float sx in new[] { -1f, 1f })
                    s.Caixa(new Vector3(p.x + sx * (meia + 0.2f), y + 2.5f, p.y), new Vector3(0.4f, 5f, 0.4f), Metal);
                var af = KitDaPedreira.AltoFalanteNoPar;
                s.Haste(new Vector3(af.x, chao(af), af.y), new Vector3(af.x, chao(af) + 6f, af.y), 0.08f, Metal);
            }
            // as 4 torres
            foreach (var (_, noPar, giro, holofote) in KitDaPedreira.Torres) Torre(s, noPar, giro, holofote, chao(noPar));
            perto = s;
            inteira = s;
            topoNoPar = new Vector3(KitDaPedreira.TorreNO.x, chao(KitDaPedreira.TorreNO) + KitDaPedreira.AlturaDaTorre, KitDaPedreira.TorreNO.y);
        }

        // a faixa do muro de 'de' até 'ate' (no quadro do par): as duas caras (o pé 0,3 m dentro do chão) e o topo, em trechos
        static void Faixa(SilhuetaDeLonge s, Vector2 de, Vector2 ate, Func<Vector2, float> chao)
        {
            var d = ate - de;
            float len = d.magnitude;
            if (len < 0.1f) return;
            var dir = d / len;
            // a direita de quem anda (o lado de fora) no plano x-z: (dir.y, -dir.x) em (u, v)
            var fora = new Vector3(dir.y, 0f, -dir.x);
            const float meia = 0.3f;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / TrechoDaFaixa));
            for (int i = 0; i < n; i++)
            {
                var p0 = de + dir * (len * i / n);
                var p1 = de + dir * (len * (i + 1) / n);
                float y0 = chao(p0), y1 = chao(p1);
                var a0 = new Vector3(p0.x, y0 - 0.3f, p0.y);
                var a1 = new Vector3(p1.x, y1 - 0.3f, p1.y);
                var t0 = new Vector3(p0.x, y0 + KitDaPedreira.AlturaDoMuro, p0.y);
                var t1 = new Vector3(p1.x, y1 + KitDaPedreira.AlturaDoMuro, p1.y);
                var f = fora * meia;
                s.Quad(a0 + f, a1 + f, t1 + f * 0.4f, t0 + f * 0.4f, fora, Concreto);
                s.Quad(a0 - f, a1 - f, t1 - f * 0.4f, t0 - f * 0.4f, -fora, Concreto);
                s.Quad(t0 - f * 0.4f, t1 - f * 0.4f, t1 + f * 0.4f, t0 + f * 0.4f, Vector3.up, ConcretoTopo);
            }
        }

        // o alambrado: os postes a cada 6 m (de longe, um sim, um não) e o tubo de cima em trechos de 12 m
        static void Alambrado(SilhuetaDeLonge s, Vector2 de, Vector2 ate, Func<Vector2, float> chao)
        {
            var d = ate - de;
            float len = d.magnitude;
            if (len < 0.1f) return;
            var dir = d / len;
            int np = Mathf.Max(1, Mathf.RoundToInt(len / 6f));
            for (int i = 0; i <= np; i++)
            {
                var p = de + dir * (len * i / np);
                float y = chao(p);
                s.Haste(new Vector3(p.x, y - 0.2f, p.y), new Vector3(p.x, y + KitDaPedreira.AlturaDoAlambrado, p.y), 0.06f, Metal);
            }
            int nt = Mathf.Max(1, Mathf.CeilToInt(len / TrechoDaFaixa));
            for (int i = 0; i < nt; i++)
            {
                var p0 = de + dir * (len * i / nt);
                var p1 = de + dir * (len * (i + 1) / nt);
                s.Haste(new Vector3(p0.x, chao(p0) + KitDaPedreira.AlturaDoAlambrado, p0.y), new Vector3(p1.x, chao(p1) + KitDaPedreira.AlturaDoAlambrado, p1.y), 0.05f, Metal);
            }
        }

        // a torre em caixas, no meio 'c' do quadro do par, girada 'giro' graus (o holofote no canto +x -z dela)
        static void Torre(SilhuetaDeLonge s, Vector2 c, float giro, bool holofote, float y)
        {
            float g = giro * Mathf.Deg2Rad, cs = Mathf.Cos(g), sn = Mathf.Sin(g);
            Vector3 P(float x, float h, float z) => new Vector3(c.x + x * cs + z * sn, y + h, c.y - x * sn + z * cs);
            float b = KitDaPedreira.LadoDaTorre * 0.5f - 0.11f, piso = KitDaPedreira.PisoDaTorre, lp = KitDaPedreira.LadoDaTorre + 0.4f;
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                s.Haste(P(sx * b, -0.3f, sz * b), P(sx * b, piso, sz * b), 0.13f, Metal);
            // um X de cada lado (de longe, uma haste só por lado, alternando)
            s.Haste(P(-b, 0.3f, -b), P(b, piso - 0.3f, -b), 0.05f, Poste);
            s.Haste(P(b, 0.3f, -b), P(b, piso - 0.3f, b), 0.05f, Poste);
            s.Haste(P(b, 0.3f, b), P(-b, piso - 0.3f, b), 0.05f, Poste);
            s.Haste(P(-b, 0.3f, b), P(-b, piso - 0.3f, -b), 0.05f, Poste);
            // a plataforma com os sacos (as caixas giradas: 4 quadrados de lado, feitos com Quad)
            Caixa(s, P, 0f, piso - 0.2f, 0f, lp, 0.2f, lp, FerrugemEscura);
            Caixa(s, P, 0f, piso, 0f, lp, 0.8f, lp, Sacos);
            // as varas do teto e o teto
            float v = lp * 0.5f - 0.17f;
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                s.Haste(P(sx * v, piso + 0.8f, sz * v), P(sx * v, KitDaPedreira.AlturaDaTorre - 0.1f, sz * v), 0.05f, Metal);
            Caixa(s, P, 0f, KitDaPedreira.AlturaDaTorre - 0.1f, 0f, lp + 0.5f, 0.12f, lp + 0.5f, Ferrugem);
            if (holofote)
            {
                var h = KitDaPedreira.HolofoteNaTorre;
                Caixa(s, P, h.x, h.y + 0.35f, h.z, 0.8f, 0.8f, 0.8f, Poste);
                var o = P(h.x, h.y + 0.75f, h.z);
                var fora = P(h.x + 0.7f, h.y + 0.75f, h.z - 0.7f) - o;
                var lado = Vector3.Cross(Vector3.up, fora).normalized * 0.4f;
                var meio = o + fora.normalized * 0.42f;
                s.Quad(meio - lado + Vector3.down * 0.4f, meio + lado + Vector3.down * 0.4f, meio + lado + Vector3.up * 0.4f, meio - lado + Vector3.up * 0.4f, fora, Vidro);
            }
        }

        // uma caixa girada (o meio x, z e o pé y no quadro da torre, os tamanhos), sem o fundo, pelas 5 faces
        static void Caixa(SilhuetaDeLonge s, Func<float, float, float, Vector3> P, float x, float y, float z, float lx, float ly, float lz, Color32 cor)
        {
            float hx = lx * 0.5f, hz = lz * 0.5f;
            Vector3 A(float sx, float sy, float sz) => P(x + sx * hx, y + sy * ly, z + sz * hz);
            var meio = P(x, y + ly * 0.5f, z);
            void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => s.Quad(a, b, c, d, (a + b + c + d) * 0.25f - meio, cor);
            Q(A(1, 0, -1), A(1, 1, -1), A(1, 1, 1), A(1, 0, 1));
            Q(A(-1, 0, -1), A(-1, 0, 1), A(-1, 1, 1), A(-1, 1, -1));
            Q(A(-1, 0, 1), A(1, 0, 1), A(1, 1, 1), A(-1, 1, 1));
            Q(A(-1, 0, -1), A(-1, 1, -1), A(1, 1, -1), A(1, 0, -1));
            s.Quad(A(-1, 1, -1), A(-1, 1, 1), A(1, 1, 1), A(1, 1, -1), Vector3.up, cor);
        }

        // de sRGB (a Paleta.png) para linear (o projeto está no espaço linear), sem nada da Unity (a cópia do KitDaFazenda.Linear)
        static Color32 Linear(int r, int g, int b)
        {
            byte L(int c)
            {
                double x = c / 255.0;
                double l = x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
                return (byte)Math.Round(l * 255.0);
            }
            return new Color32(L(r), L(g), L(b), 255);
        }
    }
}
