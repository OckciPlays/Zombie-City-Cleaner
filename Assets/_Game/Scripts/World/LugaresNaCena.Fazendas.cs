using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Documentos;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;
using Forma = ZombieCityCleaner.Mundo.DocumentosDoHospital.Forma;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o C5) As peças do C5 fora dos lotes: a cerca grande do pasto da leiteira
    /// (o projeto, 13.1), atrás do lote do celeiro, 40 × 60 m, com a porteira de 4 m na frente. Os trechos que cairiam numa
    /// estrada, na água ou num lote ficam de fora. Duas vezes: a velha (depois) e a nova (no Antes).
    /// </summary>
    public sealed partial class LugaresNaCena
    {
        /// <summary>O pasto da leiteira no quadro do par: a largura (u, centrada no lote do celeiro), o fundo (v) e a porteira, m.</summary>
        public const float LarguraDoPasto = 40f, FundoDoPasto = 60f, PorteiraDoPasto = 4f, AtrasDoLoteDoPasto = 4f;
        // quantos vãos da cerca (de 2,4 m) vão numa peça
        const int VaosPorPeca = 4;

        partial void PecasDoC5(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || l.Tipo != TipoDoLugarC.Fazenda || l.Numero <= 0 || l.Desenho != DesenhoDaFazenda.Leiteira) return;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return;
            var a = KitDaFazenda.Arranjo(l.Desenho);
            float uc = a.MeioDoLoteDoCeleiro.x, v0 = a.Medidas.LoteDoCeleiro.y + AtrasDoLoteDoPasto, v1 = v0 + FundoDoPasto;
            float u0 = uc - LarguraDoPasto * 0.5f, u1 = uc + LarguraDoPasto * 0.5f, meiaPorteira = PorteiraDoPasto * 0.5f;
            // os 5 lados (a frente em 2, com a porteira no meio), na volta
            var lados = new[]
            {
                (new Vector2(uc + meiaPorteira, v0), new Vector2(u1, v0)),
                (new Vector2(u1, v0), new Vector2(u1, v1)),
                (new Vector2(u1, v1), new Vector2(u0, v1)),
                (new Vector2(u0, v1), new Vector2(u0, v0)),
                (new Vector2(u0, v0), new Vector2(uc - meiaPorteira, v0)),
            };
            int pecas = 0, fora = 0;
            foreach (var (ua, ub) in lados)
            {
                int vaos = Mathf.Max(1, Mathf.RoundToInt((ub - ua).magnitude / KitDaFazenda.VaoDaCerca));
                // os pontos do lado no mundo (com a altura do chão) e se o vão até o seguinte serve
                var pontos = new Vector3[vaos + 1];
                for (int i = 0; i <= vaos; i++)
                {
                    var mp = l.DoPar(Vector2.Lerp(ua, ub, i / (float)vaos));
                    pontos[i] = OrigemDeLakewood.NoMundo(new Vector3(mp.x, chao.Altura(mp.x, mp.y), mp.y));
                }
                int ini = 0;
                while (ini < vaos)
                {
                    if (!VaoDoPastoServe(chao, pontos[ini], pontos[ini + 1]))
                    {
                        fora++;
                        ini++;
                        continue;
                    }
                    int fim = ini + 1;
                    while (fim < vaos && fim - ini < VaosPorPeca && VaoDoPastoServe(chao, pontos[fim], pontos[fim + 1])) fim++;
                    var trecho = new Vector3[fim - ini + 1];
                    for (int k = 0; k < trecho.Length; k++) trecho[k] = pontos[ini + k] - pontos[ini];
                    PorOTrechoDoPasto(l, m, pontos[ini], trecho, pecas);
                    pecas++;
                    ini = fim;
                }
            }
            Debug.Log($"[Fazendas] {l.Nome}: a cerca do pasto em {pecas} trechos ({fora} vãos de fora: estrada, água ou lote).");
        }

        // o vão (os dois pés no mundo) fica fora da estrada, da água e dos lotes
        static bool VaoDoPastoServe(ChaoDeLakewood chao, Vector3 a, Vector3 b)
        {
            for (int k = 0; k <= 2; k++)
            {
                var w = Vector3.Lerp(a, b, k / 2f);
                var p = OrigemDeLakewood.NoMapa(new Vector2(w.x, w.z));
                if (chao.EstradaPerto(p.x, p.y, 6f, out _, out _, out _, out _)) return false;
                if (chao.Agua(p.x, p.y, out _, 2f)) return false;
                if (chao.LoteEm(p.x, p.y, 1.5f) != null) return false;
            }
            return true;
        }

        // um trecho (os pontos no quadro da peça: o primeiro na origem, a altura de cada um em relação a ele) duas vezes: a cerca
        // velha (fora do Antes) e a nova (no Antes)
        static void PorOTrechoDoPasto(LugarDaParteC l, MontadorDeLugar m, Vector3 pe, Vector3[] trecho, int i)
        {
            for (int epoca = 0; epoca < 2; epoca++)
            {
                bool antes = epoca == 1;
                m.Por(new PecaDoLugar
                {
                    Nome = $"a cerca do pasto {i}{(antes ? " (nova)" : "")}",
                    Centro = pe, Giro = 0f, RaioDeMontar = 220f, RaioDeSair = 250f,
                    SoDepois = !antes, SoAntes = antes,
                    Semente = unchecked(l.Semente * 31 + i * 7 + 5),
                    Fazer = (vis, col, s) =>
                    {
                        var r = new System.Random(s);
                        for (int k = 0; k + 1 < trecho.Length; k++)
                            KitDaFazenda.Cerca(vis, col, Matrix4x4.identity, r, trecho[k], trecho[k + 1], antes);
                    },
                });
            }
        }
    }

    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o C5; o projeto, 13.2) Os bilhetes em cadeia das fazendas: o inscrito do C5 no
    /// <see cref="GanchosDaParteC.AoMontarAObra"/> põe, na casa da Sullivan (na mesa da cozinha) e na casa de cada fortificada
    /// (na parede ao lado da porta da frente, por fora, do lado da dobradiça: a porta abre e o papel fica), um papel com um
    /// <see cref="Documento"/> NOVO (o id "fazenda_N"), feito dos modelos do Resources/Documentos/Fazendas.txt (o modelo do
    /// <see cref="Documento.DoArquivo"/> nunca muda). A cadeia, pela distância das fazendas de verdade: a Sullivan manda para
    /// a fortificada mais perto; cada fortificada, para a mais perto das que faltam; a última (a mais perto de Fort Crowley),
    /// para Fort Crowley. Só fora do Antes; nada na queimada (a casa é a ruína). O mesmo em todas as máquinas (o mapa e as
    /// sementes decidem tudo).
    /// </summary>
    public static class BilhetesDasFazendas
    {
        /// <summary>O arquivo dos modelos (em Resources, sem a extensão).</summary>
        public const string Arquivo = "Documentos/Fazendas";
        /// <summary>A altura do meio do bilhete na parede, sobre o chão da porta (m), e o quanto ele fica do lado da dobradiça.</summary>
        public const float AlturaNaParede = 1.45f, AoLadoDaPorta = 0.32f;
        /// <summary>Onde fica Fort Crowley, se o mapa não tiver o lugar (o do EsbocoDeLakewood).</summary>
        public static readonly Vector2 FortCrowleySemOMapa = new Vector2(8900f, 9100f);

        /// <summary>Os papéis dos bilhetes na cena agora (o F1, a ação 62).</summary>
        public static readonly List<PapelNaMira> NaCena = new List<PapelNaMira>();

        // a cadeia: a Farm N -> a Farm M (0: Fort Crowley), feita uma vez por chão
        static ChaoDeLakewood _cadeiaDe;
        static readonly Dictionary<int, int> _aponta = new Dictionary<int, int>();
        static readonly HashSet<int> _logados = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAoComecar()
        {
            NaCena.Clear();
            _cadeiaDe = null;
            _aponta.Clear();
            _logados.Clear();
        }

        // depois do SubsystemRegistration (que zera os ganchos da Parte C), como o CaixasDosLugares
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Inscrever()
        {
            GanchosDaParteC.AoMontarAObra -= AoMontarAObra;
            GanchosDaParteC.AoMontarAObra += AoMontarAObra;
        }

        static ChaoDeLakewood Chao
        {
            get
            {
                var lw = LakewoodNaCena.Instancia;
                return lw != null ? lw.ChaoNoMapa : null;
            }
        }

        static void AoMontarAObra(int lote, GameObject go, ObraPronta p)
        {
            try
            {
                var f = p?.Plano?.Fazenda;
                if (go == null || f == null || f.EhCeleiro || LakewoodNaCena.NoAntes) return;
                if (f.Numero != 1 && f.Estado != EstadoDaFazenda.Fortificada) return;
                var chao = Chao;
                if (chao == null) return;
                var cadeia = Cadeia(chao);
                if (!cadeia.TryGetValue(f.Numero, out int alvo)) return;
                var doc = Bilhete(chao, f.Numero, alvo);
                if (doc == null) return;
                NaCena.RemoveAll(x => x == null);
                var papel = f.Numero == 1 && NaMesaDaCozinha(p, doc.id, out var naMesa) ? naMesa : NaPortaDaFrente(p, doc.id);
                var mira = PapeisDoLugar.Um(papel, doc, go.transform, null);
                if (mira != null) NaCena.Add(mira);
                if (_logados.Add(f.Numero))
                {
                    var de = Fazenda(chao, f.Numero);
                    var para = alvo > 0 ? Fazenda(chao, alvo) : null;
                    Debug.Log($"[Bilhetes] {(de != null ? de.NomeNaTela : $"Farm {f.Numero}")}: o bilhete \"{doc.id}\" aponta para "
                              + (para != null ? $"a {para.NomeNaTela}." : "Fort Crowley."));
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[Bilhetes] O bilhete da obra do lote {lote} deu erro: {e}");
            }
        }

        // ------------------------------------------------------------------ a cadeia

        static LugarDaParteC Fazenda(ChaoDeLakewood chao, int numero)
        {
            foreach (var l in chao.Lugares)
                if (l.Tipo == TipoDoLugarC.Fazenda && l.Numero == numero) return l;
            return null;
        }

        /// <summary>Onde fica Fort Crowley no mapa (o lugar do mapa com o nome; senão a primeira base militar; senão o ponto do esboço).</summary>
        public static Vector2 FortCrowley(MapaDeLakewood mapa)
        {
            if (mapa != null && mapa.lugares != null)
            {
                foreach (var l in mapa.lugares)
                    if (l != null && l.nome == "Fort Crowley") return l.ponto;
                foreach (var l in mapa.lugares)
                    if (l != null && l.tipo == TipoDeLugarDoMapa.BaseMilitar) return l.ponto;
            }
            return FortCrowleySemOMapa;
        }

        /// <summary>A cadeia dos bilhetes (a Farm N -> a Farm M; 0 = Fort Crowley): a Sullivan e as fortificadas ativas.</summary>
        public static IReadOnlyDictionary<int, int> Cadeia(ChaoDeLakewood chao)
        {
            if (_cadeiaDe == chao) return _aponta;
            _cadeiaDe = chao;
            _aponta.Clear();
            _logados.Clear();   // (11/12/2026, a revisão do C5: o log de cada bilhete sai de novo com a cadeia nova)
            if (chao == null) return _aponta;
            LugarDaParteC sullivan = null;
            var fortes = new List<LugarDaParteC>();
            foreach (var l in chao.Lugares)
            {
                if (!l.Ativo || l.Tipo != TipoDoLugarC.Fazenda || l.Numero <= 0) continue;
                if (l.Numero == 1) sullivan = l;
                else if (l.EstadoDaFazenda == EstadoDaFazenda.Fortificada) fortes.Add(l);
            }
            if (sullivan == null || fortes.Count == 0)
            {
                Debug.LogWarning($"[Bilhetes] Sem a cadeia: {(sullivan == null ? "a Sullivan não está no registro" : "nenhuma fazenda fortificada")}.");
                return _aponta;
            }
            // a última: a fortificada mais perto de Fort Crowley
            var forte = FortCrowley(chao.Mapa);
            LugarDaParteC ultima = null;
            float menor = float.MaxValue;
            foreach (var l in fortes)
            {
                float d = (l.Centro - forte).sqrMagnitude;
                if (d < menor) { menor = d; ultima = l; }
            }
            // da Sullivan, sempre para a mais perto das que faltam; a última fica para o fim
            var faltam = new List<LugarDaParteC>(fortes);
            faltam.Remove(ultima);
            var atual = sullivan;
            while (faltam.Count > 0)
            {
                LugarDaParteC proxima = null;
                float perto = float.MaxValue;
                foreach (var l in faltam)
                {
                    float d = (l.Centro - atual.Centro).sqrMagnitude;
                    if (d < perto) { perto = d; proxima = l; }
                }
                _aponta[atual.Numero] = proxima.Numero;
                faltam.Remove(proxima);
                atual = proxima;
            }
            _aponta[atual.Numero] = ultima.Numero;
            _aponta[ultima.Numero] = 0;
            return _aponta;
        }

        // ------------------------------------------------------------------ o papel

        // a rua da casa da fazenda (a estrada da frente do lote da casa)
        static string EstradaDe(ChaoDeLakewood chao, LugarDaParteC l)
        {
            if (l != null && l.Lotes != null)
                foreach (int i in l.Lotes)
                    if (i >= 0 && i < chao.TodosOsLotes.Count)
                    {
                        var lote = chao.TodosOsLotes[i];
                        if (lote != null && lote.nome != "celeiro" && !string.IsNullOrEmpty(lote.rua)) return lote.rua;
                    }
            return "estrada do condado";
        }

        static string Familia(int numero) =>
            numero >= 1 && numero <= FazendasDaParteC.Quantas ? FazendasDaParteC.Nomes[numero - 1] : "vizinhos";

        /// <summary>O documento do bilhete da Farm N (que aponta para a Farm 'alvo'; 0 = Fort Crowley): novo, do modelo.</summary>
        public static Documento Bilhete(ChaoDeLakewood chao, int numero, int alvo)
        {
            var de = Fazenda(chao, numero);
            if (de == null) return null;
            string idDoModelo = numero == 1 ? "modelo_sullivan" : alvo > 0 ? "modelo_meio" : "modelo_ultimo";
            var modelos = Documento.DoArquivo(Arquivo);
            if (!modelos.TryGetValue(idDoModelo, out var modelo))
            {
                Debug.LogWarning($"[Bilhetes] O modelo \"{idDoModelo}\" não está em Resources/{Arquivo}.txt.");
                return null;
            }
            var para = alvo > 0 ? Fazenda(chao, alvo) : null;
            string fazenda = de.NomeNaTela;
            string familia = para != null ? Familia(alvo) : Familia(numero);
            string estrada = EstradaDe(chao, para ?? de);
            string placa = FazendasDaParteC.Placa(numero, de.Desenho);
            string Trocar(string t) => t == null ? null
                : t.Replace("{fazenda}", fazenda).Replace("{familia}", familia).Replace("{estrada}", estrada).Replace("{placa}", placa);
            var doc = new Documento
            {
                id = $"fazenda_{numero}",
                titulo = Trocar(modelo.titulo),
                cabecalho = Trocar(modelo.cabecalho),
                tipo = Trocar(modelo.tipo),
                carimbo = Trocar(modelo.carimbo),
                letra = modelo.letra,
            };
            foreach (var (texto, aMao) in modelo.linhas) doc.linhas.Add((Trocar(texto), aMao));
            return doc;
        }

        // em cima da mesa da cozinha (a mesa da mobília nova: Mesa4, Mesa6, MesaRedonda; a ilha se não houver mesa), com a
        // caixa da mesa para a mira
        static bool NaMesaDaCozinha(ObraPronta p, string id, out PapeisDoLugar.Papel papel)
        {
            papel = default;
            var moveis = p.Casa != null ? p.Casa.Moveis : null;
            if (moveis == null) return false;
            int melhor = -1, nota = 0;
            for (int i = 0; i < moveis.Count; i++)
            {
                var pm = moveis[i];
                if (pm.comodo != "cozinha" || pm.andar != 0) continue;
                int n = pm.tipo == "Mesa4" || pm.tipo == "Mesa6" || pm.tipo == "MesaRedonda" ? 2 : pm.tipo == "Ilha" ? 1 : 0;
                if (n > nota) { nota = n; melhor = i; }
            }
            if (melhor < 0) return false;
            var m = moveis[melhor];
            float e = MedidasDaMobilia.Escala;
            bool medida = MedidasDaMobilia.Tem(m.tipo);
            Vector3 t = medida ? MedidasDaMobilia.Real(m.tipo) * e : new Vector3(1.2f, 0.76f, 0.8f) * e;
            Vector2 meio = medida ? MedidasDaMobilia.Meio(m.tipo) * e : Vector2.zero;
            float baixo = medida ? MedidasDaMobilia.Baixo(m.tipo) * e : 0f;
            var q = Quaternion.Euler(0f, m.giro, 0f);
            float tampo = baixo + t.y;
            papel = new PapeisDoLugar.Papel
            {
                id = id, forma = Forma.Bilhete,
                lugar = m.centro + q * new Vector3(meio.x + 0.12f, tampo + DocumentosDoHospital.Tamanho(Forma.Bilhete).z / 2f + 0.002f, meio.y - 0.08f),
                giro = Quaternion.Euler(0f, m.giro + 23f, 0f),
                temCaixa = true,
                caixaMeio = m.centro + q * new Vector3(meio.x, baixo + t.y / 2f, meio.y),
                caixaTamanho = t,
                caixaGiro = m.giro,
            };
            return true;
        }

        // na parede da frente, ao lado da porta (do lado da dobradiça), por fora, a 1,45 m do chão da porta
        static PapeisDoLugar.Papel NaPortaDaFrente(ObraPronta p, string id)
        {
            var pl = p.Plano;
            var planta = pl.Casa;
            var m = pl.Medidas ?? Medidas.DoJogo;
            float zFace = (planta != null ? planta.Z0 : -4f) - m.esp / 2f;
            var meio = Vector3.zero;
            bool achou = false;
            if (p.Casa != null)
                foreach (var porta in p.Casa.Portas)
                {
                    if (porta.tipo != PortaDaObra.Tipo.Frente) continue;
                    var fechada = new Vector2(porta.fechada.x, porta.fechada.y);
                    if (fechada.sqrMagnitude < 1e-4f) fechada = Vector2.right;
                    fechada.Normalize();
                    meio = new Vector3(porta.dobradica.x - fechada.x * AoLadoDaPorta, porta.dobradica.y + AlturaNaParede, zFace);
                    achou = true;
                    break;
                }
            if (!achou && planta != null)
            {
                float sx = planta.espelhar ? -1f : 1f;
                meio = new Vector3(sx * planta.xPortaFrente + m.portaFrente * 0.5f + AoLadoDaPorta, Casa.PisoDe(planta) + AlturaNaParede, zFace);
            }
            var fora = Vector3.back;
            int h = 0;
            foreach (char ch in id) h = unchecked(h * 31 + ch);   // (o mesmo em todas as máquinas)
            float torto = ((h & 0xFF) / 255f - 0.5f) * 8f;
            return new PapeisDoLugar.Papel
            {
                id = id, forma = Forma.Bilhete, naParede = true,
                lugar = meio + fora * (DocumentosDoHospital.Tamanho(Forma.Bilhete).z / 2f + 0.002f),
                giro = Quaternion.AngleAxis(torto, fora) * Quaternion.LookRotation(Vector3.up, fora),
            };
        }

        /// <summary>O bilhete mais perto do ponto (no mundo), ou null (o F1, a ação 62).</summary>
        public static PapelNaMira MaisPerto(Vector3 ponto, out float distancia)
        {
            distancia = float.MaxValue;
            PapelNaMira melhor = null;
            foreach (var b in NaCena)
            {
                if (b == null) continue;
                float d = Vector3.Distance(ponto, b.transform.position);
                if (d < distancia) { distancia = d; melhor = b; }
            }
            return melhor;
        }
    }
}
