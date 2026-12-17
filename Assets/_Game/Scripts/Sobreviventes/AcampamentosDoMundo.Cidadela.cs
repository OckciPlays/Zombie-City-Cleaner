using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// A cidadela das bases aliadas (11/12/2026, a Parte C, lote 2: o D7a, as etapas 7 e 8; o projeto, 9.1 e 9.4), o lado do
    /// AcampamentosDoMundo:
    ///  - <b>o estilo</b> (<see cref="EstiloDe"/>, puro, nas duas máquinas): Cidadela quando o acampamento é de uma base aliada
    ///    (a North Shore, a serraria) e a Parte C está ligada; senão, o Comum de hoje. A ação 122 do F1 força um ou outro;
    ///  - <b>a serraria desligada</b> (<see cref="SerrariaDesligada"/>): a serraria é o último acampamento e só existe com a
    ///    Parte C ligada (o Quantos não a conta antes);
    ///  - <b>a conferência</b> (<see cref="ConferirACidadela"/>, do Update, nas duas máquinas): a serraria entrando no meio da
    ///    partida (no anfitrião: os estados, o estoque dela e as zonas seguras), a troca de estilo (no anfitrião, as pessoas de
    ///    hoje saem e voltam pelo Povoar no lugar novo; nas duas, o GanchosDoLote2.AoMudarOEstilo), o farol (a fumaça clara da
    ///    fogueira grande) e os fogos da cidadela (tremendo, a luz só de noite, apagados pela chuva como os de hoje).
    /// </summary>
    public partial class AcampamentosDoMundo
    {
        // ------------------------------------------------------------------ o estilo

        // a ação 122 do F1 (só no anfitrião, para a régua): o estilo forçado de um acampamento (zera na partida nova)
        static readonly Dictionary<int, EstiloDoAcampamento> _estilosForcados = new Dictionary<int, EstiloDoAcampamento>();
        // a conta da Parte C ligada, uma vez por quadro (o Quantos e o EstiloDe são lidos nos laços)
        static int _quadroDaParteC = -1;
        static bool _parteCLigada;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarACidadela()
        {
            _estilosForcados.Clear();
            _quadroDaParteC = -1;
            _parteCLigada = false;
            _fogosDaCidadela.Clear();
        }

        // depois do SubsystemRegistration (que zera os ganchos): a partida nova tira os estilos forçados e as contas da conferência
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void OuvirACidadela()
        {
            GanchosDaParteC.AoComecarAPartida -= AoComecarACidadela;
            GanchosDaParteC.AoComecarAPartida += AoComecarACidadela;
        }

        static void AoComecarACidadela()
        {
            _estilosForcados.Clear();
            _quadroDaParteC = -1;
            var a = Instancia;
            if (a == null) return;
            a._quantosVisto = -1;
            a._estilosVistos.Clear();
        }

        static bool ParteCLigada
        {
            get
            {
                if (_quadroDaParteC != Time.frameCount)
                {
                    _quadroDaParteC = Time.frameCount;
                    _parteCLigada = RegrasDaParteC.Ligada;
                }
                return _parteCLigada;
            }
        }

        /// <summary>
        /// Puro, nas duas máquinas: Cidadela quando o acampamento <paramref name="a"/> é de uma base aliada e a Parte C está
        /// ligada (ou o estilo forçado pela ação 122 do F1, no anfitrião).
        /// </summary>
        public static EstiloDoAcampamento EstiloDe(int a)
        {
            if (a < 0) return EstiloDoAcampamento.Comum;
            if (_estilosForcados.Count > 0 && _estilosForcados.TryGetValue(a, out var forcado)) return forcado;
            return ParteCLigada && SobreviventesDoMundo.BaseAliadaDoAcampamento(a) != null ? EstiloDoAcampamento.Cidadela : EstiloDoAcampamento.Comum;
        }

        /// <summary>A serraria é o último acampamento e só existe com a Parte C ligada: o último é dela e a Parte C está desligada.</summary>
        static bool SerrariaDesligada
        {
            get
            {
                var d = Dados;
                if (d == null || d.Acampamentos.Count == 0 || ParteCLigada) return false;
                var l = SobreviventesDoMundo.BaseAliadaDoAcampamento(d.Acampamentos.Count - 1);
                return l != null && l.Nome == LugaresDaParteC.NomeDaSerraria;
            }
        }

        /// <summary>
        /// (A ação 122 do F1, no anfitrião) Força o estilo do acampamento (o outro do de agora); devolve o novo. Só nas bases
        /// aliadas (sem o lugar, a cidadela não tem desenho). A partida nova tira o forçado.
        /// </summary>
        internal static EstiloDoAcampamento ForcarOEstilo(int a)
        {
            var novo = EstiloDe(a) == EstiloDoAcampamento.Cidadela ? EstiloDoAcampamento.Comum : EstiloDoAcampamento.Cidadela;
            _estilosForcados[a] = novo;
            return novo;
        }

        /// <summary>O acampamento tem o estilo forçado pela ação 122.</summary>
        internal static bool EstiloForcado(int a) => _estilosForcados.ContainsKey(a);

        // ------------------------------------------------------------------ a conferência (do Update, nas duas máquinas)

        int _quantosVisto = -1;
        readonly List<int> _estilosVistos = new List<int>();
        float _proximaConferenciaDaCidadela;

        void ConferirACidadela()
        {
            AtualizarOsFogosDaCidadela();
            if (Time.unscaledTime < _proximaConferenciaDaCidadela) return;
            _proximaConferenciaDaCidadela = Time.unscaledTime + 0.5f;
            var d = Dados;
            if (d == null) return;
            int quantos = Quantos;

            // a serraria entrando (ou saindo) no meio da partida: no anfitrião, depois do Comecar
            if (IsServer)
            {
                if (!_comecou) _quantosVisto = -1;
                else if (_quantosVisto < 0) _quantosVisto = quantos;
                else if (quantos != _quantosVisto)
                {
                    int antes = _quantosVisto;
                    _quantosVisto = quantos;
                    if (quantos > antes) EntrouAcampamento(antes, quantos);
                    else
                    {
                        for (int a = quantos; a < _estados.Count; a++)
                            if (_estados[a].grupo != null) Recolher(a, _estados[a]);
                        PorAsZonas();
                        Debug.Log($"[Cidadela] {antes - quantos} acampamento(s) saíram do mundo (a Parte C desligou).");
                    }
                }
            }

            // a troca de estilo e o farol
            var farol = LugaresNaCena.Instancia != null ? LugaresNaCena.Instancia.Farol : null;
            for (int a = 0; a < d.Acampamentos.Count; a++)
            {
                var lugar = SobreviventesDoMundo.BaseAliadaDoAcampamento(a);
                var estilo = a < quantos ? EstiloDe(a) : EstiloDoAcampamento.Comum;
                while (_estilosVistos.Count <= a) _estilosVistos.Add(-1);
                int visto = _estilosVistos[a];
                _estilosVistos[a] = (int)estilo;
                if (visto >= 0 && visto != (int)estilo)
                {
                    if (IsServer && a < _estados.Count && _estados[a].grupo != null) Recolher(a, _estados[a]);
                    Debug.Log($"[Cidadela] {(lugar != null ? lugar.Nome : $"Acampamento {a}")}: o estilo virou {estilo} (as pessoas voltam nos lugares novos).");
                    var ouvintes = GanchosDoLote2.AoMudarOEstilo;
                    if (ouvintes != null)
                    {
                        try { ouvintes(a); }
                        catch (System.Exception e) { Debug.LogWarning($"[Cidadela] O AoMudarOEstilo deu erro: {e.Message}"); }
                    }
                }
                if (farol == null || lugar == null) continue;
                var p = estilo == EstiloDoAcampamento.Cidadela ? Planta(a) : null;
                if (p != null && p.Cidadela != null)
                {
                    if (!farol.Querido(lugar.Indice)) farol.Querer(lugar, p.Mundo(p.Cidadela.FogueiraGrande));
                }
                else if (farol.Querido(lugar.Indice)) farol.Largar(lugar.Indice);
            }
        }

        // no anfitrião: os acampamentos [antes, quantos) entraram (a serraria, quando a campanha passa do ataque)
        void EntrouAcampamento(int antes, int quantos)
        {
            Estados();
            // o estoque deles: as linhas que faltam (o que veio do save fica; o de cada banca pela semente, como no EncherOEstoque)
            var lista = new List<EstoqueDoComerciante>(_estoque.Count + 64);
            foreach (var x in _estoque) lista.Add(x);
            int tinha = lista.Count;
            CompletarOEstoque(lista);
            for (int k = tinha; k < lista.Count; k++) _estoque.Add(lista[k]);
            PorAsZonas();
            for (int a = antes; a < quantos; a++)
            {
                var l = SobreviventesDoMundo.BaseAliadaDoAcampamento(a);
                if (l != null && l.Nome == LugaresDaParteC.NomeDaSerraria) Debug.Log("[Cidadela] A serraria entrou (Parte C ligada).");
                else Debug.Log($"[Cidadela] O acampamento {a} entrou ({Planta(a)?.Lugar.Nome}).");
            }
            Debug.Log($"[Cidadela] {lista.Count - tinha} produtos novos nos estoques; {quantos} acampamentos.");
        }

        // ------------------------------------------------------------------ os fogos da cidadela (nesta máquina)

        /// <summary>Um fogo da cidadela (posto pelo Depois das peças do LugaresNaCena.Cidadela.cs): sai com a peça.</summary>
        internal sealed class FogoDaCidadela
        {
            public GameObject fogo;
            public Light luz;
            public Vector3 pos;
            public float base_;
        }

        static readonly List<FogoDaCidadela> _fogosDaCidadela = new List<FogoDaCidadela>();

        /// <summary>Os fogos da cidadela acesos nesta máquina (com a luz: no máximo 4 por lugar).</summary>
        internal static int FogosDaCidadela => _fogosDaCidadela.Count;

        /// <summary>
        /// (O Depois das peças da cidadela, na thread principal) Põe um fogo em <paramref name="local"/> (no quadro do pai): a
        /// fogueira (com a malha, na <paramref name="escala"/>) ou só as chamas (o barril); a luz de <paramref name="alcance"/> m
        /// (0: sem luz) acende só no escuro. A chuva apaga (o mesmo relógio das fogueiras de hoje).
        /// </summary>
        internal static void PorOFogoDaCidadela(Transform pai, Vector3 local, float escala, float alcance, bool fogueira)
        {
            GameObject fogo;
            if (fogueira) fogo = PorAFogueira(pai, local, escala, alcance);
            else
            {
                var construcoes = ConstrucoesNoMundo.Instancia;
                if (construcoes == null) return;
                fogo = ConstrucoesNoMundo.Fogo(pai, local, construcoes.materialDoFogo, escala, alcance, true, pai.gameObject.layer);
            }
            if (fogo == null) return;
            var luz = fogo.GetComponent<Light>();
            if (luz != null) luz.enabled = RegrasDaParteB.Escuro;
            _fogosDaCidadela.Add(new FogoDaCidadela { fogo = fogo, luz = luz, pos = fogo.transform.position, base_ = fogueira ? 2.6f : 1.6f });
        }

        // a cada quadro: os fogos que saíram com a peça saem da lista; a chuva apaga; a luz só no escuro, tremendo
        void AtualizarOsFogosDaCidadela()
        {
            if (_fogosDaCidadela.Count == 0) return;
            float agora = Time.time;
            bool escuro = RegrasDaParteB.Escuro;
            for (int k = _fogosDaCidadela.Count - 1; k >= 0; k--)
            {
                var f = _fogosDaCidadela[k];
                if (f.fogo == null)
                {
                    _fogosDaCidadela.RemoveAt(k);
                    continue;
                }
                if (f.fogo.activeSelf == _fogueirasApagadas) f.fogo.SetActive(!_fogueirasApagadas);
                if (_fogueirasApagadas || f.luz == null) continue;
                if (f.luz.enabled != escuro) f.luz.enabled = escuro;
                if (escuro) f.luz.intensity = f.base_ + 0.9f * Mathf.PerlinNoise(agora * 3.1f, f.pos.x) + 0.4f * Mathf.Sin(agora * 17f + f.pos.z);
            }
        }
    }
}
