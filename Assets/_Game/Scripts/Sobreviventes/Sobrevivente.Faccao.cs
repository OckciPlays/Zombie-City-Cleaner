using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O lado de um NPC (11/12/2026, a Parte C, lote 2: a etapa 6 do Docs/33, "os NPCs brigam entre si"). Só crescem no fim.
    /// Neutro: ninguém briga com ele por causa do lado (o Capitão, o Gus, as emboscadas, os da estrada, a mata, os rebeldes da
    /// campanha). Nosso: o refúgio, a cidadela amiga, o aliado. Rival: o clã da pedreira (os invasores, os olheiros, os guardas
    /// da pedreira). Militar: as bases de hoje (vale como Neutro entre NPCs; o lote 3 decide o Fort Crowley trocando só a tabela
    /// do <see cref="Sobrevivente.Inimigos"/>).
    /// </summary>
    public enum LadoDoNpc : byte { Neutro, Nosso, Rival, Militar }

    /// <summary>
    /// A facção (11/12/2026, a Parte C, lote 2: o D6a). Tudo aqui é do anfitrião (o grupo, a ficha e o acampamento só existem
    /// nele):
    ///  - o <see cref="Lado"/> e o <see cref="Inimigos"/> (só o Nosso contra o Rival; os imortais e os mortos, nunca);
    ///  - a lista dos alvos: os vivos de cada lado, refeita no máximo a cada 0,25 s no primeiro pedido (o Docs/33: "por região,
    ///    4×/s"; com até 30 NPCs no mundo a varredura é barata e uma grade não paga: a decisão 23.7);
    ///  - o <see cref="OlharOsNpcs"/>: do Olhar, os 4 mais perto do outro lado, a até 90 m de dia e 40 de noite (90 com a
    ///    lanterna acesa), com o Linecast do olho ao peito; o primeiro visto vai para o grupo (o Ver). Os olheiros do clã ficam
    ///    de fora: quem acha os olheiros é o jogador;
    ///  - o <see cref="QuemAtirou"/>: o NPC que está atirando agora (o Disparar põe antes do LevarTiro e tira depois), para o
    ///    Ferir saber de quem veio o tiro de NPC.
    /// </summary>
    public partial class Sobrevivente
    {
        /// <summary>Só no anfitrião: o NPC cujo tiro está sendo aplicado agora (o Disparar); null fora dele.</summary>
        internal static Sobrevivente QuemAtirou;

        // a lista dos alvos (no anfitrião): os vivos do lado Nosso e do lado Rival
        static readonly List<Sobrevivente> _nossos = new List<Sobrevivente>(32);
        static readonly List<Sobrevivente> _rivais = new List<Sobrevivente>(32);
        static float _listasAte = -1f;
        // os 4 mais perto de uma olhada (reaproveitado: uma olhada por vez, no anfitrião)
        static readonly Sobrevivente[] _maisPerto = new Sobrevivente[RegrasDoLote2.NpcsVistosPorOlhada];
        static readonly float[] _distanciasMaisPerto = new float[RegrasDoLote2.NpcsVistosPorOlhada];
        // o log do NPC ferido por NPC: no máximo um a cada 0,25 s (um tiroteio dá dezenas de acertos)
        static float _proximoLogDeFerida;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAFaccao()
        {
            QuemAtirou = null;
            _nossos.Clear();
            _rivais.Clear();
            _listasAte = -1f;
            _proximoLogDeFerida = 0f;
            System.Array.Clear(_maisPerto, 0, _maisPerto.Length);
        }

        // depois do SubsystemRegistration (que zera os ganchos da Parte C): a partida nova zera a facção e o cérebro lento
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void OuvirAPartidaDaFaccao()
        {
            GanchosDaParteC.AoComecarAPartida -= AoComecarAPartidaDaFaccao;
            GanchosDaParteC.AoComecarAPartida += AoComecarAPartidaDaFaccao;
        }

        static void AoComecarAPartidaDaFaccao()
        {
            ZerarAFaccao();
            ZerarOCerebro();   // (Sobrevivente.Lento.cs)
        }

        /// <summary>
        /// No anfitrião: o lado deste NPC (o grupo, a ficha e o acampamento só existem nele; num cliente, quase sempre Neutro).
        /// Os rebeldes da campanha (64990) ficam Neutro: o ataque da campanha fica como está.
        /// </summary>
        public LadoDoNpc Lado
        {
            get
            {
                if (!IsSpawned || Imortal) return LadoDoNpc.Neutro;
                if (DoRefugio || (DoAcampamento && grupo != null && !grupo.Hostil) || Aliado) return LadoDoNpc.Nosso;
                if (grupo != null)
                {
                    int g = Identidade.Value.grupo;
                    if (g == ArenaDaPedreira.GrupoDoGladiador) return ArenaDaPedreira.GladiadorRival ? LadoDoNpc.Rival : LadoDoNpc.Neutro;   // (15/12/2026, o F12)
                    // (12/12/2026, a Parte C, lote 3: o F11b) os moradores da cidade do clã com a pedreira conquistada: neutros
                    if (g >= MoradoresDaPedreira.GrupoDaPrimeiraCasa && g < MoradoresDaPedreira.GrupoDaPrimeiraCasa + MoradoresDaPedreira.Casas && PedreiraDoMundo.Conquistada) return LadoDoNpc.Neutro;
                    if (grupo.invasao >= 0 || grupo.lugar >= 0
                        || (g >= GruposDaParteC.Pedreira && g < GruposDaParteC.BasesAliadas)
                        || (g >= GruposDaParteC.Invasores && g < GruposDaParteC.FortCrowley))
                        return LadoDoNpc.Rival;
                }
                return Papel == PapelDoSobrevivente.Militar ? LadoDoNpc.Militar : LadoDoNpc.Neutro;
            }
        }

        /// <summary>No anfitrião: a e b brigam entre si pelo lado (o Nosso contra o Rival). Os imortais e os mortos, nunca.</summary>
        public static bool Inimigos(Sobrevivente a, Sobrevivente b)
        {
            if (a == null || b == null || a == b || !a.IsSpawned || !b.IsSpawned || a.Morto || b.Morto || a.Imortal || b.Imortal) return false;
            var la = a.Lado;
            var lb = b.Lado;
            return (la == LadoDoNpc.Nosso && lb == LadoDoNpc.Rival) || (la == LadoDoNpc.Rival && lb == LadoDoNpc.Nosso);
        }

        /// <summary>No anfitrião: os vivos do lado Nosso (refeita no máximo a cada 0,25 s; pode trazer quem morreu agora).</summary>
        internal static List<Sobrevivente> Nossos
        {
            get
            {
                RefazerAsListas();
                return _nossos;
            }
        }

        /// <summary>No anfitrião: os vivos do lado Rival (refeita no máximo a cada 0,25 s; pode trazer quem morreu agora).</summary>
        internal static List<Sobrevivente> Rivais
        {
            get
            {
                RefazerAsListas();
                return _rivais;
            }
        }

        static void RefazerAsListas()
        {
            float agora = Time.time;
            if (agora < _listasAte) return;
            _listasAte = agora + 0.25f;
            _nossos.Clear();
            _rivais.Clear();
            foreach (var s in Todos)
            {
                if (s == null || !s.IsSpawned || s.Morto) continue;
                var l = s.Lado;
                if (l == LadoDoNpc.Nosso) _nossos.Add(s);
                else if (l == LadoDoNpc.Rival) _rivais.Add(s);
            }
        }

        /// <summary>
        /// No anfitrião, do Olhar (Nosso e Rival): os 4 mais perto do outro lado no alcance, do mais perto para o mais longe;
        /// o primeiro que o olho vê (o Linecast até o peito) vai para o grupo. Não tira o foco de um jogador visto há pouco (o
        /// Olhar acabou de vê-lo: trocar a cada olhada faria o grupo pular de um alvo para o outro). Os olheiros não olham (não
        /// brigam primeiro) e não são vistos.
        /// </summary>
        void OlharOsNpcs()
        {
            if (grupo == null || grupo.olheiros) return;
            var lado = Lado;
            var outros = lado == LadoDoNpc.Nosso ? Rivais : lado == LadoDoNpc.Rival ? Nossos : null;
            if (outros == null || outros.Count == 0) return;
            if (grupo.estado == EstadoDoGrupo.Combate && grupo.inimigo != null && grupo.inimigo.AlvoValido && !(grupo.inimigo is Sobrevivente)
                && Time.time - grupo.viuEm < 3f) return;
            float vista = Mathf.Lerp(RegrasDoLote2.VistaNpcDeDia, RegrasDoLote2.VistaNpcDeNoite, CicloDoDia.Noite);
            int n = 0;
            Vector3 aqui = transform.position;
            foreach (var o in outros)
            {
                if (o == null || !o.IsSpawned || o.Morto || o == this) continue;
                if (o.grupo != null && o.grupo.olheiros) continue;
                float alcance = o.LuzLigada ? RegrasDoLote2.VistaNpcDeDia : vista;
                float d2 = (o.transform.position - aqui).sqrMagnitude;
                if (d2 > alcance * alcance) continue;
                // insere na ordem (os 4 mais perto)
                int k = n < _maisPerto.Length ? n++ : _maisPerto.Length;
                if (k == _maisPerto.Length)
                {
                    if (d2 >= _distanciasMaisPerto[k - 1]) continue;
                    k--;
                }
                while (k > 0 && _distanciasMaisPerto[k - 1] > d2)
                {
                    _maisPerto[k] = _maisPerto[k - 1];
                    _distanciasMaisPerto[k] = _distanciasMaisPerto[k - 1];
                    k--;
                }
                _maisPerto[k] = o;
                _distanciasMaisPerto[k] = d2;
            }
            var olho = Olho;
            for (int i = 0; i < n; i++)
            {
                var o = _maisPerto[i];
                _maisPerto[i] = null;
                if (o == null || !Inimigos(this, o)) continue;
                var peito = o.transform.position + Vector3.up * 1.3f;
                if (Physics.Linecast(olho, peito, MascaraDoCenario, QueryTriggerInteraction.Ignore)) continue;
                if (grupo.estado != EstadoDoGrupo.Combate || !ReferenceEquals(grupo.inimigo, o))
                    Debug.Log($"[Facção] {Rotulo(this)} viu {Rotulo(o)} a {Mathf.Sqrt(_distanciasMaisPerto[i]):0} m.");
                grupo.Ver(o, o.transform.position, this);
                for (int j = i + 1; j < n; j++) _maisPerto[j] = null;
                return;
            }
        }

        /// <summary>No anfitrião: o NPC ferido pelo tiro de outro NPC do outro lado (o Ferir): o log, no máximo 4 por segundo.</summary>
        static void LogarAFerida(Sobrevivente atirou, Sobrevivente ferido, float dano)
        {
            if (Time.time < _proximoLogDeFerida) return;
            _proximoLogDeFerida = Time.time + 0.25f;
            Debug.Log($"[Facção] NPC feriu NPC: {Rotulo(atirou)} → {Rotulo(ferido)}, {dano:0} de dano{(ferido.vida <= 0f ? " (morreu)" : "")}.");
        }

        /// <summary>Para os logs (no anfitrião): o lado, o papel e de onde ele é. Ex.: "Nosso Guarda (refúgio 12)".</summary>
        internal static string Rotulo(Sobrevivente s)
        {
            if (s == null) return "ninguém";
            var g = s.grupo;
            string papel = s.DoRefugio && s.EhGuarda ? "Guarda" : s.Papel.ToString();
            string onde = s.DoRefugio ? $"refúgio {s.ficha}"
                : g != null && g.invasao >= 0 ? (g.olheiros ? $"olheiro, invasão {g.invasao}" : $"invasão {g.invasao}")
                : g != null && g.lugar >= 0 ? $"lugar {g.lugar}"
                : s.DoAcampamento ? $"acampamento {s.acampamento}"
                : $"grupo {s.Identidade.Value.grupo}";
            return $"{s.Lado} {papel} ({onde})";
        }
    }
}
