using System.Collections.Generic;
using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    // (11/12/2026, a Parte C, lote 2: o módulo K2) A vitrine do K2 (a ação 151 do F1): todas as peças do kit da cidadela e do
    // kit da pedreira lado a lado, em fileiras, no lugar de teste (o "Teste" do lote 1, depois da torre dele) ou, sem ele, a 20 m
    // à frente de quem pediu; e os triângulos de cada uma no log, com o teto do projeto. Só no anfitrião (é teste: o cliente
    // não vê). As caixas de colisão de cada peça entram como BoxCollider (para andar em cima da passarela, do andaime e da torre).

    /// <summary>A vitrine do K2 (o projeto do lote 2, seção 12.4). Na thread principal.</summary>
    public static class VitrineDoK2
    {
        /// <summary>A escala das silhuetas na vitrine (a pedreira inteira tem 180 m: encolhida, cabe na fileira).</summary>
        public const float EscalaDaSilhueta = 0.15f;
        /// <summary>Onde a vitrine começa no quadro do lugar de teste (o v; a torre do teste fica em v = 7, a caixa vai a 20).</summary>
        public const float InicioNoTeste = 26f;
        const float Folga = 3f;

        static GameObject _raiz;
        static Material _materialDaSilhueta;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            _raiz = null;
            _materialDaSilhueta = null;
        }

        /// <summary>A vitrine está na cena.</summary>
        public static bool Posta => _raiz != null;

        /// <summary>Põe a vitrine (ou tira, se já estava): o aviso para o F1.</summary>
        public static string Alternar(Vector3 pe, Vector3 frente)
        {
            if (_raiz != null)
            {
                Tirar();
                return "a vitrine do K2 saiu";
            }
            return Montar(pe, frente);
        }

        /// <summary>Tira a vitrine da cena.</summary>
        public static void Tirar()
        {
            if (_raiz == null) return;
            foreach (var f in _raiz.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null) Object.Destroy(f.sharedMesh);
            Object.Destroy(_raiz);
            _raiz = null;
        }

        /// <summary>
        /// Monta a vitrine: as peças dos dois catálogos em fileiras (uma por "Fila"), ao longo do x, as fileiras indo para a
        /// frente; o chão de cada peça é o do Lakewood no meio dela. Devolve o aviso (quantas peças, quantas passam do teto).
        /// </summary>
        public static string Montar(Vector3 pe, Vector3 frente)
        {
            Tirar();
            var lw = LakewoodNaCena.Instancia;
            if (lw == null || lw.ChaoNoMapa == null) return "Sem o Lakewood na cena.";
            var material = LakewoodNaCena.NaEpoca(lw.materialDasCasas != null ? lw.materialDasCasas : lw.materialDaCidade);
            if (material == null) return "Sem o material das casas.";
            // o quadro: o do lugar de teste (depois da torre dele) ou o de quem pediu
            Vector3 origem;
            Quaternion giro;
            var teste = LugaresNaCena.Teste;
            string onde;
            if (teste != null && teste.Ativo)
            {
                var o = teste.DoPar(new Vector2(0f, InicioNoTeste));
                origem = OrigemDeLakewood.NoMundo(new Vector3(o.x, 0f, o.y));
                giro = Quaternion.Euler(0f, teste.GiroDoPar, 0f);
                onde = "no lugar de teste";
            }
            else
            {
                frente.y = 0f;
                if (frente.sqrMagnitude < 1e-4f) frente = Vector3.forward;
                frente.Normalize();
                origem = pe + frente * 20f;
                origem.y = 0f;
                giro = Quaternion.LookRotation(frente, Vector3.up);
                onde = "a 20 m à frente (sem o lugar de teste)";
            }
            var pecas = new List<PecaDoKit>();
            pecas.AddRange(KitDaCidadela.Catalogo());
            pecas.AddRange(KitDaPedreira.Catalogo());
            _raiz = new GameObject("Vitrine do K2");
            // as fileiras, na ordem em que aparecem
            var filas = new List<string>();
            foreach (var p in pecas) if (!filas.Contains(p.Fila)) filas.Add(p.Fila);
            float z = 0f;
            int acima = 0, total = 0;
            var log = new StringBuilder();
            foreach (var fila in filas)
            {
                var daFila = pecas.FindAll(p => p.Fila == fila);
                // as medidas (x: a largura; z: o fundo), pelos limites de cada malha
                var limites = new List<Bounds>();
                var malhas = new List<Mesh>();
                float largura = 0f, fundo = 0f;
                foreach (var p in daFila)
                {
                    var malha = p.Silhueta != null ? p.Silhueta.ParaMesh($"Vitrine do K2: {p.Nome}") : p.Malha.ParaMesh($"Vitrine do K2: {p.Nome}");
                    malhas.Add(malha);
                    var b = malha.bounds;
                    if (p.Silhueta != null) b = new Bounds(b.center * EscalaDaSilhueta, b.size * EscalaDaSilhueta);
                    limites.Add(b);
                    largura += b.size.x + Folga;
                    fundo = Mathf.Max(fundo, b.size.z);
                }
                float x = -largura * 0.5f;
                for (int i = 0; i < daFila.Count; i++)
                {
                    var p = daFila[i];
                    var b = limites[i];
                    float meioX = x + b.size.x * 0.5f + Folga * 0.5f;
                    x += b.size.x + Folga;
                    // (o meio da caixa da peça vai para o lugar dela na fileira)
                    var local = new Vector3(meioX - b.center.x, 0f, z + fundo * 0.5f - b.center.z);
                    var noMundo = origem + giro * local;
                    var mapa = OrigemDeLakewood.NoMapa(noMundo);
                    noMundo.y = lw.ChaoNoMapa.Altura(mapa.x, mapa.z);
                    Por(p, malhas[i], noMundo, giro, material);
                    total++;
                    bool passa = p.Teto > 0 && p.Triangulos > p.Teto;
                    if (passa) acima++;
                    string linha = $"[Montador] Vitrine do K2: {p.Nome}: {p.Triangulos} triângulos (teto {p.Teto}){(passa ? " PASSA DO TETO" : "")}; {p.Medida}";
                    Debug.Log(linha);
                }
                z += fundo + Folga * 2f;
            }
            Debug.Log($"[Montador] Vitrine do K2: {total} peças {onde}, {acima} acima do teto.");
            return $"a vitrine do K2 {onde}: {total} peças em {filas.Count} fileiras, {acima} acima do teto (os triângulos no log)";
        }

        // uma peça na cena (a malha já feita), com as caixas de colisão (as silhuetas encolhidas e sem colisão)
        static void Por(PecaDoKit p, Mesh malha, Vector3 pos, Quaternion giro, Material material)
        {
            var go = new GameObject($"K2: {p.Nome}");
            go.transform.SetParent(_raiz.transform, false);
            go.transform.SetPositionAndRotation(pos, giro);
            if (p.Silhueta != null)
            {
                go.transform.localScale = Vector3.one * EscalaDaSilhueta;
                go.AddComponent<MeshFilter>().sharedMesh = malha;
                go.AddComponent<MeshRenderer>().sharedMaterial = MaterialDaSilhueta();
                return;
            }
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            foreach (var (meio, tam, g) in p.Colisao)
            {
                var c = new GameObject("colisão");
                c.transform.SetParent(go.transform, false);
                c.transform.localPosition = meio;
                c.transform.localRotation = Quaternion.Euler(0f, g, 0f);
                c.AddComponent<BoxCollider>().size = tam;
            }
        }

        // as cores por vértice (lineares) das silhuetas: o shader do LongeDoLugar se houver, senão o dos sprites
        static Material MaterialDaSilhueta()
        {
            if (_materialDaSilhueta != null) return _materialDaSilhueta;
            var s = Shader.Find("ZombieCityCleaner/MarcoDeLonge");
            if (s == null) s = Shader.Find("Sprites/Default");
            _materialDaSilhueta = new Material(s) { name = "Vitrine do K2 (silhuetas)" };
            if (_materialDaSilhueta.HasProperty("_Cor")) _materialDaSilhueta.SetColor("_Cor", Color.white);
            return _materialDaSilhueta;
        }
    }
}
