using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 1: o C2c, o projeto 9.3) Uma peça de um lugar da Parte C que fica FORA dos lotes (o poste do
    /// espantalho, a cerca grande do pasto da leiteira, as peças do lugar de teste). O modelo é feito em outra thread pelo
    /// <see cref="Fazer"/> (puro: a malha e as caixas de colisão no quadro da peça, o chão em y = 0 e a frente em -z, como o kit
    /// da fazenda) e entra na cena pelo <see cref="MontadorDeLugar"/>, uma peça por quadro.
    /// </summary>
    public sealed class PecaDoLugar
    {
        public string Nome;
        /// <summary>No mundo, já com a altura do chão (o pé da peça).</summary>
        public Vector3 Centro;
        /// <summary>O giro em volta do y (graus).</summary>
        public float Giro;
        /// <summary>Monta a menos de RaioDeMontar m da câmera ou de um jogador; sai a mais de RaioDeSair de todos.</summary>
        public float RaioDeMontar = 120f, RaioDeSair = 150f;
        /// <summary>Não monta no Antes (o Dia 0).</summary>
        public bool SoDepois = true;
        /// <summary>Só no Antes (o espantalho de palha): o contrário do SoDepois.</summary>
        public bool SoAntes;
        /// <summary>A semente que vai para o Fazer.</summary>
        public int Semente;
        /// <summary>A malha (vis), as caixas de colisão (o meio, o tamanho e o giro em y, no quadro da peça) e a semente. PURO (Task).</summary>
        public System.Action<MalhaDeObra, List<(Vector3 meio, Vector3 tam, float giro)>, int> Fazer;
        /// <summary>Na thread principal, logo depois de a peça entrar na cena (a área de dentro, um componente).</summary>
        public System.Action<GameObject> Depois;
        /// <summary>A caixa da peça no mundo (a malha e as colisões, mais 1 m), feita ao montar: a do NavMeshDoMundo.Mudou.</summary>
        public Bounds Caixa;
        /// <summary>As caixas que abrem (o baú da guarita do Teste), no quadro da peça: o C2b põe a CaixaNaMira em cada uma.</summary>
        public readonly List<PontoDeCaixa> Caixas = new List<PontoDeCaixa>();
        /// <summary>A peça que, montada, toma o lugar da silhueta de perto (a torre do Teste).</summary>
        public bool TrocaASilhueta;
        /// <summary>
        /// (11/12/2026, a Parte C, lote 2) A regra da peça além da época (null = vale sempre): a cidadela só com o estilo
        /// Cidadela, o casco da pedreira só com a Parte C ligada. Roda a cada 0,25 s por peça, nas duas máquinas: tem de ser
        /// barato e não depender do anfitrião. A peça que deixa de valer sai pelo caminho da época.
        /// </summary>
        public System.Func<bool> Vale;

        /// <summary>O objeto na cena (null: não montada).</summary>
        public GameObject Objeto { get; internal set; }
        public int Triangulos { get; internal set; }
        /// <summary>O Fazer deu erro: não tenta de novo nesta partida.</summary>
        public bool Falhou { get; internal set; }

        internal Mesh Malha;
        internal Task<(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col)> Montando;
        internal bool MontandoNoAntes, MontadaNoAntes, Querida, Tirada;

        /// <summary>A peça vale nesta época.</summary>
        public bool NaEpoca(bool antes) => !(SoDepois && antes) && !(SoAntes && !antes);
    }

    /// <summary>
    /// (11/12/2026, a Parte C, lote 1: o C2c, o projeto 9.3) As peças de um lugar que ficam fora dos lotes, nas duas máquinas
    /// (o que se vê e a colisão; o NavMesh só conta no anfitrião). Do <see cref="LugaresNaCena"/>, que chama:
    ///  - <see cref="Revisar"/> a cada 0,25 s: a peça a menos de <see cref="PecaDoLugar.RaioDeMontar"/> da câmera ou de um jogador
    ///    começa o Fazer numa Task; a mais de <see cref="PecaDoLugar.RaioDeSair"/> de todos, sai (a malha destruída);
    ///  - <see cref="Receber"/> a cada quadro: no máximo UMA peça pronta entra na cena por quadro (o ParaMesh, o objeto e as
    ///    caixas de colisão, sempre BoxCollider: um MeshCollider cozinharia na thread principal), com o relógio; a peça que
    ///    passar de 3 ms vai para o log (o conserto é dividir a peça no kit);
    ///  - o NavMesh: um <see cref="NavMeshDoMundo.Mudou"/> só, depois da última peça querida do lugar (a caixa que junta todas),
    ///    e um só quando saem.
    /// A época: a peça SoDepois não monta no Antes, a SoAntes só no Antes; a época mudou, a peça sai e monta de novo.
    /// </summary>
    public sealed class MontadorDeLugar
    {
        /// <summary>O teto de uma peça por quadro (ms).</summary>
        public const float TetoMs = 3f;

        public readonly LugarDaParteC Lugar;
        public readonly List<PecaDoLugar> Pecas = new List<PecaDoLugar>();

        // a caixa que junta as peças que entraram (ou saíram) desde o último Mudou
        Bounds _entrou, _saiu;
        bool _temEntrou, _temSaiu;
        int _entraramDesdeOMudou;

        public MontadorDeLugar(LugarDaParteC lugar) => Lugar = lugar;

        /// <summary>O nome no log ("Farm 1", "Teste").</summary>
        public string NomeDoLog => Lugar != null ? Lugar.Nome : "?";

        /// <summary>Quantas peças estão na cena.</summary>
        public int Montadas
        {
            get
            {
                int n = 0;
                foreach (var p in Pecas) if (p.Objeto != null) n++;
                return n;
            }
        }

        /// <summary>Uma peça nova na lista (ela monta quando alguém chegar perto).</summary>
        public void Por(PecaDoLugar p)
        {
            if (p != null && p.Fazer != null) Pecas.Add(p);
        }

        /// <summary>A cada 0,25 s: quem quer cada peça (os centros no mundo: a câmera e os jogadores).</summary>
        public void Revisar(List<Vector3> centros, bool antes, LugaresNaCena dono)
        {
            foreach (var p in Pecas)
            {
                if (p.Falhou || p.Tirada) continue;
                float d2 = float.MaxValue;
                foreach (var c in centros)
                {
                    float dx = c.x - p.Centro.x, dz = c.z - p.Centro.z;
                    d2 = Mathf.Min(d2, dx * dx + dz * dz);
                }
                bool epoca = p.NaEpoca(antes) && (p.Vale == null || p.Vale());   // (11/12/2026, a Parte C, lote 2: o Vale)
                if (p.Objeto != null && (!epoca || p.MontadaNoAntes != antes || d2 > p.RaioDeSair * p.RaioDeSair))
                    Tirar(p, dono);
                p.Querida = epoca && (d2 < p.RaioDeMontar * p.RaioDeMontar || (p.Objeto != null && d2 <= p.RaioDeSair * p.RaioDeSair));
                if (p.Querida && p.Objeto == null && p.Montando == null)
                {
                    var fazer = p.Fazer;
                    int semente = p.Semente;
                    p.MontandoNoAntes = antes;
                    p.Montando = Task.Run(() =>
                    {
                        var vis = MalhaDeObra.Emprestar(TamanhoDaMalha.Pequena);
                        var col = new List<(Vector3 meio, Vector3 tam, float giro)>();
                        fazer(vis, col, semente);
                        return (vis, col);
                    });
                }
            }
            MudarAoSair();
            // (11/12/2026, a revisão do C2) as que entraram esperavam outra peça querida que deixou de ser querida (alguém se
            // afastou no meio): o Mudou delas não fica para depois
            if (_temEntrou && !AlgumaPorEntrar())
            {
                NavMeshDoMundo.Mudou(_entrou);
                _temEntrou = false;
                _entraramDesdeOMudou = 0;
            }
        }

        /// <summary>
        /// A cada quadro: a peça pronta entra na cena (no máximo uma: devolve true se entrou uma, e o quadro foi usado). As que
        /// ficaram fora de hora (a época mudou, ninguém quer mais, a peça saiu da lista) voltam para o estoque.
        /// </summary>
        public bool Receber(Transform pai, Material material, bool antes, LugaresNaCena dono, bool quadroLivre)
        {
            foreach (var p in Pecas)
            {
                if (p.Montando == null || !p.Montando.IsCompleted) continue;
                var t = p.Montando;
                if (t.IsFaulted)
                {
                    p.Montando = null;
                    p.Falhou = true;
                    Debug.LogWarning($"[Montador] {NomeDoLog}: a peça {p.Nome} não montou: {t.Exception?.GetBaseException().Message}");
                    continue;
                }
                var (vis, col) = t.Result;
                if (p.Tirada || !p.Querida || p.MontandoNoAntes != antes || p.Objeto != null)
                {
                    p.Montando = null;
                    MalhaDeObra.Devolver(vis);
                    continue;
                }
                if (!quadroLivre) continue;   // (espera o próximo quadro: uma peça por quadro, de todos os lugares)
                p.Montando = null;
                Entrar(p, vis, col, pai, material, antes, dono);
                return true;
            }
            return false;
        }

        void Entrar(PecaDoLugar p, MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Transform pai, Material material, bool antes, LugaresNaCena dono)
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            p.Triangulos = vis.Triangulos;
            var malha = vis.ParaMesh($"{NomeDoLog}: {p.Nome}");
            MalhaDeObra.Devolver(vis);
            var go = new GameObject($"{NomeDoLog}: {p.Nome}");
            go.transform.SetParent(pai, false);
            go.transform.SetPositionAndRotation(p.Centro, Quaternion.Euler(0f, p.Giro, 0f));
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            var caixa = r.bounds;
            foreach (var (meio, tam, giro) in col)
            {
                var b = new GameObject("Colisão");
                b.transform.SetParent(go.transform, false);
                b.transform.SetLocalPositionAndRotation(meio, Quaternion.Euler(0f, giro, 0f));
                b.AddComponent<BoxCollider>().size = tam;
                caixa.Encapsulate(new Bounds(go.transform.TransformPoint(meio), Vector3.one * tam.magnitude));
            }
            caixa.Expand(2f);
            p.Caixa = caixa;
            p.Malha = malha;
            p.Objeto = go;
            p.MontadaNoAntes = antes;
            // o que a peça faz depois (a área de dentro) e quem ouve (as caixas que abrem, a silhueta): cada um com o seu erro
            if (p.Depois != null)
            {
                try { p.Depois(go); }
                catch (System.Exception e) { Debug.LogWarning($"[Montador] {NomeDoLog}: o Depois da peça {p.Nome} falhou: {e.Message}"); }
            }
            dono.AoEntrarAPeca(this, p);
            float ms = (float)relogio.Elapsed.TotalMilliseconds;
            dono.MedirAPeca(ms);
            float coleta = NavMeshDoMundo.Instancia != null ? NavMeshDoMundo.Instancia.MaiorColetaMs : 0f;
            Debug.Log($"[Montador] {NomeDoLog}: a peça {p.Nome} montou em {ms:0.00} ms ({p.Triangulos} triângulos); a coleta do NavMesh {coleta:0.0} ms.");
            if (ms > TetoMs)
                Debug.LogWarning($"[Montador] {NomeDoLog}: a peça {p.Nome} passou de {TetoMs:0} ms ({ms:0.00} ms): dividir a peça no kit.");
            // o NavMesh: só uma vez, depois da última peça querida do lugar (as que têm colisão)
            if (col.Count > 0)
            {
                if (_temEntrou) _entrou.Encapsulate(caixa);
                else { _entrou = caixa; _temEntrou = true; }
                _entraramDesdeOMudou++;
            }
            if (_temEntrou && !AlgumaPorEntrar())
            {
                NavMeshDoMundo.Mudou(_entrou);
                Debug.Log($"[Montador] {NomeDoLog}: o NavMesh refeito uma vez, em volta de {_entraramDesdeOMudou} peça(s) (a caixa de {_entrou.size.x:0} × {_entrou.size.z:0} m).");
                _temEntrou = false;
                _entraramDesdeOMudou = 0;
            }
        }

        // alguma peça querida ainda não entrou (montando, ou esperando o quadro)
        bool AlgumaPorEntrar()
        {
            foreach (var p in Pecas)
                if (p.Querida && !p.Falhou && !p.Tirada && p.Objeto == null) return true;
            return false;
        }

        /// <summary>A peça sai da cena (a malha destruída); a caixa dela vai para o Mudou de quando saem.</summary>
        public void Tirar(PecaDoLugar p, LugaresNaCena dono)
        {
            if (p.Objeto == null && p.Malha == null) return;
            if (p.Objeto != null)
            {
                dono.AoSairAPeca(this, p);
                Object.Destroy(p.Objeto);
                if (_temSaiu) _saiu.Encapsulate(p.Caixa);
                else { _saiu = p.Caixa; _temSaiu = true; }
                Debug.Log($"[Montador] {NomeDoLog}: a peça {p.Nome} saiu.");
            }
            if (p.Malha != null) Object.Destroy(p.Malha);
            p.Objeto = null;
            p.Malha = null;
        }

        // um Mudou só para as que saíram juntas
        void MudarAoSair()
        {
            if (!_temSaiu) return;
            NavMeshDoMundo.Mudou(_saiu);
            _temSaiu = false;
        }

        /// <summary>Todas as peças saem da cena e da lista (o que ainda estiver montando vai para o estoque quando chegar).</summary>
        public void Esvaziar(LugaresNaCena dono)
        {
            foreach (var p in Pecas)
            {
                p.Tirada = true;
                Tirar(p, dono);
                if (p.Montando != null && p.Montando.IsCompleted && !p.Montando.IsFaulted) MalhaDeObra.Devolver(p.Montando.Result.vis);
                // (a que ainda está montando: a Task termina sozinha e a malha dela fica para o coletor)
            }
            Pecas.Clear();
            MudarAoSair();
            _temEntrou = false;
            _entraramDesdeOMudou = 0;
        }

        /// <summary>Todas as peças saem da cena, mas ficam na lista (o começo de uma partida: montam de novo perto de alguém).</summary>
        public void TirarDaCena(LugaresNaCena dono)
        {
            foreach (var p in Pecas)
            {
                Tirar(p, dono);
                p.Querida = false;
                p.Falhou = false;
            }
            MudarAoSair();
            _temEntrou = false;
            _entraramDesdeOMudou = 0;
        }
    }
}
