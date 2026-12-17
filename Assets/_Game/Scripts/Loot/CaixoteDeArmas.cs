using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10b, o projeto 8.5) O caixote de armas do comando do Fort Crowley (a forma
    /// <see cref="SaqueDoLugar.CaixoteDeArmas"/>, a unidade 1014): o modelo em código, no estilo do kit do forte (o verde dos
    /// carros do exército, as alças e os fechos pretos, a faixa amarela de estêncil e os dois patins), 1,42 × 0,5 × 0,46 m
    /// (<see cref="SaqueDoLugar.TamanhoDoCaixoteDeArmas"/>), o pé no chão e a frente em -z como o baú do kit. A malha é uma só,
    /// feita na primeira vez (zerada a cada Play). O <see cref="CaixasDasPecas"/> o põe ao lado do gatilho da
    /// <see cref="CaixaNaMira"/> em cada <see cref="PontoDeCaixa"/> da forma 2 das peças (as malhas do F10a não trazem o caixote).
    /// Ao carregar, a conferência: toda arma real do catálogo cabe no fundo dele, e os números do saque do Mundo batem com os do
    /// <see cref="RegrasDoLote3"/>.
    /// </summary>
    public static class CaixoteDeArmas
    {
        /// <summary>O nome do objeto do modelo (o TirarDe o acha por ele).</summary>
        public const string Nome = "Caixote de armas (o modelo)";

        static Mesh _malha;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() => _malha = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ConferirAoCarregar()
        {
            try
            {
                bool cabem = SaqueDoLugar.ConferirOCaixoteDeArmas(out string texto);
                bool batem = Mathf.Approximately(SaqueDoLugar.FatorDasArmasDoComando, RegrasDoLote3.FatorDasArmasFortes)
                    && Mathf.Approximately(SaqueDoLugar.ChanceDaArmaNoCaixote, RegrasDoLote3.ChanceDaArmaNoCaixote)
                    && Mathf.Approximately(SaqueDoLugar.ChanceDaCaixaVazia, RegrasDoLote3.ChanceDaCaixaVazia);
                string linha = $"[Setor] O caixote de armas: {texto}\n  os números do saque {(batem ? "batem com o RegrasDoLote3" : "NÃO BATEM com o RegrasDoLote3")} "
                    + $"(o fator {SaqueDoLugar.FatorDasArmasDoComando:0.##}, a arma {SaqueDoLugar.ChanceDaArmaNoCaixote:0.##}, a vazia {SaqueDoLugar.ChanceDaCaixaVazia:0.##}).";
                if (cabem && batem) Debug.Log(linha);
                else Debug.LogWarning(linha);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>A malha do caixote (a mesma para todos; feita na primeira vez, na thread principal).</summary>
        public static Mesh Malha()
        {
            if (_malha == null)
            {
                var vis = new MalhaDeObra(256);
                Desenhar(vis, Matrix4x4.identity);
                _malha = vis.ParaMesh("Caixote de armas");
            }
            return _malha;
        }

        /// <summary>
        /// O desenho (puro): o corpo verde e a tampa um pouco maior, os 2 patins pretos embaixo, as 2 alças nas pontas, os 2 fechos e
        /// a faixa amarela na frente (-z), as 2 cintas em volta. O pé em y = 0. Devolve os triângulos (~130).
        /// </summary>
        public static int Desenhar(MalhaDeObra vis, Matrix4x4 M)
        {
            int t0 = vis.Triangulos;
            var t = SaqueDoLugar.TamanhoDoCaixoteDeArmas;
            float hx = t.x * 0.5f, hz = t.z * 0.5f;
            Matrix4x4 Em(float x, float y, float z) => M * Matrix4x4.Translate(new Vector3(x, y, z));
            // os patins (4 cm), o corpo e a tampa (8 cm, 1 cm mais larga de cada lado)
            foreach (float z in new[] { -hz + 0.07f, hz - 0.07f })
                vis.Caixa(Em(0f, 0.02f, z), new Vector3(t.x - 0.12f, 0.04f, 0.06f), "PlasticoPreto");
            vis.Caixa(Em(0f, 0.04f + 0.18f, 0f), new Vector3(t.x - 0.02f, 0.36f, t.z - 0.02f), "CarroVerde");
            vis.Caixa(Em(0f, t.y - 0.05f, 0f), new Vector3(t.x, 0.1f, t.z), "CarroVerde");
            // as cintas (o pano preto em volta do corpo e da tampa)
            foreach (float x in new[] { -hx * 0.55f, hx * 0.55f })
            {
                vis.Caixa(Em(x, 0.25f, -hz + 0.004f), new Vector3(0.05f, 0.42f, 0.012f), "Pneu");
                vis.Caixa(Em(x, 0.25f, hz - 0.004f), new Vector3(0.05f, 0.42f, 0.012f), "Pneu");
                vis.Caixa(Em(x, t.y + 0.003f, 0f), new Vector3(0.05f, 0.012f, t.z + 0.008f), "Pneu");
            }
            // as alças nas pontas (o punho e os dois suportes)
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * (hx + 0.02f);
                vis.Caixa(Em(x, 0.3f, 0f), new Vector3(0.03f, 0.03f, 0.2f), "PlasticoPreto");
                vis.Caixa(Em(s * (hx + 0.005f), 0.3f, -0.09f), new Vector3(0.03f, 0.04f, 0.025f), "PlasticoPreto");
                vis.Caixa(Em(s * (hx + 0.005f), 0.3f, 0.09f), new Vector3(0.03f, 0.04f, 0.025f), "PlasticoPreto");
            }
            // os 2 fechos e a faixa amarela de estêncil na frente
            foreach (float x in new[] { -hx * 0.3f, hx * 0.3f })
                vis.Caixa(Em(x, t.y - 0.1f, -hz - 0.01f), new Vector3(0.06f, 0.07f, 0.02f), "PlasticoPreto");
            vis.Caixa(Em(0f, 0.2f, -hz - 0.002f), new Vector3(0.62f, 0.05f, 0.004f), "PlacaAmarela");
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// Põe o modelo, filho de 'pai' (a peça do lugar), no 'lugar' (o pé no chão) e no 'giro' (y, graus) do ponto da caixa, com uma
        /// caixa de colisão sólida do tamanho dele (o gatilho da CaixaNaMira é 0,1 m maior e fica por fora). Devolve o objeto.
        /// </summary>
        public static GameObject Por(Transform pai, Vector3 lugar, float giro)
        {
            var go = new GameObject(Nome);
            go.transform.SetParent(pai, false);
            go.transform.SetLocalPositionAndRotation(lugar, Quaternion.Euler(0f, giro, 0f));
            if (pai != null) go.layer = pai.gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = Malha();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialDaPaleta();
            var t = SaqueDoLugar.TamanhoDoCaixoteDeArmas;
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, t.y * 0.5f, 0f);
            col.size = t;
            return go;
        }

        /// <summary>Tira os modelos de dentro de 'raiz' (a peça montada de novo não fica com dois).</summary>
        public static int TirarDe(Transform raiz)
        {
            if (raiz == null) return 0;
            int n = 0;
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t == raiz || t.name != Nome) continue;
                t.gameObject.SetActive(false);   // (o Destroy só vale no fim do quadro)
                Object.Destroy(t.gameObject);
                n++;
            }
            return n;
        }

        // o material da paleta (o das casas do Lakewood, o mesmo das peças dos lugares), na época; sem o Lakewood, o dos itens
        static Material MaterialDaPaleta()
        {
            var lw = LakewoodNaCena.Instancia;
            if (lw != null)
            {
                var m = lw.materialDasCasas != null ? lw.materialDasCasas : lw.materialDaCidade;
                if (m != null) return LakewoodNaCena.NaEpoca(m);
            }
            return ItensNoMundo.Instancia != null ? ItensNoMundo.Instancia.material : null;
        }
    }
}
