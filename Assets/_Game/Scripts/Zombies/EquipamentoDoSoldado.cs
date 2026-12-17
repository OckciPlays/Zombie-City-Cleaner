using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 3: o módulo K3) O capacete e o colete do soldado morto (o Oco de farda do Fort Crowley):
    /// as malhas em código no estilo do kit do forte, feitas uma vez e guardadas (estáticas; zeradas no começo de cada Play,
    /// para o "Enter Play Mode" sem recarregar o domínio). No quadro do osso onde vão: o capacete com a origem no alto da
    /// cabeça (a calota para cima, y = 0 no meio da testa), o colete com a origem no meio do peito; a frente em +z (a do
    /// personagem, não a do kit, que usa -z). Os desenhos (DesenharCapacete, DesenharColete) são puros e rodam fora da
    /// Unity; só o Capacete() e o Colete() fazem o Mesh (na thread principal).
    /// </summary>
    public static class EquipamentoDoSoldado
    {
        static Mesh _capacete, _colete;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            _capacete = null;
            _colete = null;
        }

        /// <summary>A malha do capacete (a mesma para todos os soldados; feita na primeira vez).</summary>
        public static Mesh Capacete()
        {
            if (_capacete == null)
            {
                var m = new MalhaDeObra(1024);
                DesenharCapacete(m, Matrix4x4.identity);
                _capacete = m.ParaMesh("CapaceteDoSoldado");
            }
            return _capacete;
        }

        /// <summary>A malha do colete (a mesma para todos os soldados; feita na primeira vez).</summary>
        public static Mesh Colete()
        {
            if (_colete == null)
            {
                var m = new MalhaDeObra(1024);
                DesenharColete(m, Matrix4x4.identity);
                _colete = m.ParaMesh("ColeteDoSoldado");
            }
            return _colete;
        }

        /// <summary>
        /// O capacete: a calota de 12 lados × 4 anéis (o raio 0,135 m, achatada nos lados), a aba, a capa verde, a faixa e a
        /// jugular pendurada. Puro. Devolve os triângulos (≤ 200).
        /// </summary>
        public static int DesenharCapacete(MalhaDeObra vis, Matrix4x4 M)
        {
            int t0 = vis.Triangulos;
            const int lados = 12, aneis = 4;
            const float rx = 0.125f, rz = 0.145f, ry = 0.13f, y0 = -0.03f;
            Vector3 P(int anel, int i)
            {
                // anel 0: a borda (no y0); anel 'aneis': o topo
                float fi = anel * (Mathf.PI * 0.5f) / aneis, a = i * Mathf.PI * 2f / lados;
                float c = Mathf.Cos(fi);
                return new Vector3(Mathf.Sin(a) * rx * c, y0 + Mathf.Sin(fi) * ry, Mathf.Cos(a) * rz * c);
            }
            for (int k = 0; k < aneis; k++)
                for (int i = 0; i < lados; i++)
                {
                    int j = (i + 1) % lados;
                    var a = P(k, i); var b = P(k, j); var c = P(k + 1, j); var d = P(k + 1, i);
                    var fora = (a + b + c + d) * 0.25f - new Vector3(0f, y0, 0f);
                    if (k == aneis - 1)
                        vis.Face(new[] { M.MultiplyPoint3x4(a), M.MultiplyPoint3x4(b), M.MultiplyPoint3x4(c) }, M.MultiplyVector(fora), "CarroVerde");
                    else
                        vis.Face(new[] { M.MultiplyPoint3x4(a), M.MultiplyPoint3x4(b), M.MultiplyPoint3x4(c), M.MultiplyPoint3x4(d) }, M.MultiplyVector(fora), k == 1 ? "PlasticoVerde" : "CarroVerde");
                }
            // a aba (um anel chato um pouco mais largo, por cima e por baixo)
            for (int i = 0; i < lados; i++)
            {
                int j = (i + 1) % lados;
                var a = P(0, i); var b = P(0, j);
                var a2 = new Vector3(a.x * 1.12f, y0 - 0.012f, a.z * 1.12f);
                var b2 = new Vector3(b.x * 1.12f, y0 - 0.012f, b.z * 1.12f);
                var pts = new[] { M.MultiplyPoint3x4(a), M.MultiplyPoint3x4(b), M.MultiplyPoint3x4(b2), M.MultiplyPoint3x4(a2) };
                var fora = new Vector3(a.x + b.x, -0.02f, a.z + b.z);
                vis.Face(pts, M.MultiplyVector(fora), "CarroVerde");
                vis.Face(pts, M.MultiplyVector(-fora), "Pneu");
            }
            // a faixa preta em volta (o elástico da capa), só na frente e nos lados
            for (int i = 0; i < lados; i++)
            {
                if (i >= 4 && i <= 8) continue;   // a nuca (+z é a frente: i perto de 0)
                int j = (i + 1) % lados;
                var a = P(1, i) * 1.01f; var b = P(1, j) * 1.01f;
                var pts = new[] { M.MultiplyPoint3x4(a + Vector3.down * 0.012f), M.MultiplyPoint3x4(b + Vector3.down * 0.012f), M.MultiplyPoint3x4(b + Vector3.up * 0.012f), M.MultiplyPoint3x4(a + Vector3.up * 0.012f) };
                vis.Face(pts, M.MultiplyVector(new Vector3(a.x + b.x, 0f, a.z + b.z)), "Pneu");
            }
            // a jugular solta (uma fita de cada lado)
            foreach (int s in new[] { -1, 1 })
            {
                var a = new Vector3(s * rx * 0.98f, y0, 0f);
                var b = new Vector3(s * rx * 0.85f, y0 - 0.09f, 0.03f);
                var pts = new[] { M.MultiplyPoint3x4(a + Vector3.forward * 0.008f), M.MultiplyPoint3x4(b + Vector3.forward * 0.008f), M.MultiplyPoint3x4(b - Vector3.forward * 0.008f), M.MultiplyPoint3x4(a - Vector3.forward * 0.008f) };
                vis.Face(pts, M.MultiplyVector(new Vector3(s, 0f, 0f)), "Pneu");
                vis.Face(pts, M.MultiplyVector(new Vector3(-s, 0f, 0f)), "Pneu");
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O colete: a placa da frente e a de trás (verde, 0,36 × 0,42 m), os ombros, as laterais, os 3 porta-carregadores
        /// na frente, a faixa de identificação e as fivelas pretas. Puro. Devolve os triângulos (≤ 300).
        /// </summary>
        public static int DesenharColete(MalhaDeObra vis, Matrix4x4 M)
        {
            int t0 = vis.Triangulos;
            void Caixa(Vector3 meio, Vector3 tam, Cor cor) => vis.Caixa(M * Matrix4x4.Translate(meio), tam, cor);
            const float meioX = 0.36f, alto = 0.42f, frente = 0.12f, tras = -0.11f, esp = 0.035f;
            // as placas da frente e de trás (o meio do peito na origem)
            Caixa(new Vector3(0f, -0.02f, frente), new Vector3(meioX, alto, esp), "CarroVerde");
            Caixa(new Vector3(0f, -0.02f, tras), new Vector3(meioX, alto + 0.04f, esp), "CarroVerde");
            // os ombros (as alças) e as laterais (as faixas que fecham)
            foreach (int s in new[] { -1, 1 })
            {
                Caixa(new Vector3(s * 0.12f, alto * 0.5f - 0.005f, 0.005f), new Vector3(0.07f, 0.03f, frente - tras + esp), "CarroVerde");
                Caixa(new Vector3(s * (meioX * 0.5f + 0.005f), -0.1f, 0.005f), new Vector3(0.025f, 0.16f, frente - tras), "Pneu");
            }
            // os 3 porta-carregadores na frente, com a aba
            for (int k = -1; k <= 1; k++)
            {
                var c = new Vector3(k * 0.105f, -0.13f, frente + esp * 0.5f + 0.025f);
                Caixa(c, new Vector3(0.085f, 0.13f, 0.05f), "CarroVerde");
                Caixa(c + new Vector3(0f, 0.055f, 0.027f), new Vector3(0.088f, 0.03f, 0.008f), "PlasticoVerde");
                Caixa(c + new Vector3(0f, 0.02f, 0.031f), new Vector3(0.02f, 0.02f, 0.004f), "Pneu");
            }
            // a faixa de identificação e o rádio no ombro
            Caixa(new Vector3(-0.08f, 0.11f, frente + esp * 0.5f + 0.002f), new Vector3(0.12f, 0.03f, 0.004f), "PlacaBranca");
            Caixa(new Vector3(0.12f, 0.1f, frente + esp * 0.5f + 0.02f), new Vector3(0.05f, 0.09f, 0.035f), "Pneu");
            return vis.Triangulos - t0;
        }
    }
}
