using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Fauna
{
    /// <summary>
    /// A noite e os detalhes no gerenciador (a etapa 4, 12/11/2026; as mentes no Bicho.Noite.cs):
    /// - os bichos da noite (o sapo, o guaxinim, o gambá) só nascem à noite e, de dia, somem quando ninguém está a 60 m;
    /// - a árvore mais perto (do esquilo e do guaxinim que sobem; do peru que dorme), pela floresta da semente;
    /// - as lixeiras da cidade (DadosDoMundo.Objetos) e o lixo espalhado que o guaxinim deixa (um dia do jogo; vai na
    ///   mensagem das casas);
    /// - o espirro do gambá (o cheiro em quem está atrás dele) e, a cada quadro, o cheiro e o veneno correndo;
    /// - os urubus: em cima dos restos (os corpos dos zumbis que ficam, Zombies/RestosDosCorpos.cs, e as carcaças), um bando
    ///   que chega de longe e roda alto; descem quando não há ninguém (e comem a carcaça).
    /// </summary>
    public sealed partial class FaunaDoMundo
    {
        // ------------------------------------------------------------------ as árvores

        /// <summary>A árvore em pé mais perto do ponto (a até 'raio' m): o pé e o raio do tronco.</summary>
        internal static bool ArvoreMaisPerto(Vector3 p, float raio, out Vector3 pe, out float raioDoTronco) =>
            ArvoresDoMundo.MaisPerto(p, raio, out _, out pe, out raioDoTronco);

        /// <summary>O bicho vivo da espécie mais perto de 'de', a até 'raio' m (a cascavel e o sapo).</summary>
        internal Bicho PresaPerto(Bicho de, Especie e, float raio)
        {
            Bicho melhor = null;
            float m = raio * raio;
            foreach (var b in _ativos)
            {
                if (b == de || b.Morto || b.Especie != e || b.Exposto) continue;
                float d = (b.transform.position - de.transform.position).sqrMagnitude;
                if (d < m) { m = d; melhor = b; }
            }
            return melhor;
        }

        // ------------------------------------------------------------------ as lixeiras

        /// <summary>Quanto o lixo espalhado fica (s reais: um dia do jogo).</summary>
        const float LixoDura = 24f * 60f;
        readonly List<(Vector3 pos, float ate, byte tipo)> _lixos = new List<(Vector3, float, byte)>();

        /// <summary>(13/11) Onde há lixo espalhado na tela desta máquina (a lata e as sacolas de LixoDaCidade somem ali).</summary>
        internal static List<Vector3> LixoNaTela => CasasDosBichos.LixoNaTela;

        /// <summary>A lixeira da cidade mais perto (a até 'raio' m) que não está revirada agora.</summary>
        internal bool LixeiraPerto(Vector3 p, float raio, out Vector3 lixeira) => LixeiraPerto(p, raio, out lixeira, out _);

        /// <summary>A lixeira mais perto e de onde ela é (no Lakewood: a lata, as sacolas ou a caçamba de LixoDaCidade).</summary>
        internal bool LixeiraPerto(Vector3 p, float raio, out Vector3 lixeira, out TipoDeLixo tipo) => LixeiraPerto(p, raio, out lixeira, out tipo, out _, true);

        /// <summary>
        /// (23/11/2026) Também o índice dela em <see cref="LixoDaCidade.Pontos"/> (-1 no mapa sorteado). 'cacambas': falso, a
        /// caçamba não conta (o guaxinim que acabou de sair de uma).
        /// </summary>
        internal bool LixeiraPerto(Vector3 p, float raio, out Vector3 lixeira, out TipoDeLixo tipo, out int indice, bool cacambas)
        {
            lixeira = default;
            tipo = TipoDeLixo.Lata;
            indice = -1;
            var d = DadosDoMapa;
            if (d == null) return LixeiraDoLakewood(p, raio, out lixeira, out tipo, out indice, cacambas);
            if (d.Objetos == null) return false;
            float melhor = raio * raio;
            bool achou = false;
            foreach (var o in d.Objetos.Todos)
            {
                if (o.Tipo != TipoDeObjeto.Lixeira) continue;
                float dd = (o.Posicao - new Vector2(p.x, p.z)).sqrMagnitude;
                if (dd >= melhor) continue;
                var c = new Vector3(o.Posicao.x, d.Altura(o.Posicao.x, o.Posicao.y), o.Posicao.y);
                if (Revirada(c)) continue;
                melhor = dd;
                lixeira = c;
                achou = true;
            }
            return achou;
        }

        // no Lakewood: o lixo da cidade (13/11, LixoDaCidade.cs): a lata na frente de cada casa, as sacolas e a caçamba das lojas
        bool LixeiraDoLakewood(Vector3 p, float raio, out Vector3 lixeira, out TipoDeLixo tipo, out int indice, bool cacambas)
        {
            lixeira = default;
            tipo = TipoDeLixo.Lata;
            indice = -1;
            float melhor = raio * raio;
            bool achou = false;
            var pontos = LixoDaCidade.Pontos;
            for (int i = 0; i < pontos.Count; i++)
            {
                var l = pontos[i];
                if (!cacambas && l.tipo == TipoDeLixo.Cacamba) continue;
                float dx = l.pos.x - p.x, dz = l.pos.z - p.z, dd = dx * dx + dz * dz;
                // (a caçamba fica de pé: o lixo espalhado do lado não tira ela da lista; a cheia de guaxinins, sim)
                if (dd >= melhor || (l.tipo != TipoDeLixo.Cacamba && Revirada(l.pos))) continue;
                if (l.tipo == TipoDeLixo.Cacamba && QuantosNaCacamba(i) >= Bicho.CabemNaCacamba) continue;
                melhor = dd;
                lixeira = l.pos;
                tipo = l.tipo;
                indice = i;
                achou = true;
            }
            return achou;
        }

        /// <summary>
        /// (13/11) O barulho do guaxinim no lixo: os zumbis perto ouvem e vêm ver (a lata caindo e a tampa da caçamba se ouvem
        /// mais longe que a sacola).
        /// </summary>
        internal void BarulhoNoLixo(Vector3 p, TipoDeLixo tipo)
        {
            ZombieManager.Cheiro(p, tipo == TipoDeLixo.Cacamba ? 25f : tipo == TipoDeLixo.Lata ? 18f : 8f);
        }

        bool Revirada(Vector3 c)
        {
            float agora = Time.time;
            foreach (var l in _lixos) if (l.ate > agora && (l.pos - c).sqrMagnitude < 4f) return true;
            return false;
        }

        /// <summary>O guaxinim derrubou e revirou a lixeira: o lixo fica espalhado (um dia do jogo).</summary>
        internal void ReviraLixeira(Vector3 c, byte tipo = 0)
        {
            float agora = Time.time;
            _lixos.RemoveAll(l => l.ate < agora);
            if (Revirada(c)) return;
            _lixos.Add((c, agora + LixoDura, tipo));
            if (_lixos.Count > 30) _lixos.RemoveAt(0);
            _proximasCasas = 0f;   // (23/11/2026) vai já para as telas: a lata tomba na hora
            LixoDaCidade.ConferirAgora();
        }

        // ------------------------------------------------------------------ o gambá e a cascavel (o cheiro e o veneno)

        /// <summary>O espirro do gambá: o cheiro em quem está a até 4,5 m atrás dele (no cone da cauda).</summary>
        internal void EspirroDoGamba(Bicho g)
        {
            Vector3 p = g.transform.position, atras = -g.transform.forward;
            foreach (var gente in Pessoas)
            {
                if (!gente.valido) continue;
                Vector3 para = gente.pes - p;
                para.y = 0f;
                if (para.magnitude > 4.5f || Vector3.Dot(para.normalized, atras) < 0.3f) continue;
                gente.j.ReceberFedor();
            }
        }

        // no anfitrião, a cada quadro: o cheiro e o veneno de cada jogador correm
        void CheiroEVeneno(float dt)
        {
            foreach (var g in Pessoas)
            {
                if (g.j == null) continue;
                g.j.CorrerFedor(dt);
                if (g.j.Vida != null) g.j.Vida.CorrerVeneno(dt);
            }
        }

        // ------------------------------------------------------------------ os bichos da noite

        /// <summary>O bicho da noite não nasce de dia; o que sobrou some de dia, quando ninguém está a 60 m.</summary>
        static bool NasceAgora(DadosDaEspecie d) => !d.noturno || CicloDoDia.Noite > 0.5f;

        /// <summary>(13/11) O ponto é da cidade (o quintal ou o baldio).</summary>
        internal static bool NaCidade(Vector3 p)
        {
            var m = ManchaEm(p.x, p.z);
            return m == Mancha.Quintal || m == Mancha.Baldio;
        }

        void SumirDeDia()
        {
            if (CicloDoDia.Noite > 0.3f) return;
            for (int i = _ativos.Count - 1; i >= 0; i--)
            {
                var b = _ativos[i];
                if (b.Morto || b.Exposto || !b.Dados.noturno || MaisPerto(b.transform.position) < 60f) continue;
                if (b.Dados.deDiaNaCidade && NaCidade(b.transform.position)) continue;   // (13/11) o guaxinim da cidade fica
                if ((b.Especie == Especie.Sapo || b.Especie == Especie.Cascavel) && NoBrejo(b.transform.position)) continue;   // (a etapa 5) o brejo
                Remover(b);
            }
        }

        // ------------------------------------------------------------------ os urubus

        /// <summary>Os urubus chegam a um resto depois deste tempo (s): o cheiro e a vista do alto demoram.</summary>
        const float UrubusDemoram = 25f;

        // (02/12/2026, a pedido: "estão spawnando muito, muito. excessivo. Quando limpamos uma horda em uma cidade, vem um
        // rebanho por cadáver, podemos mudar o comportamento para tipo, um rebanho para uma horda inteira, ai cada animal
        // ficaria em um corpo, ou dividiria o mesmo") antes, a cada volta do povoamento (2,5 s), 35% de chance de um bando de
        // 3 a 6 para cada corpo sem urubus a 20 m: numa horda limpa, um bando atrás do outro. Agora:
        // - um bando só para todos os corpos e carcaças a até RaioDaHorda m (até RestosPorBando), cada urubu num corpo (com
        //   mais urubus que corpos, dividem); os corpos novos da mesma horda entram no bando que já está lá;
        // - de 3 a 7 urubus por bando, mais quanto mais corpos;
        // - no máximo BandosDeUrubus bandos e UrubusNoMundo urubus no mundo, e um bando novo a cada EntreBandos s.
        const float RaioDaHorda = 60f, EntreBandos = 120f;
        const int BandosDeUrubus = 2, UrubusNoMundo = 12, RestosPorBando = 16;
        float _proximoBando;

        /// <summary>O bando de urubus ainda tem o que comer? (um dos corpos ainda não sumiu, ou uma carcaça nem carneada nem podre)</summary>
        internal bool RestoValido(Grupo g)
        {
            if (!g.temResto) return false;
            for (int i = 0; i < g.restos.Count; i++) if (PratoValido(g, i)) return true;
            return false;
        }

        bool PratoValido(Grupo g, int i)
        {
            var c = g.carcacas[i];
            if (c != null) return c.Morto && !c.Carneado;
            return RestosDosCorpos.Existe(g.restos[i], 3f);
        }

        /// <summary>O resto em que o urubu come: o dele; se ele sumiu, o próximo do bando que ainda está lá.</summary>
        internal Vector3 PratoDo(Bicho b, Grupo g)
        {
            int n = g.restos.Count;
            if (n == 0) return g.resto;
            int de = ((b.PratoDoUrubu % n) + n) % n;
            for (int k = 0; k < n; k++)
            {
                int i = (de + k) % n;
                if (!PratoValido(g, i)) continue;
                b.PratoDoUrubu = i;
                return g.restos[i];
            }
            return g.resto;
        }

        /// <summary>Um urubu comendo: a carcaça dele perde um pouco (o corpo do zumbi não muda).</summary>
        internal void Bicar(Grupo g, int prato, float dt)
        {
            if (prato < 0 || prato >= g.carcacas.Count) return;
            var c = g.carcacas[prato];
            if (c != null && c.Morto) c.Restante = Mathf.Max(0.25f, c.Restante - 0.0008f * Mathf.Max(0.3f, dt));
        }

        // a cada volta do povoamento: os corpos novos entram nos bandos que já estão lá; de tempos em tempos, um bando novo
        // para a horda mais velha sem urubus (perto de alguém)
        void Urubus(float agora)
        {
            if (Pessoas.Count == 0) return;
            int bandos = 0, urubus = 0;
            foreach (var g in Grupos)
            {
                if (g.especie != Especie.Urubu || !g.temResto) continue;
                bandos++;
                urubus += g.membros.Count;
                JuntarRestos(g, g.resto, agora, true);
            }
            if (agora < _proximoBando || bandos >= BandosDeUrubus || urubus > UrubusNoMundo - 3) return;
            if (!AcharResto(agora, out var lugar, out var carcaca)) return;
            var novo = NovoBando(lugar, carcaca, agora, true);
            int n = Mathf.Min(Mathf.Clamp(Random.Range(2, 4) + novo.restos.Count / 2, 3, 7), UrubusNoMundo - urubus);
            if (SoltarBando(novo, n, Random.Range(70f, 110f)) == 0) Grupos.Remove(novo);
            else _proximoBando = agora + EntreBandos;
        }

        // o resto (um corpo de zumbi ou uma carcaça) velho o bastante, perto de alguém, fora das hordas que já têm urubus
        bool AcharResto(float agora, out Vector3 lugar, out Bicho carcaca)
        {
            lugar = default;
            carcaca = null;
            foreach (var r in RestosDosCorpos.Lista)
            {
                if (r.go == null || agora - r.desde < UrubusDemoram || MaisPerto(r.pos) > 170f || TemUrubus(r.pos)) continue;
                lugar = r.pos;
                return true;
            }
            foreach (var b in _ativos)
            {
                if (!CarcacaParaUrubu(b)) continue;
                if ((HorasDoJogo - b.MorreuNaHora) * 60.0 < UrubusDemoram || MaisPerto(b.transform.position) > 170f || TemUrubus(b.transform.position)) continue;
                lugar = b.transform.position;
                carcaca = b;
                return true;
            }
            return false;
        }

        static bool CarcacaParaUrubu(Bicho b) => b.Morto && !b.Carneado && b.Dados.pontos >= 15f && b.Especie != Especie.Urubu;

        // o bando da horda: o primeiro resto e todos os outros a até RaioDaHorda dele; o meio é onde o bando roda alto
        Grupo NovoBando(Vector3 lugar, Bicho carcaca, float agora, bool soOsVelhos)
        {
            var g = new Grupo { especie = Especie.Urubu, temResto = true };
            AdicionarResto(g, lugar, carcaca);
            JuntarRestos(g, lugar, agora, soOsVelhos);
            Vector3 meio = Vector3.zero;
            foreach (var r in g.restos) meio += r;
            meio /= g.restos.Count;
            g.resto = meio;
            g.pasto = meio;
            Grupos.Add(g);
            return g;
        }

        // os restos a até RaioDaHorda do ponto (os corpos dos zumbis e as carcaças); 'soOsVelhos': só os que já cheiram
        void JuntarRestos(Grupo g, Vector3 em, float agora, bool soOsVelhos)
        {
            if (g.restos.Count >= RestosPorBando) return;
            float r2 = RaioDaHorda * RaioDaHorda;
            foreach (var r in RestosDosCorpos.Lista)
            {
                if (r.go == null || (r.pos - em).sqrMagnitude > r2) continue;
                if (soOsVelhos && agora - r.desde < UrubusDemoram) continue;
                AdicionarResto(g, r.pos, null);
            }
            foreach (var b in _ativos)
            {
                if (!CarcacaParaUrubu(b) || (b.transform.position - em).sqrMagnitude > r2) continue;
                if (soOsVelhos && (HorasDoJogo - b.MorreuNaHora) * 60.0 < UrubusDemoram) continue;
                AdicionarResto(g, b.transform.position, b);
            }
        }

        static void AdicionarResto(Grupo g, Vector3 p, Bicho carcaca)
        {
            if (g.restos.Count >= RestosPorBando) return;
            for (int i = 0; i < g.restos.Count; i++) if ((g.restos[i] - p).sqrMagnitude < 1.5f * 1.5f) return;   // o mesmo
            g.restos.Add(p);
            g.carcacas.Add(carcaca);
        }

        // o bando chega de longe, alto; cada um num corpo, espalhados pela lista (sobrando urubus, dividem)
        int SoltarBando(Grupo g, int n, float longe)
        {
            Vector3 de = g.resto + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * longe;
            int corpos = Mathf.Max(1, g.restos.Count), nasceram = 0;
            for (int i = 0; i < n; i++)
            {
                var off = new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f));
                var b = Nascer(Especie.Urubu, Variante.Adulto, de + off, Random.Range(0f, 360f), g);
                if (b == null) continue;
                b.LugarNoGrupo = off;
                b.PratoDoUrubu = corpos >= n ? i * corpos / n : i % corpos;
                b.PorNoAr(Random.Range(35f, 45f));
                nasceram++;
            }
            return nasceram;
        }

        // um bando já cuida deste ponto? (perto do meio dele ou de um dos corpos dele)
        bool TemUrubus(Vector3 p)
        {
            foreach (var g in Grupos)
            {
                if (g.especie != Especie.Urubu || !g.temResto) continue;
                if ((g.resto - p).sqrMagnitude < RaioDaHorda * RaioDaHorda) return true;
                foreach (var r in g.restos) if ((r - p).sqrMagnitude < 20f * 20f) return true;
            }
            return false;
        }

        /// <summary>
        /// O F1, em cada máquina (13/11): o lixo da cidade mais perto (a lata de uma casa da Woodcreek): o jogador a uns 7 m dela,
        /// do lado da rua, de frente para ela.
        /// </summary>
        public static bool LugarNoLixo(JogadorRede j, out Vector3 onde, out float giro)
        {
            onde = default;
            giro = 0f;
            if (j == null) return false;
            Vector3 eu = j.transform.position;
            float m = float.MaxValue;
            bool achou = false;
            foreach (var l in LixoDaCidade.Pontos)
            {
                if (l.tipo != TipoDeLixo.Lata) continue;
                float d = (l.pos - eu).sqrMagnitude;
                if (d >= m) continue;
                m = d;
                Vector3 frente = Quaternion.Euler(0f, l.giro, 0f) * Vector3.back;   // a frente do lote (a rua)
                onde = l.pos + frente * 7f;
                onde.y = AlturaDoMapa(onde.x, onde.z, l.pos.y);
                giro = Quaternion.LookRotation(-frente).eulerAngles.y;
                achou = true;
            }
            return achou;
        }

        /// <summary>O F1 (no anfitrião, 13/11): um guaxinim a uns 12 m do lixo mais perto (a até 150 m), que vai revirá-lo.</summary>
        public string GuaxinimNoLixo(JogadorRede j)
        {
            if (!_servidor || j == null) return "Só o anfitrião.";
            Vector3 eu = j.transform.position;
            if (!LixeiraPerto(eu, 150f, out var lixo, out var tipo)) return "Sem lixo perto (o lixo à vista é da Woodcreek, no Lakewood: use \"Ir para o lixo\").";
            Vector3 de = Plano3(lixo - eu);
            Vector3 p = lixo + (de.sqrMagnitude > 0.01f ? de.normalized : Vector3.forward) * 12f;
            p.y = AlturaDoMapa(p.x, p.z, lixo.y);
            int n = NascerGrupo(Especie.Guaxinim, p, true);
            string qual = tipo == TipoDeLixo.Lata ? "a lata" : tipo == TipoDeLixo.Sacolas ? "as sacolas" : "a caçamba";
            return n > 0 ? $"{n} guaxinim(ns) a 12 m do lixo ({qual}); em ~10 s vão revirar." : "Não deu para pôr o guaxinim.";
        }

        static Vector3 Plano3(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>O F1: urubus agora no resto mais perto (o corpo de um zumbi ou uma carcaça), sem esperar.</summary>
        public string UrubusDeTeste(JogadorRede j)
        {
            if (!_servidor || j == null) return "Só o anfitrião.";
            Vector3 lugar = default;
            Bicho carcaca = null;
            float m = float.MaxValue;
            foreach (var r in RestosDosCorpos.Lista)
            {
                float d = Vector3.Distance(r.pos, j.transform.position);
                if (d < m) { m = d; lugar = r.pos; }
            }
            foreach (var b in _ativos)
            {
                if (!b.Morto || b.Carneado) continue;
                float d = Vector3.Distance(b.transform.position, j.transform.position);
                if (d < m) { m = d; lugar = b.transform.position; carcaca = b; }
            }
            if (m > 200f) return "Nenhum corpo de zumbi nem carcaça a até 200 m (mate um zumbi ou um bicho antes).";
            // (02/12/2026) o bando da horda: todos os restos a até 60 m, sem esperar o cheiro
            var g = NovoBando(lugar, carcaca, Time.time, false);
            int n = SoltarBando(g, Mathf.Clamp(Random.Range(2, 4) + g.restos.Count / 2, 3, 7), 60f);
            if (n == 0) { Grupos.Remove(g); return "Não deu para pôr os urubus."; }
            return $"{n} urubus indo para {g.restos.Count} resto(s) a {m:0} m (descem quando ninguém está a 30 m).";
        }
    }
}
