using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// (13/12/2026, a Parte C, lote 3, onda 2: o F12, o projeto 11.4) As vagas da arena da pedreira: 0 o chefe (o Alongado,
    /// acorrentado na estaca), 1–6 os presos da jaula 1 (amarrados, sob o teto: de dia também), 7–12 a reserva (só no evento,
    /// com os 6 mortos). Com a pedreira Conquistado, só o chefe (acorrentado, sem evento; morto não volta).
    /// </summary>
    public static partial class ZumbisDoLugarC
    {
        /// <summary>As vagas dos presos da arena (os bits 1 a 12 dos mortos).</summary>
        public const long PresosDaArena = 0x1FFEL;

        static partial void DaArena(LugarDaParteC l, EstadoDoLugar e, bool noite, int dia, long mortos, List<VagaDoLugar> saida)
        {
            if (l == null || !RegrasDaParteC.Ligada) return;
            bool hostil = e == EstadoDoLugar.Hostil;
            if (!hostil && e != EstadoDoLugar.Conquistado) return;
            var estaca = KitDaPedreira.Arena.Centro;
            saida.Add(new VagaDoLugar
            {
                vaga = 0, noPar = estaca + new Vector2(DesenhoDaArena.ChefeLongeDaEstaca, 0f), giroNoPar = Sorte01(l.Semente, dia, 4242) * 360f,
                modo = Zumbi.Acorrentado, onde = OndeDaVaga.Fosso, quando = QuandoDaVaga.Sempre, tipo = TipoDaVaga.Chefe, chefe = QualChefe.Alongado,
            });
            if (!hostil) return;   // (conquistado: só o chefe)
            var presos = DesenhoDaArena.PresosNoPar();
            for (int i = 0; i < presos.Count; i++)
                Por(saida, (sbyte)(1 + i), presos[i].ponto, presos[i].giro, OndeDaVaga.Jaula, QuandoDaVaga.Sempre, TipoComum(l.Semente, dia, 1 + i), Zumbi.Amarrado);
            // a reserva: só no evento (a chamada e a luta), com os 6 da jaula mortos
            var fase = SobreviventesDoMundo.Lote3.Fase;
            if ((fase == FaseDaArena.Chamando || fase == FaseDaArena.Luta) && (mortos & 0x7EL) == 0x7EL)
                for (int i = 0; i < presos.Count; i++)
                    Por(saida, (sbyte)(7 + i), presos[i].ponto, presos[i].giro, OndeDaVaga.Jaula, QuandoDaVaga.Sempre, TipoComum(l.Semente, dia, 7 + i), Zumbi.Amarrado);
        }
    }

    public partial class ZombieManager
    {
        // o dia em que os presos da arena voltaram pela última vez (ao meio-dia); int.MinValue: ainda não contado nesta partida
        static int _diaDosPresosDaArena = int.MinValue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAArena() => _diaDosPresosDaArena = int.MinValue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void InscreverAArena()
        {
            GanchosDaParteC.AoComecarAPartida -= ZerarAArena;
            GanchosDaParteC.AoComecarAPartida += ZerarAArena;
        }

        // um corpo só (o F12): a pedreira (Hostil; ou Conquistado com o chefe vivo) e o ramo da usina (o F13)
        static partial void TemZumbisDaOnda2(LugarDaParteC l, ref bool tem)
        {
            if (l == null || !l.Ativo || !RegrasDaParteC.Ligada) return;
            if (l.Tipo == TipoDoLugarC.Pedreira)
            {
                var e = SobreviventesDoMundo.EstadoDe(l.Indice);
                if (e == EstadoDoLugar.Hostil) tem = true;
                else if (e == EstadoDoLugar.Conquistado) tem = !ChefeDaArenaMorto(l);
            }
            else if (l.Tipo == TipoDoLugarC.Usina)
                tem = ZumbisDaUsina.Tem(l);   // (o F13: ZombieManager.Usina.cs)
        }

        static bool ChefeDaArenaMorto(LugarDaParteC l)
        {
            var m = Instancia;
            return m != null && m._lugares.TryGetValue(l.Indice, out var r) && Morta(r, 0);
        }

        // a cada ciclo (mesmo sem a âncora): o chefe volta no dia marcado (3 dias depois da morte) e os presos voltam ao meio-dia,
        // enquanto a pedreira for Hostil (o clã repõe a jaula); o estado da pedreira não muda por zumbi (é o da conquista)
        partial void ReforcoDaArena(LugarDaParteC l, ZumbisDoLugar r, SobreviventesDoMundo sdm)
        {
            if (l == null || r == null || SobreviventesDoMundo.EstadoDe(l.Indice) != EstadoDoLugar.Hostil) return;
            int dia = CicloDoDia.Dia;
            if (Morta(r, 0) && r.diaDoReforco >= 0 && dia >= r.diaDoReforco)
            {
                r.mortos &= ~1L;
                r.diaDoReforco = -1;
                r.povoado = false;
                Debug.Log($"[Arena] o chefe da arena voltou para a estaca (o dia {dia}).");
            }
            float hora = CicloDoDia.Hora;
            if (_diaDosPresosDaArena == int.MinValue) _diaDosPresosDaArena = hora >= 12f ? dia : dia - 1;   // (o save do meio da tarde não devolve na hora)
            if (hora >= 12f && dia != _diaDosPresosDaArena && SobreviventesDoMundo.Lote3.Fase == FaseDaArena.Calma)
            {
                _diaDosPresosDaArena = dia;
                if ((r.mortos & ZumbisDoLugarC.PresosDaArena) != 0)
                {
                    int voltam = 0;
                    for (int v = 1; v <= 12; v++) if (Morta(r, v)) voltam++;
                    r.mortos &= ~ZumbisDoLugarC.PresosDaArena;
                    r.povoado = false;
                    Debug.Log($"[Arena] o clã repôs a jaula: {voltam} preso(s) de volta (o meio-dia do dia {dia}).");
                }
            }
        }

        // a morte de uma vaga da arena: a do chefe marca o troféu (a cabeça só na primeira) e, com a pedreira Hostil, a volta em 3 dias
        partial void MorreuNaArena(LugarDaParteC l, ZumbisDoLugar r, int v)
        {
            if (l == null || r == null || v != 0) return;
            bool primeira = !ArenaDaPedreira.TrofeuDaArena;
            ArenaDaPedreira.TrofeuDaArena = true;
            bool hostil = SobreviventesDoMundo.EstadoDe(l.Indice) == EstadoDoLugar.Hostil;
            if (hostil) r.diaDoReforco = CicloDoDia.Dia + RegrasDoLote3.DiasDoChefeDaArena;
            Debug.Log($"[Arena] o chefe da arena morreu{(primeira ? " (a primeira vez: a cabeça-troféu)" : "")}; "
                + (hostil ? $"volta no dia {r.diaDoReforco}." : "a pedreira não é mais do clã: não volta."));
        }

        // o zumbi que acabou de nascer na vaga: o chefe (a vaga 0) com a cabeça-troféu só na primeira morte e a estaca dele
        partial void TrofeuDoLugar(LugarDaParteC l, VagaDoLugar vaga, Zumbi z)
        {
            if (l == null || z == null || l.Tipo != TipoDoLugarC.Pedreira || vaga.vaga != 0) return;
            z.SemTrofeu = ArenaDaPedreira.TrofeuDaArena;
            var estaca = DesenhoDaArena.EstacaNoMundo(l);
            z.ZerarACorrenteDaVaga(new Vector3(estaca.x, z.transform.position.y, estaca.z));
        }

        // ------------------------------------------------------------------ o evento e o F1 (o PedreiraDoMundo.Arena pergunta; no anfitrião)

        /// <summary>O chefe da arena vivo na cena (a vaga 0 da pedreira); null sem ele.</summary>
        internal Zumbi ChefeDaArena(int indice)
        {
            if (!_lugares.TryGetValue(indice, out var r)) return null;
            foreach (var v in r.vivos)
                if (Vale(v) && v.z.VagaNoLugar == 0 && !v.z.Morto) return v.z;
            return null;
        }

        /// <summary>O chefe da arena está morto (o bit 0 dos mortos da pedreira).</summary>
        internal bool ChefeDaArenaMorto(int indice) => _lugares.TryGetValue(indice, out var r) && Morta(r, 0);

        /// <summary>Os presos da arena vivos na cena (as vagas 1 a 12), na lista dada (limpa antes).</summary>
        internal void PresosDaArena(int indice, List<Zumbi> saida)
        {
            saida.Clear();
            if (!_lugares.TryGetValue(indice, out var r)) return;
            foreach (var v in r.vivos)
                if (Vale(v) && v.z.VagaNoLugar >= 1 && v.z.VagaNoLugar <= 12 && !v.z.Morto) saida.Add(v.z);
        }

        /// <summary>Quantos Ocos vivos (não presos) há a até 'raio' m do ponto.</summary>
        internal int OcosPerto(Vector3 ponto, float raio)
        {
            int n = 0;
            float r2 = raio * raio;
            foreach (var z in _ativos)
                if (z != null && !z.Morto && !z.Preso && (z.transform.position - ponto).sqrMagnitude <= r2) n++;
            return n;
        }

        /// <summary>F1 (a ação 205): quantos zumbis vivos a até 'raio' m (no plano) do ponto, e quantos deles acima da altura dada.</summary>
        internal void ContarNoFosso(Vector3 centro, float raio, float acimaDe, out int total, out int acima)
        {
            total = acima = 0;
            float r2 = raio * raio;
            foreach (var z in _ativos)
            {
                if (z == null || z.Morto) continue;
                var d = z.transform.position - centro;
                if (d.x * d.x + d.z * d.z > r2) continue;
                total++;
                if (z.transform.position.y > acimaDe) acima++;
            }
        }

        /// <summary>F1 (a ação 203): mata o chefe da arena (o troféu pela regra).</summary>
        internal string MatarOChefeDaArena(int indice)
        {
            if (!IsServer) return "Só no anfitrião.";
            var z = ChefeDaArena(indice);
            if (z == null) return ChefeDaArenaMorto(indice) ? "O chefe da arena já está morto." : "O chefe da arena não está na cena (longe? a âncora?).";
            z.TirarVidaDoChefe(1f, null);
            return "O chefe da arena morreu (ação 203).";
        }

        /// <summary>F1 (a ação 202) e o evento: a corrente do chefe da arena arrebenta.</summary>
        internal string ArrebentarACorrenteDaArena(int indice, string porque)
        {
            if (!IsServer) return "Só no anfitrião.";
            var z = ChefeDaArena(indice);
            if (z == null) return "O chefe da arena não está na cena.";
            if (!z.Preso || z.ModoPreso != Zumbi.Acorrentado) return "O chefe da arena já está solto.";
            z.ArrebentarACorrente(porque);
            return $"A corrente arrebentou ({porque}).";
        }

        /// <summary>F1 (a ação 205): 'n' Ocos no fundo do fosso, em volta do ponto (pela horda de sempre, sem alvo: vão ver o meio).</summary>
        internal int OcosNoFosso(Vector3 ponto, int n)
        {
            if (!IsServer) return 0;
            if (!NavMesh.SamplePosition(ponto, out var hit, 4f, NavMesh.AllAreas)) return 0;
            return CriarHordaPeloBarulho(hit.position, hit.position, null, n, 5f);
        }
    }

    public partial class Zumbi
    {
        // (o F12) o chefe da arena acabou de nascer na vaga 0: a estaca dele e a corrente inteira (o pool zera no ZerarDoLugar)
        internal void ZerarACorrenteDaVaga(Vector3 estaca)
        {
            ZerarACorrente();
            EstacaDoAcorrentado = estaca;
            TemEstaca = true;
        }
    }
}
