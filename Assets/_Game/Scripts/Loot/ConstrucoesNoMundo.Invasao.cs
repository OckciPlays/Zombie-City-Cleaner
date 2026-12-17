using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D6b, a seção 8.3 do projeto) O dano das invasões nas construções, no anfitrião:
    /// <list type="bullet">
    /// <item>o invasor que trava no caminho acha o muro, o portão fechado, a barricada ou as estacas entre ele e o núcleo
    /// (<see cref="ParaBaterNoCaminho"/>) e bate (<see cref="GolpeDoNpc"/>, o D6a chama); em 0, ela sai como quando os zumbis
    /// a quebram (o <c>Desmontou</c> do ConstrucoesNoMundo.Barricadas.cs: o muro e o portão deixam uma tora);</item>
    /// <item>a explosão (o galão, o carro) tira vida das construções no raio (<see cref="DanoDaExplosaoNasConstrucoes"/>, do fim
    /// do Explodir): Lerp(400, 60, d / raio) × o multiplicador do tipo, d até a caixa dela; o galão a 1 m do muro de toras
    /// (500) tira ~70%;</item>
    /// <item>a invasão no papel tira uma fração da vida das construções do refúgio do lado do rumo (<see cref="DanoNoPapel"/>),
    /// sem nenhuma sumir (ficam com 1).</item>
    /// </list>
    /// Todas marcam a batida (a Fortaleza não conserta debaixo de ataque) e, durante uma invasão na vista, a construção que mais
    /// perdeu vai para o relatório (<see cref="ComecarAContarAsPerdas"/>).
    /// </summary>
    public partial class ConstrucoesNoMundo
    {
        /// <summary>O invasor bate nas construções até esta distância do caminho e dele (m).</summary>
        const float AlcanceDoGolpeDoNpc = 3f;

        // as caixas das malhas por tipo (o meio e a metade, no quadro da construção)
        readonly Dictionary<Item, Bounds> _caixasDoTipo = new Dictionary<Item, Bounds>();
        // o que cada construção perdeu na invasão de agora (o id → a vida perdida, a máxima, o portão)
        readonly Dictionary<ushort, (float perdido, float max, bool portao)> _perdasNaInvasao = new Dictionary<ushort, (float, float, bool)>();
        bool _contandoPerdas;

        /// <summary>O NPC bate nesta (o muro, o portão fechado, as barricadas e as estacas).</summary>
        static bool NpcBate(Construcao c) => c.tipo == Item.MuroDeToras || (c.tipo == Item.PortaoDeToras && (c.extra & BitAberto) == 0)
                                             || c.tipo == Item.Barricada || c.tipo == Item.TabuasBarricada || c.tipo == Item.Estacas;

        /// <summary>A explosão fere esta, e quanto (o multiplicador do tipo; 0: não fere).</summary>
        static float MultiplicadorDaExplosao(Construcao c) => c.tipo switch
        {
            Item.MuroDeToras or Item.PortaoDeToras => 1.2f,
            Item.TabuasBarricada => 0.8f,
            Item.Barricada or Item.Estacas or Item.MesaDeFerramentas => 1f,
            _ => 0f,
        };

        // a caixa do tipo (a da malha montada; sem malha, 1 m em volta)
        Bounds CaixaDoTipo(Item tipo)
        {
            if (_caixasDoTipo.TryGetValue(tipo, out var b)) return b;
            var malha = MalhaDe(tipo);
            b = malha != null ? malha.bounds : new Bounds(Vector3.up * 0.5f, Vector3.one);
            _caixasDoTipo[tipo] = b;
            return b;
        }

        // o ponto da caixa da construção mais perto de p (no mundo)
        Vector3 PontoDaCaixa(Construcao c, Vector3 p)
        {
            var b = CaixaDoTipo(c.tipo);
            var giro = Quaternion.Euler(0f, c.giro, 0f);
            var local = Quaternion.Inverse(giro) * (p - c.pos);
            var perto = new Vector3(Mathf.Clamp(local.x, b.min.x, b.max.x), Mathf.Clamp(local.y, b.min.y, b.max.y), Mathf.Clamp(local.z, b.min.z, b.max.z));
            return c.pos + giro * perto;
        }

        // a distância no plano da caixa ao ponto
        float NoPlanoDaCaixa(Construcao c, Vector3 p)
        {
            var q = PontoDaCaixa(c, new Vector3(p.x, c.pos.y + 0.5f, p.z));
            return new Vector2(q.x - p.x, q.z - p.z).magnitude;
        }

        // a distância no plano da caixa ao segmento (de → até), medida em passos de 1 m (no máximo 30) a partir de 'de'
        float NoPlanoDoSegmento(Construcao c, Vector3 de, Vector3 ate)
        {
            var d = ate - de;
            d.y = 0f;
            float l = d.magnitude;
            if (l < 0.01f) return NoPlanoDaCaixa(c, de);
            d /= l;
            float menor = float.MaxValue;
            int passos = Mathf.Min(30, Mathf.CeilToInt(l));
            for (int i = 0; i <= passos; i++) menor = Mathf.Min(menor, NoPlanoDaCaixa(c, de + d * Mathf.Min(i, l)));
            return menor;
        }

        /// <summary>
        /// Anfitrião (o D6a, o invasor travado): a construção que o NPC bate (o muro, o portão fechado, a barricada ou as
        /// estacas) mais no caminho entre ele (<paramref name="de"/>) e o núcleo (<paramref name="ate"/>), a ≤ 3 m dele e do
        /// caminho. Falso: nenhuma.
        /// </summary>
        internal bool ParaBaterNoCaminho(Vector3 de, Vector3 ate, out ushort id)
        {
            id = 0;
            if (!IsServer || !IsSpawned) return false;
            float melhor = float.MaxValue;
            var rumo = ate - de;
            rumo.y = 0f;
            for (int k = 0; k < _lista.Count; k++)
            {
                var c = _lista[k];
                if (!NpcBate(c) || Mathf.Abs(c.pos.y - de.y) > 4f) continue;
                float dx = c.pos.x - de.x, dz = c.pos.z - de.z;
                if (dx * dx + dz * dz > 30f * 30f) continue;
                float perto = NoPlanoDaCaixa(c, de);
                if (perto > AlcanceDoGolpeDoNpc) continue;
                // (a que fica para trás dele, longe do caminho, não conta)
                var para = PontoDaCaixa(c, de) - de;
                para.y = 0f;
                if (perto > 1f && Vector3.Dot(para, rumo) < 0f) continue;
                float noCaminho = NoPlanoDoSegmento(c, de, ate);
                if (noCaminho > AlcanceDoGolpeDoNpc) continue;
                float nota = noCaminho + perto * 0.5f;
                if (nota >= melhor) continue;
                melhor = nota;
                id = c.id;
            }
            return id != 0;
        }

        /// <summary>
        /// Anfitrião (o D6a): um NPC bateu na construção (o invasor). A vida cai; em 0, ela sai (o muro e o portão deixam uma
        /// tora; a barricada e as estacas, a madeira; a de tábuas, como quando arrebenta).
        /// </summary>
        internal void GolpeDoNpc(ushort id, float dano)
        {
            if (!IsServer || !IsSpawned || dano <= 0f) return;
            int k = Indice(id);
            if (k < 0) return;
            var c = _lista[k];
            if (!NpcBate(c)) return;
            Tirar(k, c, Mathf.Min(dano, 500f), "O NPC quebrou");
        }

        // a vida sai da construção (a perda conta para o relatório); em 0, ela sai da lista pelo caminho do tipo
        void Tirar(int k, Construcao c, float dano, string quebrou)
        {
            float max = MaximoDe(c);
            float tirado = Mathf.Min(dano, Mathf.Max(0f, c.valor));
            c.valor -= dano;
            _batidaEm[c.id] = Time.time;
            if (_contandoPerdas && max > 0f)
            {
                _perdasNaInvasao.TryGetValue(c.id, out var p);
                _perdasNaInvasao[c.id] = (p.perdido + tirado, max, c.tipo == Item.PortaoDeToras);
            }
            if (c.valor > 0f)
            {
                _lista[k] = c;
                return;
            }
            Debug.Log($"[Construções] {quebrou} o {Itens.Nome(c.tipo)} {c.id}.");
            switch (c.tipo)
            {
                case Item.TabuasBarricada:
                    BarricadaDeTabuasQuebrou(k, c);
                    break;
                case Item.Estacas:
                    _lista.RemoveAt(k);
                    ItensNoMundo.Instancia?.Criar(Item.Madeira, c.pos, c.giro, 2);
                    ArmadilhaRpc(c.id, EfeitoQuebrou, c.pos + Vector3.up * 0.5f);
                    break;
                default:
                    Desmontou(k, c);
                    break;
            }
        }

        // do fim do Explodir (no anfitrião): a vida sai das construções no raio
        void DanoDaExplosaoNasConstrucoes(Vector3 centro, in ForcaDaExplosao f)
        {
            if (!IsServer || !IsSpawned || f.raio <= 0f) return;
            for (int k = _lista.Count - 1; k >= 0; k--)
            {
                var c = _lista[k];
                float mult = MultiplicadorDaExplosao(c);
                if (mult <= 0f) continue;
                float dx = c.pos.x - centro.x, dz = c.pos.z - centro.z;
                if (dx * dx + dz * dz > (f.raio + 8f) * (f.raio + 8f)) continue;
                float d = Vector3.Distance(PontoDaCaixa(c, centro), centro);
                if (d > f.raio) continue;
                float dano = Mathf.Lerp(RegrasDoLote2.DanoNoMeio, RegrasDoLote2.DanoNaBeira, d / f.raio) * mult;
                Debug.Log($"[Construções] A explosão tirou {Mathf.Min(dano, Mathf.Max(0f, c.valor)):0} do {Itens.Nome(c.tipo)} {c.id} (a {d:0.0} m).");
                Tirar(k, c, dano, "A explosão quebrou");
            }
        }

        /// <summary>
        /// Anfitrião (a invasão no papel): as construções do refúgio do lado do rumo (a ±60° dele, a partir do núcleo) perdem a
        /// fração da vida máxima, sem sumir (ficam com 1): só a mais do lado do rumo (qualquer tipo que o NPC bate) ou, com
        /// <paramref name="muroEPortao"/>, o muro e o portão mais do lado do rumo. Devolve a maior fração perdida (0..1) e se ela
        /// foi de um portão.
        /// </summary>
        internal float DanoNoPapel(Vector3 rumo, float fracao, bool muroEPortao, out bool eraPortao)
        {
            eraPortao = false;
            if (!IsServer || !IsSpawned || fracao <= 0f || !NucleoDoRefugio(out var n)) return 0f;
            rumo.y = 0f;
            if (rumo.sqrMagnitude < 0.01f) return 0f;
            int muro = -1, portao = -1, qualquer = -1;
            float angMuro = 61f, angPortao = 61f, angQualquer = 61f;
            for (int k = 0; k < _lista.Count; k++)
            {
                var c = _lista[k];
                if (!NpcBate(c) && c.tipo != Item.PortaoDeToras) continue;
                if (!NaArea(n, c.pos)) continue;
                var d = c.pos - n.pos;
                d.y = 0f;
                if (d.sqrMagnitude < 1f) continue;
                float ang = Vector3.Angle(d, rumo);
                if (ang < angQualquer) { angQualquer = ang; qualquer = k; }
                if (c.tipo == Item.MuroDeToras && ang < angMuro) { angMuro = ang; muro = k; }
                if (c.tipo == Item.PortaoDeToras && ang < angPortao) { angPortao = ang; portao = k; }
            }
            float maior = 0f;
            void Bater(int k, ref bool portaoMaior)
            {
                if (k < 0) return;
                var c = _lista[k];
                float max = MaximoDe(c);
                float antes = c.valor;
                c.valor = Mathf.Max(1f, c.valor - fracao * max);
                _batidaEm[c.id] = Time.time;
                _lista[k] = c;
                float perdeu = max > 0f ? (antes - c.valor) / max : 0f;
                Debug.Log($"[Construções] O papel tirou {antes - c.valor:0} do {Itens.Nome(c.tipo)} {c.id}.");
                if (perdeu > maior)
                {
                    maior = perdeu;
                    portaoMaior = c.tipo == Item.PortaoDeToras;
                }
            }
            if (muroEPortao)
            {
                if (muro < 0 && portao < 0) Bater(qualquer, ref eraPortao);
                Bater(muro, ref eraPortao);
                Bater(portao, ref eraPortao);
            }
            else Bater(qualquer, ref eraPortao);
            return maior;
        }

        /// <summary>Anfitrião (a invasão no papel): os muros e portões, as armadilhas e as torres na área do refúgio.</summary>
        internal static void ContarODoRefugio(out int muros, out int armadilhas, out int torres)
        {
            muros = armadilhas = torres = 0;
            var l = ListaPronta;
            if (l == null || !NucleoDoRefugio(out var n)) return;
            for (int i = 0; i < l.Count; i++)
            {
                var c = l[i];
                if (!NaArea(n, c.pos)) continue;
                if (c.tipo == Item.MuroDeToras || c.tipo == Item.PortaoDeToras) muros++;
                else if (Itens.EhArmadilha(c.tipo)) armadilhas++;
                else if (c.tipo == Item.TorreDeVigia) torres++;
            }
        }

        /// <summary>A construção do tipo mais perto do ponto, a ≤ raio (no plano). Qualquer máquina.</summary>
        internal static bool MaisPerto(Item tipo, Vector3 p, float raio, out Construcao c)
        {
            c = default;
            var l = ListaPronta;
            if (l == null) return false;
            float menor = raio * raio;
            bool achou = false;
            for (int i = 0; i < l.Count; i++)
            {
                if (l[i].tipo != tipo) continue;
                float dx = l[i].pos.x - p.x, dz = l[i].pos.z - p.z, d = dx * dx + dz * dz;
                if (d > menor) continue;
                menor = d;
                c = l[i];
                achou = true;
            }
            return achou;
        }

        /// <summary>Anfitrião (a ação 107): o ponto a 1 m da caixa da construção, do lado de <paramref name="de"/>.</summary>
        internal Vector3 UmMetroDa(Construcao c, Vector3 de)
        {
            var q = PontoDaCaixa(c, new Vector3(de.x, c.pos.y + 0.5f, de.z));
            var fora = new Vector3(de.x - q.x, 0f, de.z - q.z);
            if (fora.sqrMagnitude < 0.0001f) fora = Quaternion.Euler(0f, c.giro, 0f) * Vector3.forward;
            return q + fora.normalized * 1f;
        }

        // ------------------------------------------------------------------ o relatório (o InvasoesDoMundo)

        /// <summary>Anfitrião: a invasão na vista começou; as perdas das construções passam a contar.</summary>
        internal void ComecarAContarAsPerdas()
        {
            _perdasNaInvasao.Clear();
            _contandoPerdas = true;
        }

        /// <summary>Anfitrião: a invasão acabou: a construção que mais perdeu (a fração da máxima, 0..1) e se era um portão.</summary>
        internal void PararDeContarAsPerdas(out float perdido, out bool portao)
        {
            perdido = 0f;
            portao = false;
            foreach (var p in _perdasNaInvasao.Values)
            {
                float f = p.max > 0f ? Mathf.Clamp01(p.perdido / p.max) : 0f;
                if (f <= perdido) continue;
                perdido = f;
                portao = p.portao;
            }
            _perdasNaInvasao.Clear();
            _contandoPerdas = false;
        }
    }
}
