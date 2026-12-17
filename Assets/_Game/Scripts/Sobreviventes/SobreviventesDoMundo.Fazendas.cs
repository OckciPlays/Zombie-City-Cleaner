using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o C5; o projeto, 13.5) Como as 8 fazendas ficam descobertas: o explorador do
    /// refúgio (o passo 3b do RefugioDoMundo.Descobrir: a fazenda ainda não sabida mais perto do núcleo) e o "descobrir ao
    /// entrar" (no anfitrião, a cada 2 s, com a Parte C ligada: um jogador a menos de 60 m de dentro da caixa de uma fazenda
    /// ainda não sabida). Os dois pelo mesmo Marcar do RefugioDoMundo (a chave "P:Farm N", que vai no save pelo
    /// lugaresDescobertos, e a marca no mapa com o nome). Log "[Lugares] A Fazenda X foi descoberta (entrou / explorador)."
    /// Só as 8 fazendas (a Farm N, Numero > 0): o sítio da West Shore é do registro, mas já existia antes da Parte C.
    /// </summary>
    public partial class SobreviventesDoMundo
    {
        /// <summary>A folga do "descobrir ao entrar" em volta da caixa da fazenda (m) e de quanto em quanto tempo olha (s).</summary>
        public const float FolgaDeDescobrir = 60f, IntervaloDeDescobrir = 2f;

        float _proximaDescobertaDasFazendas;

        /// <summary>A chave do lugar no RefugioDoMundo (a mesma do save): "P:Farm 3".</summary>
        public static string ChaveDaFazenda(LugarDaParteC l) => $"P:{l.Nome}";

        static ChaoDeLakewood ChaoDasFazendas
        {
            get
            {
                var lw = LakewoodNaCena.Instancia;
                return lw != null ? lw.ChaoNoMapa : null;
            }
        }

        /// <summary>
        /// O passo 3b do explorador: a fazenda ativa ainda não sabida mais perto do 'centro' (o núcleo do refúgio, no mundo) fica
        /// descoberta. Devolve o texto do Marcar (o nome dela), ou null se todas já são sabidas.
        /// </summary>
        internal static string FazendaDoExplorador(RefugioDoMundo r, Vector3 centro, out bool marcou)
        {
            marcou = false;
            var chao = ChaoDasFazendas;
            if (r == null || chao == null) return null;
            var aqui = OrigemDeLakewood.NoMapa(new Vector2(centro.x, centro.z));
            LugarDaParteC melhor = null;
            float menor = float.MaxValue;
            foreach (var l in chao.Lugares)
            {
                if (!l.Ativo || l.Tipo != TipoDoLugarC.Fazenda || l.Numero <= 0 || r.Sabe(ChaveDaFazenda(l))) continue;
                float d = (l.Centro - aqui).sqrMagnitude;
                if (d >= menor) continue;
                menor = d;
                melhor = l;
            }
            return melhor != null ? Descobrir(r, chao, melhor, "explorador", out marcou) : null;
        }

        // a marca da fazenda (no meio da caixa dela, no chão) e o log
        static string Descobrir(RefugioDoMundo r, ChaoDeLakewood chao, LugarDaParteC l, string como, out bool marcou)
        {
            var pos = OrigemDeLakewood.NoMundo(new Vector3(l.Centro.x, chao.Altura(l.Centro.x, l.Centro.y), l.Centro.y));
            string texto = r.MarcarDescoberta(ChaveDaFazenda(l), pos, l.NomeNaTela, out marcou);
            Debug.Log($"[Lugares] A {l.NomeNaTela} foi descoberta ({como}).");
            return texto;
        }

        /// <summary>Quantas fazendas ativas o refúgio já sabe e quantas são (o F1).</summary>
        internal static int FazendasSabidas(out int total)
        {
            total = 0;
            var chao = ChaoDasFazendas;
            var r = RefugioDoMundo.Instancia;
            if (chao == null) return 0;
            int n = 0;
            foreach (var l in chao.Lugares)
            {
                if (!l.Ativo || l.Tipo != TipoDoLugarC.Fazenda || l.Numero <= 0) continue;
                total++;
                if (r != null && r.Sabe(ChaveDaFazenda(l))) n++;
            }
            return n;
        }

        // o "descobrir ao entrar": do DescobertaDasFazendas (no objeto deste), a cada quadro; olha a cada 2 s
        internal void DescobrirAoEntrar()
        {
            if (!IsSpawned || !IsServer) return;
            float agora = Time.time;
            if (agora < _proximaDescobertaDasFazendas) return;
            _proximaDescobertaDasFazendas = agora + IntervaloDeDescobrir;
            if (!RegrasDaParteC.Ligada) return;
            var r = RefugioDoMundo.Instancia;
            var chao = ChaoDasFazendas;
            if (r == null || chao == null) return;
            foreach (var l in chao.Lugares)
            {
                if (!l.Ativo || l.Tipo != TipoDoLugarC.Fazenda || l.Numero <= 0 || r.Sabe(ChaveDaFazenda(l))) continue;
                foreach (var j in JogadorRede.Todos)
                {
                    if (j == null) continue;
                    var p = j.transform.position;
                    var noMapa = OrigemDeLakewood.NoMapa(new Vector2(p.x, p.z));
                    if (!l.Dentro(noMapa, FolgaDeDescobrir)) continue;
                    Descobrir(r, chao, l, "entrou", out _);
                    break;
                }
            }
        }

        // depois do SubsystemRegistration (que zera os ganchos): a partida nova põe o DescobertaDasFazendas no objeto deste
        // (uma vez) e zera o relógio
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void OuvirAsFazendas()
        {
            GanchosDaParteC.AoComecarAPartida -= AoComecarAsFazendas;
            GanchosDaParteC.AoComecarAPartida += AoComecarAsFazendas;
        }

        static void AoComecarAsFazendas()
        {
            var s = Instancia;
            if (s == null) return;
            s._proximaDescobertaDasFazendas = 0f;
            if (s.GetComponent<DescobertaDasFazendas>() == null) s.gameObject.AddComponent<DescobertaDasFazendas>().dono = s;
        }
    }

    /// <summary>
    /// (11/12/2026, o C5) O relógio do "descobrir ao entrar" no objeto do <see cref="SobreviventesDoMundo"/>: um componente
    /// comum, sem rede (o SobreviventesDoMundo não tem um gancho no Update para o C5, e o C5 não mexe no Update dele).
    /// </summary>
    sealed class DescobertaDasFazendas : MonoBehaviour
    {
        internal SobreviventesDoMundo dono;

        void Update()
        {
            if (dono == null)
            {
                Destroy(this);
                return;
            }
            dono.DescobrirAoEntrar();
        }
    }
}
