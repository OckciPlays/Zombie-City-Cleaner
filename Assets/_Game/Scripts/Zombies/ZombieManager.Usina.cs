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
    /// (12-13/12/2026, a Parte C, lote 3, onda 2: o F13, o projeto 12.2) A usina tem zumbis com a Parte C ligada (o ramo da usina
    /// do <c>TemZumbisDaOnda2</c>, cujo corpo é do F12: ele chama este <see cref="Tem"/>).
    /// </summary>
    public static class ZumbisDaUsina
    {
        /// <summary>O lugar é a usina ativa, com a Parte C ligada.</summary>
        public static bool Tem(LugarDaParteC l) => l != null && l.Ativo && l.Tipo == TipoDoLugarC.Usina && RegrasDaParteC.Ligada;
    }

    /// <summary>
    /// (12-13/12/2026, a Parte C, lote 3, onda 2: o F13, o projeto 12.2) As 18 vagas da usina, por sala, iguais em todo dia e em todo
    /// reforço, só no estado Apagada (o inicial; no Vazio, nenhuma):
    /// <list type="bullet">
    /// <item>0–9 no salão (os PontosDoSalao do kit): 0–7 Oco, 8 o Brutamonte (atrás do gerador 648, perto da parede de jusante),
    /// 9 um Corredor (só de noite ou com o tempo fechado: o projeto 12.4);</item>
    /// <item>10–12 na oficina, Oco; 13–15 no corredor de inspeção, Oco "Trabalho" (parados, de costas); 16–17 na sala de controle,
    /// no mezanino (a vaga com 5 m de altura: o campo 'acima' novo).</item>
    /// </list>
    /// O ponto no quadro do par: (u - 665, 52 - v), o mesmo do F0 (o centro do par na usina.Mundo(665, 52), o eixo v do par para
    /// montante). Os errantes do reforço (os bits 32+ dos mortos) voltam como Ocos simples no ponto da vaga deles.
    /// </summary>
    public static partial class ZumbisDoLugarC
    {
        /// <summary>As faixas das vagas da usina.</summary>
        public const int PrimeiraDaOficina = 10, PrimeiraDoCorredorDaUsina = 13, PrimeiraDaSala = 16, VagasDaUsina = 18,
                         VagaDoBrutamonteDaUsina = 8, VagaDoCorredorDaUsina = 9;
        /// <summary>O centro do par da usina no quadro do salão (u, v): o F0 (LugarDaParteC.DoRetangulo na usina.Mundo(665, 52)).</summary>
        public const float UDoParDaUsina = 665f, VDoParDaUsina = 52f;

        /// <summary>Um ponto do quadro do salão (u, v) no quadro do par da usina.</summary>
        public static Vector2 NoParDaUsina(float u, float v) => new Vector2(u - UDoParDaUsina, VDoParDaUsina - v);

        static partial void DaUsina(LugarDaParteC l, EstadoDoLugar e, bool noite, int dia, long mortos, List<VagaDoLugar> saida)
        {
            if (l == null || l.Tipo != TipoDoLugarC.Usina || e != EstadoDoLugar.Apagada) return;
            int s = l.Semente;
            for (int v = 0; v < VagasDaUsina; v++)
                saida.Add(VagaDaUsina(s, v));
            // os errantes do reforço: Ocos simples, no ponto da vaga deles
            long errantes = (long)((ulong)mortos >> BitDoErrante);
            if (errantes == 0) return;
            for (int v = 0; v < 32; v++)
            {
                if ((errantes & (1L << v)) == 0) continue;
                var vaga = VagaDaUsina(s, v % VagasDaUsina);
                vaga.vaga = (sbyte)v;
                vaga.tipo = TipoDaVaga.Oco;
                vaga.quando = QuandoDaVaga.Sempre;
                int i = saida.FindIndex(x => x.vaga == v);
                if (i >= 0) saida[i] = vaga;
                else saida.Add(vaga);
            }
        }

        /// <summary>A vaga v da usina (0 a 17), pela semente do lugar.</summary>
        internal static VagaDoLugar VagaDaUsina(int s, int v)
        {
            Vector3 p;   // (no quadro do salão do kit: x = u, y = acima do piso, z = -v)
            OndeDaVaga onde;
            var tipo = TipoDaVaga.Oco;
            if (v < PrimeiraDaOficina)
            {
                p = KitDaUsina.PontosDoSalao[v];
                onde = OndeDaVaga.Salao;
                if (v == VagaDoBrutamonteDaUsina) tipo = TipoDaVaga.Brutamonte;
                else if (v == VagaDoCorredorDaUsina) tipo = TipoDaVaga.Corredor;
            }
            else if (v < PrimeiraDoCorredorDaUsina)
            {
                p = KitDaUsina.PontosDaOficina[v - PrimeiraDaOficina];
                onde = OndeDaVaga.Salao;
            }
            else if (v < PrimeiraDaSala)
            {
                p = KitDaUsina.PontosDoCorredor[v - PrimeiraDoCorredorDaUsina];
                onde = OndeDaVaga.Dentro;
                tipo = TipoDaVaga.Trabalho;
            }
            else
            {
                p = KitDaUsina.PontosDaSala[v - PrimeiraDaSala];
                onde = OndeDaVaga.Sala;
            }
            return new VagaDoLugar
            {
                vaga = (sbyte)v, noPar = NoParDaUsina(p.x, -p.z), giroNoPar = Sorte01(s, v, 3600) * 360f, onde = onde,
                quando = tipo == TipoDaVaga.Corredor ? QuandoDaVaga.NoiteOuTempoFechado : QuandoDaVaga.Sempre, tipo = tipo,
                acima = UsinaDeLakewood.PisoDoSalaoAcimaDoPe + p.y,
            };
        }

        /// <summary>A usina do registro (a primeira do tipo), ou null.</summary>
        public static LugarDaParteC AUsina()
        {
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return null;
            foreach (var l in chao.Lugares)
                if (l != null && l.Tipo == TipoDoLugarC.Usina) return l;
            return null;
        }
    }

    public partial class ZombieManager
    {
        readonly List<VagaDoLugar> _vagasDaUsina = new List<VagaDoLugar>(32);

        // o log da usina que ficou vazia ("tomada") e a que voltou (o reforço), no anfitrião (quem muda o estado)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void OuvirAUsina()
        {
            GanchosDaParteC.AoMudarOEstado -= AoMudarAUsina;
            GanchosDaParteC.AoMudarOEstado += AoMudarAUsina;
        }

        static void AoMudarAUsina(int indice, EstadoDoLugar antes, EstadoDoLugar depois)
        {
            var l = ZumbisDoLugarC.LugarDe(indice);
            if (l == null || l.Tipo != TipoDoLugarC.Usina || antes == depois) return;
            Debug.Log($"[Usina] estado {antes} → {depois}" + (depois == EstadoDoLugar.Vazio ? $" (a usina tomada no dia {CicloDoDia.Dia}; o reforço em {ZumbisDoLugarC.DiasDoReforco} dias)."
                : antes == EstadoDoLugar.Vazio ? " (o reforço: os errantes voltam)." : "."));
        }

        /// <summary>
        /// A ação 215 do F1: as vagas da usina morrem (as de pé caem; as outras, sem corpo); a usina fica Vazio. É a mesma conta da
        /// ação 180 do F10b (o <see cref="LimparOSetor"/> serve a qualquer lugar que vira vazio: o plano, os mortos e o estado inicial).
        /// </summary>
        public string LimparAUsina(LugarDaParteC l)
        {
            if (l == null) return "Sem a usina no registro (o lote 3).";
            string texto = LimparOSetor(l);
            Debug.Log("[Usina] limpar: " + texto);
            return texto;
        }

        /// <summary>A linha do painel do F1: o estado da usina, os vivos e as vagas mortas, e o gerador (null sem a usina).</summary>
        public string LinhaDaUsina()
        {
            if (!IsServer) return null;
            var l = ZumbisDoLugarC.AUsina();
            if (l == null || !l.Ativo) return null;
            int vivos = 0, mortas = 0;
            if (_lugares.TryGetValue(l.Indice, out var r))
            {
                foreach (var v in r.vivos) if (Vale(v)) vivos++;
                for (int k = 0; k < ZumbisDoLugarC.VagasDaUsina; k++) if (Morta(r, k)) mortas++;
            }
            string gerador = SobreviventesDoMundo.GeradorLigado ? $"rodando ({SobreviventesDoMundo.GeradorFalta:0} s)" : "parado";
            return $"Usina: {SobreviventesDoMundo.EstadoDe(l.Indice)}, {vivos} de pé, {mortas}/{ZumbisDoLugarC.VagasDaUsina} vagas mortas; o gerador {gerador}";
        }

        /// <summary>A ação 214 do F1: as 18 vagas da usina (o ponto, a sala, exposto ao meio-dia ou não, o NavMesh, viva ou morta), no log.</summary>
        public string VagasDaUsinaNoLog(LugarDaParteC l)
        {
            if (!IsServer) return "Só no anfitrião.";
            if (l == null) return "Sem a usina no registro (o lote 3).";
            var dados = ChaoDosZumbis.Atual;
            if (dados == null) return "Sem o chão dos zumbis.";
            var r = RegistroDoLugar(l.Indice);
            // (o plano do estado inicial, mesmo com a usina vazia: para ver os pontos)
            ZumbisDoLugarC.De(l, EstadoDoLugar.Apagada, !EDia, CicloDoDia.Dia, r.mortos, _vagasDaUsina);
            var sb = new StringBuilder();
            int expostas = 0, mortas = 0, dePe = 0, semNavMesh = 0;
            foreach (var vaga in _vagasDaUsina)
            {
                var p = PontoDaVaga(l, vaga, dados);
                bool exposto = Exposto(p, AmbienteDoDia.MeioDia);
                bool temNavMesh = NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - p.y) < 1.5f;
                bool morta = Morta(r, vaga.vaga), posta = Posta(r, vaga.vaga);
                if (exposto) expostas++;
                if (!temNavMesh) semNavMesh++;
                if (morta) mortas++;
                if (posta) dePe++;
                float u = vaga.noPar.x + ZumbisDoLugarC.UDoParDaUsina, v = ZumbisDoLugarC.VDoParDaUsina - vaga.noPar.y;
                sb.Append($"\n  {vaga.vaga}: {vaga.tipo} ({vaga.onde}{(vaga.quando == QuandoDaVaga.NoiteOuTempoFechado ? ", só de noite" : "")}), u {u:0.0} v {v:0.0}"
                    + $"{(vaga.acima > 1f ? $" a +{vaga.acima:0.0} m" : "")}, o mundo ({p.x:0.0}; {p.y:0.0}; {p.z:0.0}) {(exposto ? "EXPOSTO" : "na sombra")}"
                    + $"{(temNavMesh ? "" : ", sem NavMesh agora")}, "
                    + (morta ? "morta" : posta ? "de pé" : IndiceDoGuardado(r, vaga.vaga) >= 0 ? "guardada" : "viva (fora)"));
            }
            string cabeca = $"{l.NomeNaTela} ({SobreviventesDoMundo.EstadoDe(l.Indice)}): {_vagasDaUsina.Count} vagas; {mortas} mortas, {dePe} de pé, "
                + $"{expostas} expostas ao meio-dia, {semNavMesh} sem NavMesh agora; agora é {(EDia ? "dia" : "noite")}, o reforço "
                + (r.diaDoReforco >= 0 ? $"no dia {r.diaDoReforco}" : "não marcado");
            Debug.Log("[Usina] " + cabeca + ":" + sb);
            return cabeca + ". O resto no log.";
        }
    }
}
