using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// As peças dos acampamentos da mata (10/12/2026, a Parte B do Docs/32: a etapa 5), em cada máquina e sem rede: montadas a
    /// até 160 m de algum jogador e desmontadas depois de 210 m, a partir da lista da rede e da <see cref="PlantaDaMata"/>.
    /// As barracas e os caixotes, troncos e barris são os do acampamento grande (AcampamentosDoMundo.Barraca e .Coisa); a
    /// pilha de lenha e o varal são daqui. Uma malha só por acampamento, as caixas de colisão em filhos e a fogueira (com o
    /// fogo de verdade, que a chuva apaga, menos no Vazio). Cada peça fica na altura do chão no ponto dela; a peça com um
    /// tronco de árvore a menos de 1,2 m é pulada (a barraca tenta antes 30° para o lado, no anel).
    /// </summary>
    public partial class AcampamentosDaMata
    {
        /// <summary>O que está montado de um acampamento nesta máquina.</summary>
        sealed class PecasDaMata
        {
            public GameObject raiz, fogo;
            public Mesh malha;
            public Light luz;
            public int semente;
            public Vector3 centro;
            public float giro;
            public bool vazio, comMalha;
        }

        readonly Dictionary<int, PecasDaMata> _pecas = new Dictionary<int, PecasDaMata>();
        readonly List<int> _paraDesmontar = new List<int>();
        readonly HashSet<int> _montadosUmaVez = new HashSet<int>();   // (o log da primeira montagem, por semente, nesta sessão)
        // o terreno de colisão (a malha de perto) existe até uns 110 m do jogador; mais longe, a altura exata
        const float AlcanceDaMalha = 110f;

        // ------------------------------------------------------------------ montar e desmontar (a cada 0,5 s)

        void ConferirAsPecas()
        {
            var lista = Lista;
            bool ligada = lista != null && RegrasDaParteB.Ligada;
            _paraDesmontar.Clear();
            foreach (var kv in _pecas)
            {
                int a = kv.Key;
                var p = kv.Value;
                if (!ligada || a >= lista.Count) { _paraDesmontar.Add(a); continue; }
                var d = lista[a];
                if (d.semente != p.semente || d.centro != p.centro || d.giro != p.giro) { _paraDesmontar.Add(a); continue; }
                float perto = GrupoDeSobreviventes.PertoDeUmJogador(d.centro);
                if (perto > Desmontar) { _paraDesmontar.Add(a); continue; }
                // montado de longe com a altura exata: perto, de novo com a da malha (a colisão)
                if (!p.comMalha && perto <= AlcanceDaMalha) { _paraDesmontar.Add(a); continue; }
                bool vazio = d.estado == (byte)EstadoDaMata.Vazio;
                // (o F1 tira do Vazio: monta de novo, com o fogo)
                if (!vazio && p.vazio) { _paraDesmontar.Add(a); continue; }
                if (vazio && !p.vazio)
                {
                    p.vazio = true;
                    if (p.fogo != null) p.fogo.SetActive(false);
                    p.luz = null;
                }
            }
            foreach (int a in _paraDesmontar) DesmontarO(a);
            if (!ligada) return;
            for (int a = 0; a < lista.Count; a++)
            {
                if (_pecas.ContainsKey(a)) continue;
                var d = lista[a];
                float perto = GrupoDeSobreviventes.PertoDeUmJogador(d.centro);
                if (perto <= Montar) MontarO(a, d, perto <= AlcanceDaMalha);
            }
        }

        void DesmontarO(int a)
        {
            if (!_pecas.TryGetValue(a, out var p)) return;
            _pecas.Remove(a);
            if (p.raiz != null) Destroy(p.raiz);
            if (p.malha != null) Destroy(p.malha);
        }

        void DesmontarTudo()
        {
            _paraDesmontar.Clear();
            foreach (var a in _pecas.Keys) _paraDesmontar.Add(a);
            foreach (int a in _paraDesmontar) DesmontarO(a);
        }

        void MontarO(int a, AcampamentoDaMata d, bool comMalha)
        {
            double inicio = Time.realtimeSinceStartupAsDouble;
            var planta = new PlantaDaMata(d);
            bool vazio = d.estado == (byte)EstadoDaMata.Vazio;
            var giro = Quaternion.Euler(0f, d.giro, 0f);
            var raiz = new GameObject($"Acampamento da mata {a}");
            raiz.transform.SetPositionAndRotation(d.centro, giro);
            var p = new PecasDaMata { raiz = raiz, semente = d.semente, centro = d.centro, giro = d.giro, vazio = vazio, comMalha = comMalha };

            var objetos = ObjetosDoMundo.Instancia;
            var terreno = TerrenoDoMundo.Instancia;
            Material daCidade = objetos != null && objetos.materialDaCidade != null ? objetos.materialDaCidade : terreno != null ? terreno.materialDaCidade : null;

            var desenho = MalhaDeObra.Emprestar(TamanhoDaMalha.Grande);
            var colisoes = new GameObject("Colisões").transform;
            colisoes.SetParent(raiz.transform, false);

            // o chão batido em volta da fogueira e o círculo de pedras
            float hFogo = Altura(d, giro, Vector3.zero, comMalha);
            desenho.Cilindro(Matrix4x4.Translate(new Vector3(0f, hFogo - 0.02f, 0f)), 1.6f, 1.6f, 0.05f, 14, "Terra");
            for (int k = 0; k < 9; k++)
            {
                var dir = PlantaDaMata.Dir(k * 40f);
                desenho.Caixa(Matrix4x4.TRS(new Vector3(dir.x * 0.75f, hFogo + 0.06f, dir.z * 0.75f), Quaternion.Euler(0f, k * 40f, 0f), Vector3.one),
                              new Vector3(0.22f, 0.14f, 0.18f), k % 2 == 0 ? "Pedra" : "PedraEscura");
            }

            int barracas = 0, coisas = 0, puladas = 0;
            foreach (var b in planta.Barracas)
            {
                // com um tronco em cima, tenta 30° para o lado no anel; senão, fica sem ela
                var local = b.pos;
                float giroDaBarraca = b.giro;
                if (TemTronco(d, giro, local))
                {
                    float raio = new Vector2(b.pos.x, b.pos.z).magnitude;
                    local = PlantaDaMata.Dir(b.angulo + 30f) * raio;
                    giroDaBarraca = b.angulo + 30f + 180f;
                    if (TemTronco(d, giro, local))
                    {
                        puladas++;
                        continue;
                    }
                }
                local.y = Altura(d, giro, local, comMalha);
                AcampamentosDoMundo.Barraca(local, giroDaBarraca, desenho, colisoes, b.lona);
                barracas++;
            }
            foreach (var c in planta.Assentos)
            {
                if (TemTronco(d, giro, c.pos)) { puladas++; continue; }
                var local = c.pos;
                local.y = Altura(d, giro, local, comMalha);
                AcampamentosDoMundo.Coisa(PlantaDoAcampamento.CoisaSolta.Toco, local, c.giro, desenho, colisoes);
            }
            foreach (var c in planta.Coisas)
            {
                if (TemTronco(d, giro, c.pos)) { puladas++; continue; }
                var local = c.pos;
                local.y = Altura(d, giro, local, comMalha);
                switch (c.tipo)
                {
                    case PlantaDaMata.Coisa.Lenha: PilhaDeLenha(local, c.giro, desenho, colisoes); break;
                    case PlantaDaMata.Coisa.Varal: Varal(local, c.giro, planta.Semente, desenho); break;
                    case PlantaDaMata.Coisa.TroncoBanco: AcampamentosDoMundo.Coisa(PlantaDoAcampamento.CoisaSolta.Toco, local, c.giro, desenho, colisoes); break;
                    case PlantaDaMata.Coisa.Barril: AcampamentosDoMundo.Coisa(PlantaDoAcampamento.CoisaSolta.Barril, local, c.giro, desenho, colisoes); break;
                    default: AcampamentosDoMundo.Coisa(PlantaDoAcampamento.CoisaSolta.Caixas, local, c.giro, desenho, colisoes); break;
                }
                coisas++;
            }

            var go = new GameObject("Barracas e coisas");
            go.transform.SetParent(raiz.transform, false);
            p.malha = desenho.ParaMesh($"Acampamento da mata {a}");
            go.AddComponent<MeshFilter>().sharedMesh = p.malha;
            go.AddComponent<MeshRenderer>().sharedMaterial = daCidade;
            MalhaDeObra.Devolver(desenho);

            Fogueira(p, hFogo);
            _pecas[a] = p;
            NavMeshDoMundo.Mudou(new Bounds(d.centro + Vector3.up * 3f, new Vector3(2f * Raio + 8f, 14f, 2f * Raio + 8f)));
            if (_montadosUmaVez.Add(d.semente))
                Debug.Log($"[Mata] Acampamento {a} montado nesta máquina: {barracas} barracas, {coisas} coisas" +
                          $"{(puladas > 0 ? $" ({puladas} {(puladas == 1 ? "pulada" : "puladas")} por tronco)" : "")}{(vazio ? ", vazio (sem fogo)" : "")}, " +
                          $"em {(Time.realtimeSinceStartupAsDouble - inicio) * 1000.0:0} ms.");
        }

        // a altura do chão no ponto local, relativa ao centro (o espaço da raiz)
        static float Altura(AcampamentoDaMata d, Quaternion giro, Vector3 local, bool comMalha)
        {
            var w = d.centro + giro * new Vector3(local.x, 0f, local.z);
            return AlturaDoChao(w.x, w.z, d.centro.y, comMalha) - d.centro.y;
        }

        static bool TemTronco(AcampamentoDaMata d, Quaternion giro, Vector3 local)
        {
            var w = d.centro + giro * new Vector3(local.x, 0f, local.z);
            return ArvoresDoMundo.MaisPerto(w, 1.2f, out _, out _, out _, null);
        }

        // a pilha de lenha: três camadas de toras deitadas e o cepo de rachar ao lado (o lenhador fica do lado da fogueira,
        // virado para o meio da pilha: PlantaDaMata, o posto 3)
        static void PilhaDeLenha(Vector3 pos, float giro, MalhaDeObra desenho, Transform colisoes)
        {
            var M = Matrix4x4.TRS(pos, Quaternion.Euler(0f, giro, 0f), Vector3.one);
            var deitada = Quaternion.Euler(0f, 0f, -90f);   // o eixo do cilindro (o +y) vira o +x
            for (int camada = 0; camada < 3; camada++)
            {
                int toras = 4 - camada;
                for (int k = 0; k < toras; k++)
                {
                    float z = (k - (toras - 1) * 0.5f) * 0.24f;
                    var T = Matrix4x4.TRS(new Vector3(-0.55f, 0.12f + camada * 0.2f, z), deitada, Vector3.one);
                    desenho.Cilindro(M * T, 0.11f, 0.11f, 1.1f, 7, (camada + k) % 2 == 0 ? "Tronco" : "TroncoClaro");
                }
            }
            // o cepo, de pé, a 0,9 m do meio da pilha, de lado (o -z dela: tangente ao anel)
            desenho.Cilindro(M * Matrix4x4.Translate(new Vector3(0f, 0f, -0.9f)), 0.26f, 0.24f, 0.45f, 9, "TroncoEscuro");
            desenho.Caixa(M * Matrix4x4.TRS(new Vector3(0.1f, 0.5f, -0.9f), Quaternion.Euler(0f, 25f, 0f), Vector3.one), new Vector3(0.12f, 0.1f, 0.3f), "TroncoClaro");
            var colisao = new GameObject("Lenha");
            colisao.transform.SetParent(colisoes, false);
            colisao.transform.localPosition = M.MultiplyPoint3x4(new Vector3(0f, 0.35f, 0f));
            colisao.transform.localRotation = M.rotation;
            colisao.AddComponent<BoxCollider>().size = new Vector3(1.2f, 0.7f, 1f);
        }

        // o varal: dois postes, a corda e as roupas penduradas (sem colisão: passa-se por baixo)
        static void Varal(Vector3 pos, float giro, int semente, MalhaDeObra desenho)
        {
            var M = Matrix4x4.TRS(pos, Quaternion.Euler(0f, giro, 0f), Vector3.one);
            desenho.Caixa(M * Matrix4x4.Translate(new Vector3(-1.3f, 0.85f, 0f)), new Vector3(0.08f, 1.7f, 0.08f), "Madeira");
            desenho.Caixa(M * Matrix4x4.Translate(new Vector3(1.3f, 0.85f, 0f)), new Vector3(0.08f, 1.7f, 0.08f), "Madeira");
            desenho.Caixa(M * Matrix4x4.Translate(new Vector3(0f, 1.62f, 0f)), new Vector3(2.6f, 0.02f, 0.02f), "Saco");
            string[] cores = { "PlacaBranca", "CarroAzul", "Laranja", "Saco", "CarroVinho" };
            var r = new System.Random(semente ^ 0x51ED27);
            for (int k = 0; k < 3; k++)
            {
                float x = -0.8f + k * 0.8f + (float)r.NextDouble() * 0.2f;
                float alto = 0.45f + (float)r.NextDouble() * 0.3f;
                desenho.Caixa(M * Matrix4x4.Translate(new Vector3(x, 1.61f - alto * 0.5f, 0f)), new Vector3(0.5f, alto, 0.02f), cores[r.Next(cores.Length)]);
            }
        }

        // a fogueira: a malha da fogueira montada e o fogo (as chamas e a luz). No Vazio, só a fogueira fria
        void Fogueira(PecasDaMata p, float altura)
        {
            var construcoes = ConstrucoesNoMundo.Instancia;
            if (construcoes == null || p.raiz == null) return;
            var go = new GameObject("Fogueira da mata");
            go.transform.SetParent(p.raiz.transform, false);
            go.transform.localPosition = new Vector3(0f, altura, 0f);
            var malha = construcoes.MalhaDe(Item.Fogueira);
            if (malha != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = malha;
                go.AddComponent<MeshRenderer>().sharedMaterial = construcoes.material;
            }
            if (p.vazio) return;
            p.fogo = ConstrucoesNoMundo.Fogo(go.transform, new Vector3(0f, 0.12f, 0f), construcoes.materialDoFogo, 1.15f, 14f, true, go.layer);
            p.luz = p.fogo != null ? p.fogo.GetComponent<Light>() : null;
            if (p.fogo != null && _fogueirasApagadas) p.fogo.SetActive(false);
        }

        // ------------------------------------------------------------------ a chuva e o fogo (a mesma regra do acampamento grande)

        // a chuva molha as fogueiras (fora do teto: todas) até apagar; elas voltam um minuto depois de a chuva passar
        float _molhada, _semChuvaDesde = -1f;
        bool _fogueirasApagadas;
        const float ReacenderDepoisDaChuva = 60f;

        void ChuvaNasFogueiras()
        {
            float agora = Time.time, chuva = Tempo.Chuva;
            if (chuva > ConstrucoesNoMundo.ChuvaQueMolha)
            {
                _semChuvaDesde = -1f;
                _molhada = Mathf.Min(1f, _molhada + Time.deltaTime * chuva / ConstrucoesNoMundo.SegundosParaApagarAFogueira);
                if (_molhada >= 1f) _fogueirasApagadas = true;
            }
            else
            {
                if (_semChuvaDesde < 0f) _semChuvaDesde = agora;
                _molhada = Mathf.Max(0f, _molhada - Time.deltaTime / ConstrucoesNoMundo.SegundosParaSecar);
                if (_fogueirasApagadas && agora - _semChuvaDesde > ReacenderDepoisDaChuva) _fogueirasApagadas = false;
            }
        }

        /// <summary>As fogueiras da mata estão apagadas pela chuva nesta máquina (a fumaça de longe também some).</summary>
        internal bool FogueirasApagadas => _fogueirasApagadas;

        // o fogo tremula (como no acampamento grande)
        void Fogueiras()
        {
            if (_pecas.Count == 0) return;
            float agora = Time.time;
            foreach (var p in _pecas.Values)
            {
                if (p.fogo == null || p.vazio) continue;
                if (p.fogo.activeSelf == _fogueirasApagadas) p.fogo.SetActive(!_fogueirasApagadas);
                if (_fogueirasApagadas || p.luz == null) continue;
                p.luz.intensity = 2.6f + 0.9f * Mathf.PerlinNoise(agora * 3.1f, p.centro.x) + 0.4f * Mathf.Sin(agora * 17f + p.centro.z);
            }
        }
    }
}
