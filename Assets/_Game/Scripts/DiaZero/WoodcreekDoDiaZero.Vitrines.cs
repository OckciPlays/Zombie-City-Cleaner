using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.DiaZero
{
    /// <summary>
    /// As vitrines das lojas novas da Woodcreek no Dia 0 (02/12/2026, a etapa 1 do Docs/27-O-D0-Cheio-e-o-Drey-Rey.md; o Pedro:
    /// "hoje existem bastante lojas que não tem nada lá dentro [...] uma loja de pesca (lá teria o caiaque por uns 5000 e
    /// algumas iscas, alguns trofeis de peixe), uma loja de moveis só para demonstração mesmo"). Em cada máquina, quando a
    /// obra da loja entra (<see cref="AbrirALoja"/>), depois das prateleiras e dos produtos:
    ///  - <b>a pesca:</b> o caiaque num cavalete no meio do salão (à venda: <see cref="CaiaqueNaVitrine"/>), os troféus de
    ///    peixe na parede do fundo (os peixes do jogo em placas de madeira), a cabeça de cervo e o quadro do barco;
    ///  - <b>os móveis:</b> o showroom, com os conjuntos da <see cref="MobiliaNova"/> (as salas, os quartos, as mesas) e uma
    ///    placa com o preço na frente de cada um. Nada é vendido;
    ///  - <b>o camping:</b> a barraca montada no meio, com o saco de dormir, o fogareiro, os galões e a fogueira de mentira;
    ///  - <b>os eletrônicos:</b> as TVs no rack, o computador, a estação de rádio e a TV de parede;
    ///  - <b>a lanchonete:</b> as mesas com as cadeiras, a cozinha no fundo (o fogão, a coifa, a geladeira, a pia) e a
    ///    máquina de lanches;
    ///  - <b>os brinquedos:</b> o tapete redondo e as plantas (as caixas coloridas vão nas prateleiras: LojaDoDiaZero).
    /// Os móveis da <see cref="MobiliaNova"/> vêm do molde da <see cref="MobiliaNovaDoMundo"/> (sem as partes que abrem e sem
    /// a cama de dormir), com a colisão das caixas da mobília.
    /// </summary>
    public partial class WoodcreekDoDiaZero
    {
        /// <summary>
        /// A metade da largura (x) e do fundo (z) do meio do salão livre das gôndolas: o caiaque, a barraca, as TVs; nas roupas,
        /// a mesa das mochilas. Zero: nenhum.
        /// </summary>
        public static Vector2 MeioReservado(LojaDoDia t) => t switch
        {
            LojaDoDia.Roupas => new Vector2(2.4f, 1.6f),
            LojaDoDia.Pesca => new Vector2(3.4f, 2.0f),
            LojaDoDia.Camping => new Vector2(3.0f, 3.0f),
            LojaDoDia.Eletronicos => new Vector2(3.4f, 2.6f),
            _ => Vector2.zero,
        };

        // a parede: o meio dela é a beira do cômodo; a face de dentro fica a meia espessura (e um respiro)
        static float MeiaParede => Medidas.DoJogo.esp / 2f + 0.02f;

        /// <summary>Sem as prateleiras do salão (o showroom dos móveis e as mesas da lanchonete).</summary>
        public static bool SemPrateleiras(LojaDoDia t) => t == LojaDoDia.Moveis || t == LojaDoDia.Lanchonete;

        // a planta na obra (as lojas comuns: a matriz é a identidade, com o espelho)
        static Vector3 NaObra(PlantaDeLoja p, float x, float y, float z) => new Vector3(p.espelhar ? -x : x, y, z);
        static float GiroNaObra(PlantaDeLoja p, float giro) => p.espelhar ? -giro : giro;

        // ------------------------------------------------------------------ o salão: o que está ocupado

        sealed class SalaoDaVitrine
        {
            public readonly PlantaDeLoja p;
            public readonly Comodo s;
            public readonly List<Rect> ocupado = new List<Rect>();
            /// <summary>Os vãos da parede do fundo (as portas para os fundos): x de cada um.</summary>
            public readonly List<float> portasDoFundo = new List<float>();

            public SalaoDaVitrine(PlantaDeLoja p, IEnumerable<PontoDeMovel> pontos, IEnumerable<Rect> balcoes)
            {
                this.p = p;
                s = p.Salao;
                foreach (var pm in pontos)
                    if (pm.comodo == "salao" && pm.andar == 0 && pm.OcupaOChao) ocupado.Add(Pe(pm.centro.x, pm.centro.z, pm.giro, pm.tamanho, 0.7f));
                foreach (var b in balcoes) ocupado.Add(Rect.MinMaxRect(b.xMin - 1.2f, b.yMin - 1.2f, b.xMax + 1.2f, b.yMax + 1.2f));
                var porta = p.ligacoes.Find(l => l.b == null && l.lado == 0);
                float xp = porta != null ? porta.pos : 0f;
                ocupado.Add(Rect.MinMaxRect(xp - 1.5f, s.z0 - 1f, xp + 1.5f, s.z0 + 3.6f));
                foreach (var l in p.ligacoes)
                {
                    if (l.b == null || (l.a != s && l.b != s)) continue;
                    var outro = l.a == s ? l.b : l.a;
                    if (outro == null || outro.z0 < s.z1 - 0.3f) continue;
                    portasDoFundo.Add(l.pos);
                    ocupado.Add(Rect.MinMaxRect(l.pos - 1.4f, s.z1 - 2.6f, l.pos + 1.4f, s.z1 + 1f));
                }
            }

            /// <summary>O pé (no chão da planta) de um móvel no meio (x, z), girado, com a folga em volta.</summary>
            public static Rect Pe(float x, float z, float giro, Vector3 tamanho, float folga)
            {
                bool deitado = Mathf.Abs(Mathf.Sin(giro * Mathf.Deg2Rad)) > 0.7f;
                float mx = (deitado ? tamanho.z : tamanho.x) / 2f + folga, mz = (deitado ? tamanho.x : tamanho.z) / 2f + folga;
                return Rect.MinMaxRect(x - mx, z - mz, x + mx, z + mz);
            }

            public bool Livre(Rect r)
            {
                if (r.xMin < s.x0 + 0.05f || r.xMax > s.x1 - 0.05f || r.yMin < s.z0 + 0.05f || r.yMax > s.z1 - 0.05f) return false;
                foreach (var o in ocupado) if (o.Overlaps(r)) return false;
                return true;
            }

            /// <summary>
            /// O primeiro lugar livre (o meio do pé) para um móvel de 'tamanho' (x largo, z fundo) virado 'giro', numa grade do
            /// salão a partir do meio; false sem lugar. Achado, o lugar fica ocupado (com a folga para passar).
            /// </summary>
            public bool Lugar(Vector3 tamanho, float giro, float folga, out Vector2 meio, bool doMeio = true)
            {
                meio = default;
                float cx = s.Cx, cz = s.Cz;
                var tentativas = new List<Vector2>();
                for (float dz = -6f; dz <= 6f; dz += 0.5f)
                    for (float dx = -9f; dx <= 9f; dx += 0.5f)
                        tentativas.Add(new Vector2(cx + dx, cz + dz));
                if (doMeio) tentativas.Sort((a, b) => ((a - new Vector2(cx, cz)).sqrMagnitude).CompareTo((b - new Vector2(cx, cz)).sqrMagnitude));
                foreach (var t in tentativas)
                {
                    var r = Pe(t.x, t.y, giro, tamanho, folga);
                    if (!Livre(r)) continue;
                    meio = t;
                    ocupado.Add(r);
                    return true;
                }
                return false;
            }

            /// <summary>Um x livre na parede do fundo (longe das portas dos fundos e dos já usados), para uma peça de 'largura'.</summary>
            public bool NaParedeDoFundo(float largura, List<float> usados, out float x)
            {
                x = 0f;
                for (float t = 0.5f; t < 1f; t += 0.0625f)
                    foreach (float lado in new[] { -1f, 1f })
                    {
                        float cand = s.Cx + lado * (t - 0.5f) * (s.x1 - s.x0);
                        if (cand - largura / 2f < s.x0 + 0.4f || cand + largura / 2f > s.x1 - 0.4f) continue;
                        bool perto = false;
                        foreach (float d in portasDoFundo) perto |= Mathf.Abs(d - cand) < 1.2f + largura / 2f;
                        foreach (float u in usados) perto |= Mathf.Abs(u - cand) < 0.4f + largura;
                        if (perto) continue;
                        x = cand;
                        usados.Add(cand);
                        return true;
                    }
                return false;
            }
        }

        // ------------------------------------------------------------------ as vitrines de cada loja

        void Vitrines(GameObject go, LojaDoDiaZero loja, LojaDoDia tipo, PlantaDeLoja p, List<PontoDeMovel> naPlanta, List<Rect> balcoes)
        {
            var salao = new SalaoDaVitrine(p, naPlanta, balcoes);
            var pai = new GameObject("Vitrines do Dia 0").transform;
            pai.SetParent(go.transform, false);
            var moveis = new List<PontoDeMovel>();
            var obra = new Obra(p.semente + 77, Medidas.DoJogo);   // as peças de caixas (nas coordenadas da obra)
            switch (tipo)
            {
                case LojaDoDia.Pesca: VitrineDaPesca(pai, loja, p, salao, moveis, obra); break;
                case LojaDoDia.Moveis: Showroom(pai, p, salao, moveis, loja); break;
                case LojaDoDia.Camping: VitrineDoCamping(p, salao, moveis, obra); break;
                case LojaDoDia.Eletronicos: VitrineDosEletronicos(p, salao, moveis); break;
                case LojaDoDia.Lanchonete: Lanchonete(p, salao, moveis); break;
                case LojaDoDia.Brinquedos: VitrineDosBrinquedos(p, salao, moveis); break;
            }
            PorOsMoveis(pai, moveis, p.semente, loja);
            if (obra.vis.Triangulos > 0)
            {
                var d = new GameObject("Peças da vitrine");
                d.transform.SetParent(pai, false);
                d.AddComponent<MeshFilter>().sharedMesh = obra.vis.ParaMesh("Peças da vitrine");
                d.AddComponent<MeshRenderer>().sharedMaterial = material;
                if (obra.col.Triangulos > 0) d.AddComponent<MeshCollider>().sharedMesh = obra.col.ParaMesh("Peças da vitrine (colisão)");
                d.AddComponent<ApagarAsMalhas>();
            }
            MalhaDeObra.Devolver(obra.vis);
            MalhaDeObra.Devolver(obra.col);
        }

        // um conjunto da MobiliaNova no chão (x, z da planta), virado 'giro' (a frente dele para o +z girado); false sem o modelo
        static bool Conjunto(List<PontoDeMovel> moveis, PlantaDeLoja p, string modelo, float x, float z, float giro, float altura = 0f)
        {
            if (!MobiliaNova.EhNovo(modelo)) return false;
            var pm = new PontoDeMovel
            {
                tipo = modelo, comodo = "salao", andar = 0, centro = new Vector3(x, PlantaDeLoja.Piso, z), giro = giro,
                tamanho = MobiliaNova.Pe(modelo), altura = altura,
            };
            moveis.Add(p.espelhar ? pm.Espelhado() : pm);
            return true;
        }

        // um conjunto no primeiro lugar livre do salão; false sem lugar
        static bool ConjuntoLivre(List<PontoDeMovel> moveis, PlantaDeLoja p, SalaoDaVitrine salao, string modelo, float giro, float folga, out Vector2 meio)
        {
            meio = default;
            if (!MobiliaNova.EhNovo(modelo)) return false;
            if (!salao.Lugar(MobiliaNova.Pe(modelo), giro, folga, out meio)) return false;
            return Conjunto(moveis, p, modelo, meio.x, meio.y, giro);
        }

        // uma peça pendurada na parede do fundo (as costas na parede, a frente para dentro), a 'y' do chão
        static bool NaParede(List<PontoDeMovel> moveis, PlantaDeLoja p, SalaoDaVitrine salao, string modelo, float y, List<float> usados)
        {
            if (!MobiliaNova.EhNovo(modelo)) return false;
            var pe = MobiliaNova.Pe(modelo);
            if (!salao.NaParedeDoFundo(pe.x, usados, out float x)) return false;
            return Conjunto(moveis, p, modelo, x, salao.s.z1 - MeiaParede - pe.z / 2f, 180f, y);
        }

        // os móveis da MobiliaNova (os moldes da MobiliaNovaDoMundo), com a colisão das caixas da mobília
        void PorOsMoveis(Transform pai, List<PontoDeMovel> moveis, int semente, LojaDoDiaZero loja)
        {
            var mundo = MobiliaNovaDoMundo.Instancia;
            if (mundo == null || moveis.Count == 0) return;
            var pecas = new List<MobiliaNova.Peca>();
            var dono = new GameObject("Móveis da vitrine").transform;
            dono.SetParent(pai, false);
            for (int i = 0; i < moveis.Count; i++)
            {
                pecas.Clear();
                MobiliaNova.Pecas(moveis[i], MobiliaNova.Sorte(moveis[i], semente, i), pecas);
                foreach (var q in pecas)
                {
                    var o = mundo.Novo(q.modelo, q.variacao, dono);
                    if (o == null) continue;
                    o.transform.SetLocalPositionAndRotation(q.origem, Quaternion.Euler(0f, q.giro, 0f));
                    o.transform.localScale = Vector3.one * MedidasDaMobilia.Escala;
                    // (só vitrine: as camas não salvam, e as partes não abrem)
                    foreach (var c in o.GetComponentsInChildren<Salvar.CamaDeDormir>(true)) Destroy(c);
                    foreach (var c in o.GetComponentsInChildren<Interagivel>(true)) Destroy(c);
                    // (02/12/2026, a etapa 2) os assentos das mesas, para quem come (as contas do LugaresDoBunker: em pé 12 cm
                    // na frente da cadeira, ou 24 cm atrás do banco, virado como ela; o sentar leva o corpo ao assento)
                    if (loja != null && (q.modelo == "Cadeira" || q.modelo == "CadeiraEstofada" || q.modelo == "BancoRefeitorio") && MedidasDaMobilia.Tem(q.modelo))
                    {
                        float e = MedidasDaMobilia.Escala;
                        var t = MedidasDaMobilia.Real(q.modelo) * e;
                        var mm = MedidasDaMobilia.Meio(q.modelo) * e;
                        var giro = Quaternion.Euler(0f, q.giro, 0f);
                        string mesaDoConjunto = moveis[i].tipo;
                        float mesa = MedidasDaMobilia.Tem(mesaDoConjunto) ? MedidasDaMobilia.Real(mesaDoConjunto).y * e : 0.95f;
                        if (q.modelo == "BancoRefeitorio")
                            for (int k = -2; k < 2; k++)
                            {
                                var local = q.origem + giro * new Vector3((k + 0.5f) * 0.7f, 0f, mm.y - t.z / 2f - 0.24f);
                                loja.Assentos.Add((dono.TransformPoint(local), (dono.rotation * giro).eulerAngles.y, true, mesa));
                            }
                        else
                        {
                            var local = q.origem + giro * new Vector3(0f, 0f, mm.y + t.z / 2f + 0.12f);
                            loja.Assentos.Add((dono.TransformPoint(local), (dono.rotation * giro).eulerAngles.y, false, mesa));
                        }
                    }
                }
            }
            var col = new Obra(semente + 91, Medidas.DoJogo);
            MobiliaNova.Caixas(moveis, col.col);
            if (col.col.Triangulos > 0)
            {
                var c = new GameObject("Colisão dos móveis da vitrine");
                c.transform.SetParent(pai, false);
                var malha = col.col.ParaMesh("Colisão dos móveis da vitrine");
                c.AddComponent<MeshCollider>().sharedMesh = malha;
                c.AddComponent<ApagarAsMalhas>();
            }
            MalhaDeObra.Devolver(col.vis);
            MalhaDeObra.Devolver(col.col);
        }

        // a placa do preço num pé, de frente para o +z dela (nas coordenadas da obra)
        void PlacaDePreco(Transform pai, PlantaDeLoja p, float x, float z, float giro, string texto)
        {
            var t = new GameObject("Placa de preço").transform;
            t.SetParent(pai, false);
            t.localPosition = NaObra(p, x, PlantaDeLoja.Piso, z);
            t.localRotation = Quaternion.Euler(0f, GiroNaObra(p, giro), 0f);
            var o = new Obra(7, Medidas.DoJogo);
            o.Caixa(new Vector3(0f, 0.45f, 0f), new Vector3(0.04f, 0.9f, 0.04f), "Metal");
            o.Caixa(new Vector3(0f, 0.02f, 0f), new Vector3(0.28f, 0.04f, 0.28f), "Metal");
            o.Caixa(new Vector3(0f, 0.98f, 0f), new Vector3(0.62f, 0.2f, 0.02f), "PlacaBranca");
            var m = new GameObject("Pé");
            m.transform.SetParent(t, false);
            m.AddComponent<MeshFilter>().sharedMesh = o.vis.ParaMesh("Placa de preço");
            m.AddComponent<MeshRenderer>().sharedMaterial = material;
            m.AddComponent<ApagarAsMalhas>();
            MalhaDeObra.Devolver(o.vis);
            MalhaDeObra.Devolver(o.col);
            float altura = Mathf.Min(0.065f, 0.56f / Mathf.Max(4, texto.Length) * 1.2f);
            Escrever(t, new Vector3(0f, 0.98f, 0.012f), texto, altura, ModelosDaEstrada.LetraEscura);
        }

        // ------------------------------------------------------------------ a pesca

        static readonly Item[] PeixesDaParede = { Item.Muskie, Item.Lucio, Item.EsturjaoDoLago, Item.TrutaAncia, Item.BagreCabecaChata, Item.Steelhead };

        void VitrineDaPesca(Transform pai, LojaDoDiaZero loja, PlantaDeLoja p, SalaoDaVitrine salao, List<PontoDeMovel> moveis, Obra obra)
        {
            // o caiaque no cavalete, no meio do salão, ao comprido da largura da loja
            var caiaque = Resources.Load<GameObject>("Caiaque");
            Bounds b = caiaque != null ? LimitesDoDesenho(caiaque) : new Bounds(Vector3.zero, new Vector3(0.8f, 0.4f, 3.6f));
            bool aoLongoDoX = b.size.x >= b.size.z;
            float comprimento = Mathf.Max(b.size.x, b.size.z), largura = Mathf.Min(b.size.x, b.size.z);
            // o caiaque vai com o comprido no x da planta (ou no z, sem lugar): o pé dele no salão
            float giroDoCaiaque = 0f;
            bool achou = salao.Lugar(new Vector3(comprimento + 0.4f, 1f, largura + 0.4f), 0f, 0.6f, out var meio);
            if (!achou && salao.Lugar(new Vector3(comprimento + 0.4f, 1f, largura + 0.4f), 90f, 0.6f, out meio)) { achou = true; giroDoCaiaque = 90f; }
            if (achou)
            {
                var gira = Quaternion.Euler(0f, giroDoCaiaque, 0f);
                Vector3 P(float ao, float lado) => new Vector3(meio.x, 0f, meio.y) + gira * new Vector3(ao, 0f, lado);
                const float alto = 0.55f;
                // os dois cavaletes (as pernas em X e a travessa)
                foreach (float k in new[] { -0.3f, 0.3f })
                {
                    foreach (float lado in new[] { -1f, 1f })
                    {
                        var q = P(k * comprimento, lado * (largura / 2f));
                        obra.Caixa(NaObra(p, q.x, PlantaDeLoja.Piso + alto / 2f, q.z), new Vector3(0.06f, alto, 0.06f), "Madeira", 0f, null, true);
                    }
                    var t0 = P(k * comprimento, 0f);
                    obra.Caixa(NaObra(p, t0.x, PlantaDeLoja.Piso + alto - 0.03f, t0.z), new Vector3(0.08f, 0.06f, largura + 0.12f), "Madeira", GiroNaObra(p, giroDoCaiaque));
                }
                var t = new GameObject("Caiaque à venda").transform;
                t.SetParent(pai, false);
                // o meio de baixo do desenho no alto dos cavaletes
                t.localRotation = Quaternion.Euler(0f, GiroNaObra(p, (aoLongoDoX ? 0f : 90f) + giroDoCaiaque), 0f);
                t.localPosition = NaObra(p, meio.x, PlantaDeLoja.Piso + alto, meio.y) - t.localRotation * new Vector3(b.center.x, b.min.y, b.center.z);
                if (caiaque != null) CopiarODesenho(caiaque, t);
                var col = t.gameObject.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = b.center;
                col.size = b.size + new Vector3(0.1f, 0.2f, 0.1f);
                t.gameObject.AddComponent<CaiaqueNaVitrine>();
                var placa = P(-comprimento * 0.5f - 0.2f, -largura / 2f - 0.45f);
                PlacaDePreco(pai, p, placa.x, placa.z, 180f, $"CAIAQUE  {PrecosDoDiaZero.Dinheiro(PrecosDoDiaZero.PrecoDoCaiaque)}");
            }
            else Debug.LogWarning("[Dia 0] Loja de pesca: sem lugar no salão para o caiaque.");

            // os troféus de peixe: a placa de madeira e o peixe de lado, na parede do fundo, a 2,2 m
            var usados = new List<float>();
            var itens = ItensNoMundo.Instancia;
            foreach (var peixe in PeixesDaParede)
            {
                var malha = itens != null ? itens.MalhaDe(peixe) : null;
                if (malha == null) continue;
                var mb = malha.bounds;
                float comp = Mathf.Min(1.6f, mb.size.x * 1.5f);   // (os troféus são os maiores que alguém já pescou)
                float k = comp / Mathf.Max(0.05f, mb.size.x);
                if (!salao.NaParedeDoFundo(comp + 0.3f, usados, out float x)) break;
                float z = salao.s.z1 - MeiaParede;
                obra.Caixa(NaObra(p, x, 2.25f, z - 0.02f), new Vector3(comp + 0.3f, Mathf.Max(0.32f, mb.size.z * k + 0.18f), 0.04f), "Madeira");
                var t = new GameObject($"Troféu: {Itens.Nome(peixe)}").transform;
                t.SetParent(pai, false);
                // o peixe deitado de lado (o y dele é a grossura): em pé na parede, o flanco para dentro do salão
                t.localRotation = Quaternion.Euler(0f, GiroNaObra(p, 180f), 0f) * Quaternion.Euler(-90f, 0f, 0f);
                float escala = k;
                t.localScale = Vector3.one * escala;
                t.localPosition = NaObra(p, x, 2.25f, z - 0.06f - mb.size.y * escala / 2f) - t.localRotation * (mb.center * escala);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = malha;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = itens.MaterialDe(peixe);
            }
            NaParede(moveis, p, salao, "CabecaDeCervo", 1.75f, usados);
            NaParede(moveis, p, salao, "QuadroBarco", 1.5f, usados);
            ConjuntoLivre(moveis, p, salao, "Galoes", 180f, 0.4f, out _);
        }

        /// <summary>A caixa do desenho de um prefab (nas coordenadas dele), pelas malhas.</summary>
        public static Bounds LimitesDoDesenho(GameObject prefab)
        {
            bool tem = false;
            var b = new Bounds();
            var raiz = prefab.transform.worldToLocalMatrix;
            foreach (var f in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                var m = raiz * f.transform.localToWorldMatrix;
                var mb = f.sharedMesh.bounds;
                for (int c = 0; c < 8; c++)
                {
                    var q = m.MultiplyPoint3x4(new Vector3((c & 1) == 0 ? mb.min.x : mb.max.x, (c & 2) == 0 ? mb.min.y : mb.max.y, (c & 4) == 0 ? mb.min.z : mb.max.z));
                    if (!tem) { b = new Bounds(q, Vector3.zero); tem = true; }
                    else b.Encapsulate(q);
                }
            }
            return b;
        }

        /// <summary>O desenho de um prefab (as malhas e os materiais, sem os componentes) como filho de 'pai'.</summary>
        public static void CopiarODesenho(GameObject prefab, Transform pai)
        {
            var raiz = prefab.transform.worldToLocalMatrix;
            foreach (var f in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<MeshRenderer>();
                if (f.sharedMesh == null || r == null) continue;
                var m = raiz * f.transform.localToWorldMatrix;
                var go = new GameObject(f.name);
                go.transform.SetParent(pai, false);
                go.transform.localPosition = m.GetColumn(3);
                go.transform.localRotation = m.rotation;
                go.transform.localScale = m.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
            }
        }

        // ------------------------------------------------------------------ os móveis

        // o showroom: os conjuntos pelo salão, cada um com a placa do preço na frente
        static readonly (string modelo, string nome, int preco)[] DoShowroom =
        {
            ("Sofa3", "SOFÁ 3 LUGARES", 899), ("SofaL", "SOFÁ DE CANTO", 1490), ("CamaCasal", "CAMA DE CASAL", 1190),
            ("Mesa6", "MESA COM 6 CADEIRAS", 980), ("GuardaRoupa3", "GUARDA-ROUPA", 760), ("TVConsole", "RACK COM TV", 640),
            ("CamaSolteiro", "CAMA DE SOLTEIRO", 520), ("Comoda6", "CÔMODA", 430), ("MesaRedonda", "MESA REDONDA", 390),
            ("EstanteLivros", "ESTANTE", 310), ("Penteadeira", "PENTEADEIRA", 450), ("Sofa1", "POLTRONA", 360),
            ("MesaEscritorio", "MESA DE ESCRITÓRIO", 420), ("Lareira", "LAREIRA ELÉTRICA", 690),
        };

        void Showroom(Transform pai, PlantaDeLoja p, SalaoDaVitrine salao, List<PontoDeMovel> moveis, LojaDoDiaZero showroom)
        {
            int postos = 0;
            foreach (var (modelo, nome, preco) in DoShowroom)
            {
                // de frente para a porta (o -z da planta)
                if (!ConjuntoLivre(moveis, p, salao, modelo, 180f, 1.0f, out var meio)) continue;
                var pe = MobiliaNova.Pe(modelo);
                PlacaDePreco(pai, p, meio.x + pe.x / 2f - 0.25f, meio.y - pe.z / 2f - 0.45f, 180f, $"{nome}  {PrecosDoDiaZero.Dinheiro(preco)}");
                // (02/12/2026, a etapa 2) quem olha o móvel: na frente dele, virado para ele (o +z da planta)
                if (showroom != null)
                    showroom.PontosDeOlhar.Add((pai.parent.TransformPoint(NaObra(p, meio.x - 0.3f, PlantaDeLoja.Piso, meio.y - pe.z / 2f - 0.75f)),
                                                (pai.parent.rotation * Quaternion.Euler(0f, GiroNaObra(p, 0f), 0f)).eulerAngles.y));
                postos++;
            }
            var usados = new List<float>();
            NaParede(moveis, p, salao, "QuadroPaisagem", 1.5f, usados);
            NaParede(moveis, p, salao, "QuadroFlores", 1.5f, usados);
            if (postos == 0) Debug.LogWarning("[Dia 0] Loja de móveis: o salão não coube nenhum conjunto.");
        }

        // ------------------------------------------------------------------ o camping

        void VitrineDoCamping(PlantaDeLoja p, SalaoDaVitrine salao, List<PontoDeMovel> moveis, Obra obra)
        {
            // a barraca: o chão, as duas abas do telhado, as pontas e a porta aberta; o saco de dormir e o fogareiro na frente
            if (salao.Lugar(new Vector3(2.6f, 1.4f, 3.4f), 0f, 0.8f, out var meio))
            {
                float x = meio.x, z = meio.y + 0.4f, chao = PlantaDeLoja.Piso;
                const float L = 2.2f, C = 2.4f, A = 1.25f;
                float aba = Mathf.Sqrt((L / 2f) * (L / 2f) + A * A), inclina = Mathf.Atan2(A, L / 2f) * Mathf.Rad2Deg;
                obra.Caixa(NaObra(p, x, chao + 0.01f, z), new Vector3(L + 0.3f, 0.02f, C + 0.3f), "PlasticoCinza");
                foreach (float lado in new[] { -1f, 1f })
                {
                    var rot = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -lado * inclina * (p.espelhar ? -1f : 1f)));
                    obra.Caixa(NaObra(p, x + lado * L / 4f, chao + A / 2f, z), new Vector3(aba, 0.03f, C), "PlasticoVerde", 0f, rot, true);
                }
                obra.Caixa(NaObra(p, x, chao + A + 0.02f, z), new Vector3(0.08f, 0.05f, C + 0.1f), "Laranja");
                // o fundo fechado (uma pilha de caixas estreitando) e a porta aberta na frente (as duas abas dobradas)
                for (int k = 0; k < 5; k++)
                {
                    float h = A * (k + 0.5f) / 5f, w = L * (1f - (k + 0.5f) / 5f);
                    obra.Caixa(NaObra(p, x, chao + h, z + C / 2f), new Vector3(w, A / 5f, 0.03f), "PlasticoVerde");
                }
                obra.Caixa(NaObra(p, x - L * 0.32f, chao + A * 0.35f, z - C / 2f - 0.1f), new Vector3(0.5f, A * 0.7f, 0.03f), "PlasticoVerde", 25f);
                obra.Caixa(NaObra(p, x + L * 0.32f, chao + A * 0.35f, z - C / 2f - 0.1f), new Vector3(0.5f, A * 0.7f, 0.03f), "PlasticoVerde", -25f);
                // a fogueira de mentira na frente: as pedras em roda e as lenhas cruzadas
                float fz = z - C / 2f - 0.9f;
                for (int k = 0; k < 8; k++)
                {
                    float a = k * 45f * Mathf.Deg2Rad;
                    obra.Caixa(NaObra(p, x + Mathf.Cos(a) * 0.32f, chao + 0.06f, fz + Mathf.Sin(a) * 0.32f), new Vector3(0.14f, 0.12f, 0.12f), "Pedra", k * 45f);
                }
                obra.Caixa(NaObra(p, x, chao + 0.08f, fz), new Vector3(0.5f, 0.07f, 0.07f), "Tronco", 30f);
                obra.Caixa(NaObra(p, x, chao + 0.12f, fz), new Vector3(0.5f, 0.07f, 0.07f), "Tronco", -30f);
                obra.Caixa(NaObra(p, x, chao + 0.18f, fz), new Vector3(0.14f, 0.16f, 0.14f), "Laranja", 45f);
            }
            ConjuntoLivre(moveis, p, salao, "SacoDeDormir", 180f, 0.4f, out _);
            ConjuntoLivre(moveis, p, salao, "Colchonete", 180f, 0.4f, out _);
            ConjuntoLivre(moveis, p, salao, "Fogareiro", 180f, 0.4f, out _);
            ConjuntoLivre(moveis, p, salao, "Galoes", 180f, 0.4f, out _);
            var usados = new List<float>();
            NaParede(moveis, p, salao, "CabecaDeCervo", 1.75f, usados);
            NaParede(moveis, p, salao, "MapaDaParede", 1.4f, usados);
        }

        // ------------------------------------------------------------------ os eletrônicos

        void VitrineDosEletronicos(PlantaDeLoja p, SalaoDaVitrine salao, List<PontoDeMovel> moveis)
        {
            foreach (var modelo in new[] { "TVConsole", "TVConsole", "MesaEscritorio", "EstacaoDeRadio", "RackSimples" })
                ConjuntoLivre(moveis, p, salao, modelo, 180f, 0.9f, out _);
            var usados = new List<float>();
            NaParede(moveis, p, salao, "TVDeParede", 1.6f, usados);
            NaParede(moveis, p, salao, "TVDeParede", 1.6f, usados);
        }

        // ------------------------------------------------------------------ a lanchonete

        void Lanchonete(PlantaDeLoja p, SalaoDaVitrine salao, List<PontoDeMovel> moveis)
        {
            // a cozinha encostada no fundo: o fogão industrial com a coifa, a geladeira grande, a pia e a máquina de lanches
            float z = salao.s.z1 - MeiaParede;
            var usados = new List<float>();
            foreach (var modelo in new[] { "FogaoIndustrial", "GeladeiraGrande", "PiaInox", "MaquinaDeLanches", "Grelha" })
            {
                if (!MobiliaNova.EhNovo(modelo)) continue;
                var pe = MobiliaNova.Pe(modelo);
                if (!salao.NaParedeDoFundo(pe.x, usados, out float x)) continue;
                Conjunto(moveis, p, modelo, x, z - pe.z / 2f, 180f);
                salao.ocupado.Add(Rect.MinMaxRect(x - pe.x / 2f, z - pe.z - 1.2f, x + pe.x / 2f, z + 1f));
                if (modelo == "FogaoIndustrial" && MobiliaNova.EhNovo("Coifa")) Conjunto(moveis, p, "Coifa", x, z - MobiliaNova.Pe("Coifa").z / 2f, 180f, 1.75f);
            }
            // as mesas: as redondas e as de refeitório, com as cadeiras e os bancos do conjunto
            int mesas = 0;
            for (int k = 0; k < 10; k++)
                if (ConjuntoLivre(moveis, p, salao, k % 3 == 2 ? "MesaRefeitorio" : "MesaRedonda", k % 2 == 0 ? 0f : 90f, 0.7f, out _)) mesas++;
            if (mesas == 0) Debug.LogWarning("[Dia 0] Lanchonete: sem lugar para as mesas.");
        }

        /// <summary>
        /// Os móveis de vender da lanchonete (os pontos na planta, para as prateleiras e os produtos): o expositor refrigerado
        /// das bebidas e a vitrine dos lanches, encostados numa parede do lado, perto do caixa.
        /// </summary>
        static List<PontoDeMovel> BalcaoDaLanchonete(PlantaDeLoja p, List<Rect> balcoes)
        {
            var lista = new List<PontoDeMovel>();
            var s = p.Salao;
            float y = PlantaDeLoja.Piso;
            // o lado da parede: o mesmo do caixa (perto da porta)
            float lado = balcoes.Count > 0 && balcoes[0].center.x < s.Cx ? -1f : 1f;
            float parede = lado > 0 ? s.x1 : s.x0;
            float z0 = balcoes.Count > 0 ? balcoes[0].yMax + 1.2f : s.z0 + 4f;
            // a geladeira das bebidas (a frente para dentro: o giro de quem olha para o -x ou o +x)
            var geladeira = new Vector3(1.3f, 2.0f, 0.75f);
            lista.Add(new PontoDeMovel { tipo = "expositor refrigerado", comodo = "salao", andar = 0, giro = lado > 0 ? -90f : 90f,
                                         centro = new Vector3(parede - lado * (geladeira.z / 2f + 0.03f), y, z0 + geladeira.x / 2f), tamanho = geladeira });
            var vitrine = new Vector3(1.8f, 1.0f, 0.7f);
            lista.Add(new PontoDeMovel { tipo = "vitrine", comodo = "salao", andar = 0, giro = lado > 0 ? -90f : 90f,
                                         centro = new Vector3(parede - lado * (vitrine.z / 2f + 0.03f), y, z0 + geladeira.x + 0.3f + vitrine.x / 2f), tamanho = vitrine });
            var prateleira = new Vector3(1.6f, 1.9f, 0.45f);
            lista.Add(new PontoDeMovel { tipo = "prateleira", comodo = "salao", andar = 0, giro = lado > 0 ? -90f : 90f,
                                         centro = new Vector3(parede - lado * (prateleira.z / 2f + 0.03f), y, z0 + geladeira.x + vitrine.x + 0.6f + prateleira.x / 2f), tamanho = prateleira });
            return lista;
        }

        // ------------------------------------------------------------------ os brinquedos

        void VitrineDosBrinquedos(PlantaDeLoja p, SalaoDaVitrine salao, List<PontoDeMovel> moveis)
        {
            ConjuntoLivre(moveis, p, salao, "TapeteRedondo", 0f, 0.3f, out _);
            ConjuntoLivre(moveis, p, salao, "VasoPlanta", 0f, 0.3f, out _);
        }
    }

    /// <summary>
    /// O caiaque da loja de pesca do Dia 0 (02/12/2026, o Pedro: "o caiaque por uns 5000 [...] apenas estético [...] quem
    /// compraria seria somente os jogadores mais experientes"): E compra por $5.000 da carteira do Dia 0. Ele não sai da loja:
    /// fica marcado no personagem (<see cref="Salvar.PersonagemSalvo.caiaque"/>), para uma missão futura.
    /// </summary>
    public class CaiaqueNaVitrine : Interagivel
    {
        public override string Dica(ArmaJogador quem)
        {
            var p = Salvar.EscolhaDoPersonagem.Atual;
            if (p != null && p.caiaque) return "Caiaque (o seu já está reservado)";
            return $"[E] Comprar o caiaque ({PrecosDoDiaZero.Dinheiro(PrecosDoDiaZero.PrecoDoCaiaque)})";
        }

        public override void Usar(ArmaJogador quem)
        {
            var p = Salvar.EscolhaDoPersonagem.Atual;
            if (p != null && p.caiaque)
            {
                InventarioJogador.AvisoLocal("O seu caiaque já está reservado.");
                return;
            }
            DiaZeroDaPartida.Instancia?.PedirOCaiaque();
        }
    }
}
