using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10b, o projeto 8.1 e 8.6) As vagas dos 5 setores do Fort Crowley (a mãe, Numero 0, não
    /// tem), pela semente do setor, iguais em todo dia e em todo reforço. Por setor, 30 vagas (no S5, 18: 0–15, 24 e 25):
    /// <list type="bullet">
    /// <item>0–19 Oco (35% soldados, pela semente da vaga); 20–23 Oco "Trabalho" (50% soldados; de noite, no S1 e no S2, dentro:
    /// ao lado das macas das barracas médicas e dos beliches dos barracões, o LugaresNaCena.PontosDeTrabalho do F10a);</item>
    /// <item>24–27 Corredor, só no plano da noite (NoiteOuTempoFechado); 28 o Brutamonte; 29 o chefe do heliponto (o Blindado, só no
    /// S4: de dia no galpão, de noite no pátio do heliponto).</item>
    /// </list>
    /// Cada vaga tem dois pontos: o da noite (o pátio: uma grade de 12 m) e o do dia (os abrigos: a grade de 2,5 m dentro do abrigo de
    /// cada casco), das duas listas puras do F10a (LugaresNaCena.PontosDoSetor(n, noite)); o parâmetro 'noite' escolhe a lista. No S5,
    /// os pontos a menos de 25 m da borda da base provisória saem. Os errantes do reforço (os bits 32+ dos mortos) voltam como Ocos
    /// simples, sem farda, no ponto da vaga deles. Fora do Hostil, nenhuma vaga.
    /// </summary>
    public static partial class ZumbisDoLugarC
    {
        /// <summary>As faixas das vagas do forte: o Trabalho, os Corredores, o Brutamonte e o chefe do heliponto.</summary>
        public const int PrimeiraDoTrabalho = 20, PrimeiraDoCorredor = 24, VagaDoBrutamonteDoForte = 28, VagaDoChefeDoForte = 29;
        /// <summary>O setor do chefe do heliponto.</summary>
        public const int SetorDoChefe = 4;
        /// <summary>A grade da noite sem o F10a (m) e a margem dela dentro da caixa do setor.</summary>
        const float GradeDaNoite = 12f, MargemDaGrade = 6f;

        /// <summary>Os pontos de um setor (no quadro do par: o centro do setor na origem, sem giro) e a ordem embaralhada pela semente.</summary>
        internal sealed class PontosDoSetorDoForte
        {
            public readonly List<Vector2> pontos = new List<Vector2>();
            public int[] ordem = new int[0];
            /// <summary>O ponto do chefe (o mais cheio de vizinhos: o galpão de dia, o pátio aberto do heliponto de noite); -1 sem pontos.</summary>
            public int doChefe = -1;
            /// <summary>Os pontos vieram do F10a (senão, a grade da noite).</summary>
            public bool doF10a;
            /// <summary>No S5: quantos saíram por estarem perto da base provisória (-1: a base não foi achada).</summary>
            public int tiradosPelaProvisoria;
        }

        static readonly Dictionary<int, PontosDoSetorDoForte> _pontosDoForte = new Dictionary<int, PontosDoSetorDoForte>();
        static readonly HashSet<int> _pontosLogados = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void EsquecerOsPontosDoForte()
        {
            _pontosDoForte.Clear();
            _pontosLogados.Clear();
            _temAProvisoria = false;
        }

        /// <summary>O setor tem a vaga (o S5: 0–15, 24 e 25; o chefe só no S4).</summary>
        public static bool TemAVagaDoForte(int setor, int v)
        {
            if (v < 0 || v >= RegrasDoLote3.VagasDoSetor) return false;
            if (setor == 5) return v <= 15 || v == 24 || v == 25;
            return v != VagaDoChefeDoForte || setor == SetorDoChefe;
        }

        static TipoDaVaga TipoDoForte(int v) =>
            v < PrimeiraDoTrabalho ? TipoDaVaga.Oco : v < PrimeiraDoCorredor ? TipoDaVaga.Trabalho : v < VagaDoBrutamonteDoForte ? TipoDaVaga.Corredor
            : v == VagaDoBrutamonteDoForte ? TipoDaVaga.Brutamonte : TipoDaVaga.Chefe;

        /// <summary>A vaga do forte é de um soldado (a mesma em todo dia e em todo reforço: só a semente do setor e a vaga).</summary>
        public static bool SoldadoNaVaga(int semente, int v)
        {
            var tipo = TipoDoForte(v);
            float chance = tipo == TipoDaVaga.Oco ? RegrasDoLote3.ChanceDoSoldado : tipo == TipoDaVaga.Trabalho ? RegrasDoLote3.ChanceDoSoldadoNoTrabalho : 0f;
            return chance > 0f && Sorte01(semente, v, 0x50AD0) < chance;
        }

        // o corpo do método parcial do F0 (ZombieManager.Lugares.cs): as vagas do setor agora
        static partial void DoForte(LugarDaParteC l, EstadoDoLugar e, bool noite, int dia, long mortos, List<VagaDoLugar> saida)
        {
            if (l == null || l.Numero < 1 || l.Numero > DesenhoDoLote3.QuantosSetores || e != EstadoDoLugar.Hostil) return;
            int n = l.Numero, s = l.Semente;
            var daVez = PontosDoForte(l, noite);
            var deDentro = noite ? PontosDoForte(l, false) : daVez;
            if (daVez.pontos.Count == 0) return;
            for (int v = 0; v < RegrasDoLote3.VagasDoSetor; v++)
            {
                if (!TemAVagaDoForte(n, v)) continue;
                var tipo = TipoDoForte(v);
                if (tipo == TipoDaVaga.Corredor && !noite) continue;   // (de dia os Corredores não estão no plano: o "CLEAR" de dia é limpar os prédios)
                Vector2 p;
                float giro = Sorte01(s, v, 3600) * 360f;
                OndeDaVaga onde = noite ? OndeDaVaga.Setor : OndeDaVaga.Dentro;
                if (tipo == TipoDaVaga.Chefe && daVez.doChefe >= 0) p = daVez.pontos[daVez.doChefe];
                else if (tipo == TipoDaVaga.Trabalho && noite && (n == 1 || n == 2) && TrabalhoDoF10a(n, v, out var naMaca, out float giroNaMaca))
                {
                    p = naMaca;   // (12/12/2026, o juntar da onda 1: ao lado das macas do S1 e dos beliches do S2, os pontos do F10a)
                    giro = giroNaMaca;
                    onde = OndeDaVaga.Dentro;
                }
                else if (tipo == TipoDaVaga.Trabalho && noite && (n == 1 || n == 2) && deDentro.doF10a && deDentro.pontos.Count > 0)
                {
                    p = Ponto(deDentro, v);   // (sem os pontos do Trabalho do F10a: os de dentro, de noite também)
                    onde = OndeDaVaga.Dentro;
                }
                else p = Ponto(daVez, v);
                saida.Add(new VagaDoLugar
                {
                    vaga = (sbyte)v, noPar = p, giroNoPar = giro, onde = onde,
                    quando = tipo == TipoDaVaga.Corredor ? QuandoDaVaga.NoiteOuTempoFechado : QuandoDaVaga.Sempre, tipo = tipo,
                    chefe = QualChefe.Blindado, soldado = SoldadoNaVaga(s, v),
                });
            }
            // os errantes do reforço: Ocos simples, sem farda, no ponto da vaga deles (de dia, dentro; de noite, no pátio)
            long errantes = (long)((ulong)mortos >> BitDoErrante);
            if (errantes == 0) return;
            for (int v = 0; v < 32; v++)
            {
                if ((errantes & (1L << v)) == 0) continue;
                var vaga = new VagaDoLugar
                {
                    vaga = (sbyte)v, noPar = Ponto(daVez, v), giroNoPar = Sorte01(s, v, 3600) * 360f, onde = noite ? OndeDaVaga.Setor : OndeDaVaga.Dentro,
                    quando = QuandoDaVaga.Sempre, tipo = TipoDaVaga.Oco,
                };
                int i = saida.FindIndex(x => x.vaga == v);
                if (i >= 0) saida[i] = vaga;
                else saida.Add(vaga);
            }
        }

        static Vector2 Ponto(PontosDoSetorDoForte p, int v) => p.pontos[p.ordem[v % p.ordem.Length]];

        // (12/12/2026, o juntar da onda 1) o Trabalho de noite no S1 e no S2: o ponto do F10a ao lado da maca ou do beliche (o
        // LugaresNaCena.PontosDeTrabalho, no mesmo quadro do par, com o giro de quem está ali), um por vaga (20–23) enquanto houver
        static bool TrabalhoDoF10a(int n, int v, out Vector2 p, out float giro)
        {
            p = default;
            giro = 0f;
            try
            {
                var lista = LugaresNaCena.PontosDeTrabalho(n);
                if (lista == null || lista.Count == 0) return false;
                var t = lista[(v - PrimeiraDoTrabalho) % lista.Count];
                p = t.noPar;
                giro = t.giroNoPar;
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Setor] Fort Crowley {n}: os pontos do Trabalho do F10a deram erro ({e.Message}); os de dentro no lugar deles.");
                return false;
            }
        }

        /// <summary>
        /// Os pontos do setor, de noite ou de dia, no quadro do par: os do F10a (LugaresNaCena.PontosDoSetor) e, sem eles, a grade de
        /// 12 m da noite dentro da caixa (o dia cai nos mesmos: a vaga no sol espera, o Povoar a pula). No S5, sem os pontos a menos de
        /// 25 m da borda da base provisória. Guardados quando vêm do F10a (e, no S5, com a base achada).
        /// </summary>
        internal static PontosDoSetorDoForte PontosDoForte(LugarDaParteC l, bool noite)
        {
            int chave = l.Numero * 2 + (noite ? 1 : 0);
            if (_pontosDoForte.TryGetValue(chave, out var guardado)) return guardado;
            var c = new PontosDoSetorDoForte();
            PontosDoF10a(l, noite, c.pontos);
            c.doF10a = c.pontos.Count > 0;
            if (!c.doF10a)
            {
                PontosDoF10a(l, true, c.pontos);   // (de dia sem os do F10a: os da noite, se houver)
                if (c.pontos.Count == 0) GradeDoPatio(l, c.pontos);
            }
            c.tiradosPelaProvisoria = l.Numero == 5 ? TirarOsDaProvisoria(l, c.pontos) : 0;
            // a ordem embaralhada pela semente (cada vaga pega um ponto diferente, enquanto houver)
            var ordem = new int[c.pontos.Count];
            var chaves = new int[c.pontos.Count];
            for (int i = 0; i < ordem.Length; i++)
            {
                ordem[i] = i;
                chaves[i] = Mistura(l.Semente, i, noite ? 0x0D3E : 0x0D3D);
            }
            System.Array.Sort(chaves, ordem);
            c.ordem = ordem;
            c.doChefe = l.Numero == SetorDoChefe ? MaisCheio(c.pontos, noite ? 15f : 6f) : -1;
            bool final = c.doF10a && (l.Numero != 5 || c.tiradosPelaProvisoria >= 0);
            if (final) _pontosDoForte[chave] = c;
            if (_pontosLogados.Add(chave * 2 + (final ? 1 : 0)))
                Debug.Log($"[Setor] {l.NomeNaTela}: {c.pontos.Count} pontos {(noite ? "de noite" : "de dia")} ({(c.doF10a ? "do F10a" : "SEM O F10a: a grade de 12 m da noite")})"
                    + (l.Numero == 5 ? (c.tiradosPelaProvisoria >= 0 ? $", {c.tiradosPelaProvisoria} tirados perto da provisória" : ", a base provisória ainda não achada") : "")
                    + (c.doChefe >= 0 ? $"; o chefe em ({c.pontos[c.doChefe].x:0.0}; {c.pontos[c.doChefe].y:0.0})" : "") + ".");
            return c;
        }

        // os do F10a, no quadro do par (o F10a pode dar o ponto no mapa, no mundo ou já no par: o tamanho do número diz qual)
        static void PontosDoF10a(LugarDaParteC l, bool noite, List<Vector2> saida)
        {
            saida.Clear();
            try
            {
                var lista = LugaresNaCena.PontosDoSetor(l.Numero, noite);
                if (lista == null) return;
                foreach (var p in lista) saida.Add(ParaOPar(l, p));
            }
            catch (System.Exception e)
            {
                saida.Clear();
                Debug.LogWarning($"[Setor] {l.NomeNaTela}: os pontos do F10a deram erro ({e.Message}); a grade da noite no lugar deles.");
            }
        }

        // mapa: ~(8700–9400); mundo: o mapa − (6000; 5000), ~(2700–3400; 3800–4400); o par: até ~70 m do centro do setor
        static Vector2 ParaOPar(LugarDaParteC l, Vector2 p)
        {
            float m = p.magnitude;
            if (m > 8000f) return l.NoPar(p);
            if (m > 500f) return l.NoPar(OrigemDeLakewood.NoMapa(p));
            return p;
        }

        static Vector2 ParaOPar(LugarDaParteC l, Vector3 p) => ParaOPar(l, new Vector2(p.x, p.z));

        // sem o F10a: a grade de 12 m da noite dentro da caixa do setor (a 6 m da borda)
        static void GradeDoPatio(LugarDaParteC l, List<Vector2> saida)
        {
            var meia = l.MeiaCaixa;
            for (float x = -meia.x + MargemDaGrade; x <= meia.x - MargemDaGrade + 0.01f; x += GradeDaNoite)
                for (float y = -meia.y + MargemDaGrade; y <= meia.y - MargemDaGrade + 0.01f; y += GradeDaNoite)
                    saida.Add(new Vector2(x, y));
        }

        // no S5: tira os pontos a menos de 25 m da borda da base provisória (a base militar do mapa mais perto do centro do setor, a
        // até 150 m; o quadrado de 40 m dela, girado pelo portão); -1 sem a base
        static int TirarOsDaProvisoria(LugarDaParteC l, List<Vector2> pontos)
        {
            if (!AProvisoria(l, out var centro, out float giro)) return -1;
            var volta = Quaternion.Inverse(Quaternion.Euler(0f, giro, 0f));
            float meia = PlantaDaBase.Meia, longe = RegrasDoLote3.LongeDaProvisoria;
            int tirados = 0;
            for (int i = pontos.Count - 1; i >= 0; i--)
            {
                var noMapa = l.DoPar(pontos[i]);
                var local = volta * new Vector3(noMapa.x - centro.x, 0f, noMapa.y - centro.y);
                float fx = Mathf.Max(0f, Mathf.Abs(local.x) - meia), fz = Mathf.Max(0f, Mathf.Abs(local.z) - meia);
                bool dentro = Mathf.Abs(local.x) <= meia && Mathf.Abs(local.z) <= meia;
                if (!dentro && fx * fx + fz * fz >= longe * longe) continue;
                pontos.RemoveAt(i);
                tirados++;
            }
            return tirados;
        }

        // a base provisória do S5 (o centro no mapa e o giro do portão), guardada por mundo (o GiroDaBase anda pelas estradas)
        static int _chaveDaProvisoria;
        static bool _temAProvisoria;
        static Vector2 _centroDaProvisoria;
        static float _giroDaProvisoria;

        static bool AProvisoria(LugarDaParteC l, out Vector2 centro, out float giro)
        {
            centro = default;
            giro = 0f;
            var d = MundoDoJogo.Pronto;
            if (d == null || d.BasesMilitares == null) return false;
            int chave = MundoDoJogo.Chave(d);
            if (_temAProvisoria && chave == _chaveDaProvisoria)
            {
                centro = _centroDaProvisoria;
                giro = _giroDaProvisoria;
                return true;
            }
            Lugar achada = null;
            float melhor = 150f * 150f;
            foreach (var b in d.BasesMilitares)
            {
                if (b == null) continue;
                var c = OrigemDeLakewood.NoMapa(b.Centro);
                float d2 = (c - l.Centro).sqrMagnitude;
                if (d2 < melhor)
                {
                    melhor = d2;
                    achada = b;
                    centro = c;
                }
            }
            if (achada == null) return false;
            giro = d.GiroDaBase(achada);
            _chaveDaProvisoria = chave;
            _temAProvisoria = true;
            _centroDaProvisoria = centro;
            _giroDaProvisoria = giro;
            return true;
        }

        // o ponto com mais vizinhos a até 'raio' (o empate: o mais perto do centro do setor)
        static int MaisCheio(List<Vector2> pontos, float raio)
        {
            int melhor = -1, mais = -1;
            float perto = float.MaxValue;
            for (int i = 0; i < pontos.Count; i++)
            {
                int n = 0;
                for (int k = 0; k < pontos.Count; k++)
                    if (k != i && (pontos[k] - pontos[i]).sqrMagnitude <= raio * raio) n++;
                float d = pontos[i].sqrMagnitude;
                if (n > mais || (n == mais && d < perto))
                {
                    mais = n;
                    perto = d;
                    melhor = i;
                }
            }
            return melhor;
        }

        /// <summary>O setor do forte n (1 a 5) no registro, ou null.</summary>
        public static LugarDaParteC SetorDoForte(int n)
        {
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return null;
            foreach (var l in chao.Lugares)
                if (l != null && l.Tipo == TipoDoLugarC.FortCrowley && l.Numero == n) return l;
            return null;
        }

        /// <summary>O setor do forte mais perto do ponto do mapa (o centro), ou null.</summary>
        public static LugarDaParteC SetorMaisPerto(Vector2 noMapa)
        {
            LugarDaParteC melhor = null;
            float d = float.MaxValue;
            for (int n = 1; n <= DesenhoDoLote3.QuantosSetores; n++)
            {
                var l = SetorDoForte(n);
                if (l == null) continue;
                float d2 = (l.Centro - noMapa).sqrMagnitude;
                if (d2 < d)
                {
                    d = d2;
                    melhor = l;
                }
            }
            return melhor;
        }
    }

    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10b) O soldado no Povoar (o gancho da linha do TrofeuDoLugar), o log "[Setor] … LIMPO" e as
    /// ações do F1 do F10b (180–188: MenuDoDesenvolvedor.Lugares.F10b.cs), no anfitrião.
    /// </summary>
    public partial class ZombieManager
    {
        readonly List<VagaDoLugar> _vagasDoF10b = new List<VagaDoLugar>(32), _vagasDoF10bNoite = new List<VagaDoLugar>(32);

        // o Oco da vaga de farda vira soldado logo depois de nascer (ZombieManager.Lugares.cs, no Povoar)
        void SoldadoDaVaga(VagaDoLugar vaga, Zumbi z)
        {
            if (z == null || !vaga.soldado || z.tipo != TipoDeZumbi.Oco) return;
            z.VirarSoldado();
        }

        // o log do setor que ficou vazio (o "CLEAR"; a legenda "Setor limpo." é do F10a, por consulta)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void OuvirOsSetores()
        {
            GanchosDaParteC.AoMudarOEstado -= AoMudarOSetor;
            GanchosDaParteC.AoMudarOEstado += AoMudarOSetor;
        }

        static void AoMudarOSetor(int indice, EstadoDoLugar antes, EstadoDoLugar depois)
        {
            var l = ZumbisDoLugarC.LugarDe(indice);
            if (l == null || l.Tipo != TipoDoLugarC.FortCrowley || l.Numero < 1) return;
            if (depois == EstadoDoLugar.Vazio) Debug.Log($"[Setor] {l.NomeNaTela} LIMPO (o dia {CicloDoDia.Dia}; o reforço em {ZumbisDoLugarC.DiasDoReforco} dias).");
            else if (antes == EstadoDoLugar.Vazio) Debug.Log($"[Setor] {l.NomeNaTela}: {depois} de novo (o reforço).");
        }

        // ------------------------------------------------------------------ o F1 (no anfitrião)

        /// <summary>A linha do painel: o estado de cada setor e os vivos dele, e os soldados de pé.</summary>
        public string LinhaDoForte()
        {
            if (!IsServer) return null;
            var sb = new StringBuilder("Forte:");
            bool algum = false;
            for (int n = 1; n <= DesenhoDoLote3.QuantosSetores; n++)
            {
                var l = ZumbisDoLugarC.SetorDoForte(n);
                if (l == null) continue;
                algum = true;
                int vivos = 0;
                if (_lugares.TryGetValue(l.Indice, out var r))
                    foreach (var v in r.vivos) if (Vale(v)) vivos++;
                var e = SobreviventesDoMundo.EstadoDe(l.Indice);
                sb.Append($" S{n} {(e == EstadoDoLugar.Hostil ? "H" : e == EstadoDoLugar.Vazio ? "V" : e.ToString())}{vivos}");
            }
            if (!algum) return null;
            int soldados = 0;
            foreach (var z in _ativos) if (!z.Morto && z.Soldado) soldados++;
            return sb.Append($"; soldados de pé {soldados}").ToString();
        }

        /// <summary>A ação 180: as vagas do plano do momento morrem (as de pé caem; as outras, sem corpo); o setor fica vazio.</summary>
        public string LimparOSetor(LugarDaParteC l)
        {
            if (!IsServer) return "Só no anfitrião.";
            if (l == null) return "Sem o setor no registro (o lote 3).";
            var sdm = SobreviventesDoMundo.Instancia;
            var estado = SobreviventesDoMundo.EstadoDe(l.Indice);
            if (sdm == null || estado != l.EstadoInicial) return $"{l.NomeNaTela}: {estado} (só o {l.EstadoInicial} tem o que limpar).";
            var r = RegistroDoLugar(l.Indice);
            Plano(l, r, _vagasDoF10b);
            if (_vagasDoF10b.Count == 0) return $"{l.NomeNaTela}: sem vagas agora (a Parte C {RegrasDaParteC.PorQue}).";
            var vivos = new List<Zumbi>();
            foreach (var v in r.vivos) if (Vale(v)) vivos.Add(v.z);
            // 1. as vagas sem ninguém de pé morrem já (sem corpo)
            int semCorpo = 0;
            foreach (var vaga in _vagasDoF10b)
            {
                if (vaga.vaga < 0 || vaga.vaga >= 32 || Morta(r, vaga.vaga)) continue;
                bool dePe = false;
                foreach (var z in vivos) if (z.VagaNoLugar == vaga.vaga) dePe = true;
                if (dePe) continue;
                r.mortos |= 1L << vaga.vaga;
                semCorpo++;
            }
            r.guardados?.RemoveAll(g => Morta(r, g.vaga));
            // 2. os de pé caem (o último deixa o setor vazio, pelo MorreuDoLugar); o Brutamonte e o chefe, que o tiro não derruba de
            // uma vez, saem como mortos
            float agora = Time.time;
            int caidos = 0;
            foreach (var z in vivos)
            {
                if (z.Morto) continue;
                if (z.tipo == TipoDeZumbi.Oco || z.tipo == TipoDeZumbi.Corredor)
                    z.LevarTiro(RegiaoDoCorpo.Tronco, Membro.Nenhum, 1000f, z.transform.position + Vector3.up, -z.transform.forward, false, null, agora);
                if (!z.Morto)
                {
                    MorreuDoLugar(z);
                    Devolver(z);
                }
                caidos++;
            }
            // 3. sem ninguém de pé, o vazio daqui (o mesmo do MorreuDoLugar)
            if (SobreviventesDoMundo.EstadoDe(l.Indice) == l.EstadoInicial)
            {
                Plano(l, r, _vagasDoF10b);
                bool todas = _vagasDoF10b.Count > 0;
                foreach (var vaga in _vagasDoF10b) if (!Morta(r, vaga.vaga)) todas = false;
                if (todas)
                {
                    sdm.MudarOEstado(l.Indice, EstadoDoLugar.Vazio);
                    r.diaDoReforco = CicloDoDia.Dia + ZumbisDoLugarC.DiasDoReforco;
                }
            }
            var depois = SobreviventesDoMundo.EstadoDe(l.Indice);
            return $"{l.NomeNaTela}: {caidos} de pé caíram, {semCorpo} vagas morreram sem corpo; agora {depois}"
                + (r.diaDoReforco >= 0 ? $", o reforço no dia {r.diaDoReforco} (hoje {CicloDoDia.Dia})." : ".");
        }

        /// <summary>A ação 181: o dia do reforço do setor = hoje (ele só vem com o setor vazio, no próximo segundo com alguém a 200 m).</summary>
        public string ReforcoDoSetorHoje(LugarDaParteC l)
        {
            if (!IsServer) return "Só no anfitrião.";
            if (l == null) return "Sem o setor no registro (o lote 3).";
            var r = RegistroDoLugar(l.Indice);
            var estado = SobreviventesDoMundo.EstadoDe(l.Indice);
            r.diaDoReforco = CicloDoDia.Dia;
            return $"{l.NomeNaTela}: o reforço hoje (o dia {CicloDoDia.Dia}); o estado {estado}"
                + (estado == EstadoDoLugar.Vazio ? ": os errantes voltam no próximo ciclo (a âncora pedida, a 200 m)." : ": ele só vem com o setor vazio (a ação 180 antes).");
        }

        /// <summary>A ação 185: os Ocos a até 'raio' m e quantos são soldados (o capacete, o colete, os bits na rede), no log.</summary>
        public string SoldadosPerto(Vector3 pes, float raio)
        {
            if (!IsServer) return "Só no anfitrião.";
            var sb = new StringBuilder();
            int ocos = 0, soldados = 0, semCapacete = 0;
            foreach (var z in _ativos)
            {
                if (z.Morto || z.tipo != TipoDeZumbi.Oco) continue;
                float d = Vector3.Distance(z.transform.position, pes);
                if (d > raio) continue;
                ocos++;
                if (!z.Soldado) continue;
                soldados++;
                if (z.SemCapacete) semCapacete++;
                sb.Append($"\n  o zumbi {z.Id} a {d:0} m ({ZumbisDoLugarC.NomeDoLugar(z.DoLugar)}, a vaga {z.VagaNoLugar}): "
                    + $"{(z.SemCapacete ? "sem o capacete" : "de capacete")}, de colete; os bits na rede {z.EspecialNaRede}");
            }
            float parte = ocos > 0 ? soldados * 100f / ocos : 0f;
            Debug.Log($"[Soldado] {soldados} soldados de {ocos} Ocos a {raio:0} m ({parte:0}%), {semCapacete} sem o capacete:" + sb);
            return $"{soldados} soldados de {ocos} Ocos a {raio:0} m ({parte:0}%), {semCapacete} sem o capacete. O resto no log.";
        }

        /// <summary>A ação 186: um Oco soldado a 8 m, de frente para o jogador (solto: ele vem).</summary>
        public string SoldadoNaFrente(Vector3 pes, Vector3 frente)
        {
            if (!IsServer || !IsSpawned) return "Só no anfitrião.";
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            frente.Normalize();
            Vector3 p = pes + frente * 8f;
            var dados = ChaoDosZumbis.Atual;
            if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) p = hit.position;
            else if (dados != null) p.y = dados.Altura(p.x, p.z);
            var z = Nascer(p, ModeloDoLugar(false, Random.Range(0, 1000)));
            if (z == null) return "Não nasceu (o pool cheio?).";
            z.transform.rotation = Quaternion.LookRotation(-frente);
            z.VirarSoldado();
            if (!z.Soldado) return $"O zumbi {z.Id} nasceu, mas não é um Oco (sem farda).";
            return $"O Oco soldado {z.Id} a 8 m, de frente (capacete e colete). O 1º tiro na cabeça não fere e derruba o capacete; no peito, a metade.";
        }

        /// <summary>A ação 187: a vaga 29 do S4 (o chefe do heliponto) e os chefes do mundo (os que não são de um lugar), no log.</summary>
        public string ChefeDoHeliponto()
        {
            if (!IsServer) return "Só no anfitrião.";
            var l = ZumbisDoLugarC.SetorDoForte(ZumbisDoLugarC.SetorDoChefe);
            string vaga;
            if (l == null) vaga = "sem o S4 no registro";
            else
            {
                var r = RegistroDoLugar(l.Indice);
                int v = ZumbisDoLugarC.VagaDoChefeDoForte;
                Zumbi chefe = null;
                foreach (var x in r.vivos) if (Vale(x) && x.z.VagaNoLugar == v) chefe = x.z;
                Plano(l, r, _vagasDoF10b);
                int i = _vagasDoF10b.FindIndex(x => x.vaga == v);
                string ponto = i >= 0 ? $"o ponto ({_vagasDoF10b[i].noPar.x:0.0}; {_vagasDoF10b[i].noPar.y:0.0}) {(EDia ? "de dia (o galpão)" : "de noite (o pátio do heliponto)")}" : "fora do plano agora";
                vaga = $"{l.NomeNaTela}, a vaga {v} ({SobreviventesDoMundo.EstadoDe(l.Indice)}): "
                    + (chefe != null ? $"de pé (o zumbi {chefe.Id}, {chefe.qualChefe}, a {(chefe.transform.position - CentroNoMundo(l, ChaoDosZumbis.Atual)).magnitude:0} m do centro)"
                        : Morta(r, v) ? $"morta (o reforço no dia {r.diaDoReforco})" : IndiceDoGuardado(r, v) >= 0 ? "guardada (ninguém a 220 m)" : "esperando (a âncora, o NavMesh ou o sol)")
                    + $"; {ponto}";
            }
            int doMundo = 0, doLugar = 0;
            foreach (var z in _ativos)
            {
                if (!z.EhChefe || z.Morto) continue;
                if (z.DoLugar >= 0) doLugar++;
                else doMundo++;
            }
            string texto = $"O chefe do heliponto: {vaga}. Chefes de pé: {doMundo} do mundo, {doLugar} de lugares (os do lugar não contam para o do mundo)"
                + (SemChefesAgora ? "; sem chefes do mundo agora (o Dia 0 ou a fuga)" : "") + ".";
            Debug.Log("[Setor] " + texto);
            return texto;
        }

        /// <summary>A ação 188: as vagas do setor, de dia e de noite (o ponto, exposto ao meio-dia ou não, viva ou morta, de pé), no log.</summary>
        public string VagasDoSetor(LugarDaParteC l)
        {
            if (!IsServer) return "Só no anfitrião.";
            if (l == null) return "Sem o setor no registro (o lote 3).";
            var dados = ChaoDosZumbis.Atual;
            if (dados == null) return "Sem o chão dos zumbis.";
            var r = RegistroDoLugar(l.Indice);
            int dia = CicloDoDia.Dia;
            ZumbisDoLugarC.De(l, EstadoDoLugar.Hostil, false, dia, r.mortos, _vagasDoF10b);
            ZumbisDoLugarC.De(l, EstadoDoLugar.Hostil, true, dia, r.mortos, _vagasDoF10bNoite);
            var sb = new StringBuilder();
            int expostas = 0, mortas = 0, dePe = 0, soldados = 0;
            for (int v = 0; v < 32; v++)
            {
                int iDia = _vagasDoF10b.FindIndex(x => x.vaga == v), iNoite = _vagasDoF10bNoite.FindIndex(x => x.vaga == v);
                if (iDia < 0 && iNoite < 0) continue;
                var vaga = iNoite >= 0 ? _vagasDoF10bNoite[iNoite] : _vagasDoF10b[iDia];
                bool morta = Morta(r, v), posta = Posta(r, v);
                if (morta) mortas++;
                if (posta) dePe++;
                if (vaga.soldado) soldados++;
                sb.Append($"\n  {v}: {vaga.tipo}{(vaga.soldado ? " (soldado)" : "")}, ");
                if (iDia >= 0)
                {
                    var p = PontoNoMundo(l, _vagasDoF10b[iDia].noPar, dados);
                    bool exposto = Exposto(p, AmbienteDoDia.MeioDia);
                    if (exposto) expostas++;
                    var m = l.DoPar(_vagasDoF10b[iDia].noPar);
                    sb.Append($"o dia ({m.x:0.0}; {m.y:0.0}) {(exposto ? "EXPOSTO" : "na sombra")}{(NavMesh.SamplePosition(p, out _, 1.5f, NavMesh.AllAreas) ? "" : ", sem NavMesh agora")}, ");
                }
                else sb.Append("sem o dia, ");
                if (iNoite >= 0)
                {
                    var m = l.DoPar(_vagasDoF10bNoite[iNoite].noPar);
                    sb.Append($"a noite ({m.x:0.0}; {m.y:0.0}), ");
                }
                sb.Append(morta ? "morta" : posta ? "de pé" : IndiceDoGuardado(r, v) >= 0 ? "guardada" : "viva (fora)");
            }
            var pd = ZumbisDoLugarC.PontosDoForte(l, false);
            var pn = ZumbisDoLugarC.PontosDoForte(l, true);
            string cabeca = $"{l.NomeNaTela} ({SobreviventesDoMundo.EstadoDe(l.Indice)}): {_vagasDoF10b.Count} vagas de dia, {_vagasDoF10bNoite.Count} de noite; "
                + $"{soldados} soldados, {mortas} mortas, {dePe} de pé, {expostas} expostas ao meio-dia; os pontos: {pd.pontos.Count} de dia, {pn.pontos.Count} de noite "
                + $"({(pd.doF10a && pn.doF10a ? "do F10a" : "SEM O F10a: a grade")}); agora é {(EDia ? "dia" : "noite")}, o reforço {(r.diaDoReforco >= 0 ? $"no dia {r.diaDoReforco}" : "não marcado")}";
            Debug.Log("[Setor] " + cabeca + ":" + sb);
            return cabeca + ". O resto no log.";
        }
    }
}
