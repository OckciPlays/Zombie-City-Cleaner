using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D6b, a seção 8.2 do projeto) A invasão no papel: com ninguém a 250 m do núcleo na noite
    /// marcada, o InvasoesDoMundo deixa uma pendente e ela é resolvida aqui, na virada da hora (o UmaHora chama o
    /// <see cref="InvasaoNoPapel"/>). A conta é pura (<see cref="ResolverNoPapel"/>: a ação 102 chama 20 vezes e só loga):
    /// F = a força; D = 1,2 × guardas na base + 0,5 × os outros na base + min(2; 0,05 × muros e portões) + min(1; 0,1 × armadilhas)
    /// + 0,5 × torres; p(aguentou) = D / (D + F), entre 0,15 e 0,90 (sem ficha e sem muro: entraram).
    /// Aguentou: caem F × 0,4 ± 1 deles, 0 ou 1 ferido (−30), um guarda herói, a construção do rumo perde 10–30%. Entraram: 1 ou 2
    /// feridos (−40), 25% de um morto, F comidas levadas, o muro e o portão do rumo perdem 30–70% (nenhuma construção some).
    /// Aqui também o que o gerente lê do refúgio (os corpos, o grupo, a vida das fichas).
    /// </summary>
    public partial class RefugioDoMundo
    {
        /// <summary>O que a conta do papel lê do refúgio (puro).</summary>
        internal struct EntradaNoPapel
        {
            public int forca, guardas, outros, muros, armadilhas, torres;
        }

        /// <summary>O resultado da conta do papel (puro: quem aplica escolhe as fichas e as construções).</summary>
        internal struct ResultadoNoPapel
        {
            public float defesa, chance;
            public bool aguentou;
            public int mortosDeles, feridos, vidaDoFerido;
            public bool morto, heroi;
            /// <summary>A fração da vida máxima que a construção do rumo perde (e o portão também, quando entraram).</summary>
            public float fracaoDoMuro;
            public bool muroEPortao;
            public int comida;
        }

        const float FeridoAguentou = 30f, FeridoEntraram = 40f, ChanceDoMorto = 0.25f;

        /// <summary>A conta da invasão no papel (pura; o sorteio pelo r).</summary>
        internal static ResultadoNoPapel ResolverNoPapel(in EntradaNoPapel e, System.Random r)
        {
            int F = Mathf.Max(1, e.forca);
            float D = 1.2f * e.guardas + 0.5f * e.outros + Mathf.Min(2f, 0.05f * e.muros) + Mathf.Min(1f, 0.1f * e.armadilhas) + 0.5f * e.torres;
            var x = new ResultadoNoPapel { defesa = D, chance = D <= 0f ? 0f : Mathf.Clamp(D / (D + F), 0.15f, 0.90f) };
            x.aguentou = D > 0f && r.NextDouble() < x.chance;
            if (x.aguentou)
            {
                x.mortosDeles = Mathf.Clamp(Mathf.RoundToInt(F * 0.4f + (float)(r.NextDouble() * 2.0 - 1.0)), 0, F);
                x.feridos = r.Next(2);
                x.vidaDoFerido = (int)FeridoAguentou;
                x.heroi = e.guardas > 0;
                x.fracaoDoMuro = 0.10f + (float)r.NextDouble() * 0.20f;
                x.muroEPortao = false;
            }
            else
            {
                x.mortosDeles = r.Next(2);
                x.feridos = 1 + r.Next(2);
                x.vidaDoFerido = (int)FeridoEntraram;
                x.morto = r.NextDouble() < ChanceDoMorto;
                x.comida = F;
                x.fracaoDoMuro = 0.30f + (float)r.NextDouble() * 0.40f;
                x.muroEPortao = true;
            }
            if (e.guardas + e.outros == 0)
            {
                // (sem ninguém na base, ninguém se fere)
                x.feridos = 0;
                x.morto = false;
                x.heroi = false;
            }
            return x;
        }

        // a entrada de agora (as fichas na base e as construções do refúgio)
        EntradaNoPapel EntradaDeAgora(int forca)
        {
            var e = new EntradaNoPapel { forca = forca };
            var fichas = Fichas;
            for (int k = 0; fichas != null && k < fichas.Count; k++)
            {
                var f = fichas[k];
                if (f.estado != (byte)EstadoDoRecrutado.NaBase) continue;
                if (f.trabalho == (byte)TrabalhoDoRecrutado.Guarda) e.guardas++;
                else e.outros++;
            }
            ConstrucoesNoMundo.ContarODoRefugio(out e.muros, out e.armadilhas, out e.torres);
            return e;
        }

        // do UmaHora (no anfitrião, a cada hora inteira): a invasão pendente do gerente, se houver
        void InvasaoNoPapel(int h)
        {
            var inv = InvasoesDoMundo.Instancia;
            if (inv == null || !inv.PapelPendente || !ConstrucoesNoMundo.NucleoDoRefugio(out _)) return;
            if (!inv.PegarOPapel(out int forca, out var rumo, out int dia)) return;
            var rel = AplicarNoPapel(forca, rumo, h);
            inv.AcabouNoPapel(rel, dia);
            _avisosSoltos.Add("O clã atacou o refúgio de noite. Veja o caderno.");
        }

        /// <summary>Só no anfitrião (a ação 101): uma no papel agora, aplicada; o aviso já sai. Devolve o texto do log.</summary>
        internal string InvasaoNoPapelAgora(int forca)
        {
            var fichas = Fichas;
            if (fichas == null || _s == null || !_s.IsServer) return "Sem o refúgio na rede.";
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n)) return "Sem núcleo do refúgio.";
            int F = forca > 0 ? Mathf.Clamp(forca, 1, 12) : InvasoesDoMundo.Forca();
            var origem = InvasoesDoMundo.OrigemDaPedreira().rumo - n.pos;
            origem.y = 0f;
            VidaDosCorposNasFichas();
            var rel = AplicarNoPapel(F, origem.sqrMagnitude > 1f ? origem.normalized : Vector3.right, Mathf.FloorToInt(RegrasDaParteB.HorasAgora));
            VidaDasFichasNosCorpos();
            InvasoesDoMundo.Instancia?.Entregar(rel);
            AvisarTodos("O clã atacou o refúgio de noite. Veja o caderno.");
            return $"No papel: {(FimDaInvasao)rel.fim}, {rel.mortosDeles} deles caíram, {rel.comidaLevada} comidas levadas, {(rel.eraPortao != 0 ? "portão" : "muro")} −{rel.muroPerdido}%.";
        }

        /// <summary>Só no anfitrião (a ação 102): 20 contas do papel, sem aplicar nada; loga cada uma e devolve o resumo.</summary>
        internal string VinteNoPapel(int forca)
        {
            int F = forca > 0 ? Mathf.Clamp(forca, 1, 12) : InvasoesDoMundo.Forca();
            var e = EntradaDeAgora(F);
            var r = new System.Random(unchecked(Time.frameCount * 7919 + F));
            int aguentou = 0, mortos = 0, comida = 0, feridos = 0, morreu = 0;
            for (int i = 0; i < 20; i++)
            {
                var x = ResolverNoPapel(e, r);
                if (x.aguentou) aguentou++;
                mortos += x.mortosDeles;
                comida += x.comida;
                feridos += x.feridos;
                if (x.morto) morreu++;
                Debug.Log(System.FormattableString.Invariant(
                    $"[Invasão no papel] F {F}, D {x.defesa:0.0}, p {x.chance:0.00} → {(x.aguentou ? "Aguentou" : "Entraram")}; {x.feridos} feridos, {x.comida} comidas, {(x.muroEPortao ? "muro e portão" : "o do rumo")} −{x.fracaoDoMuro * 100f:0}%."));
            }
            string texto = $"20 no papel (F {F}; {e.guardas} guardas, {e.outros} outros, {e.muros} muros e portões, {e.armadilhas} armadilhas, {e.torres} torres): "
                           + $"aguentou {aguentou} ({aguentou * 5}%), {mortos} deles caíram, {feridos} feridos, {morreu} mortos, {comida} comidas levadas.";
            Debug.Log($"[Invasão no papel] {texto}");
            return texto;
        }

        // aplica uma conta do papel no refúgio (as fichas, a comida, as construções) e devolve o relatório NoPapel
        RelatorioDaInvasao AplicarNoPapel(int forca, Vector3 rumo, int h)
        {
            var e = EntradaDeAgora(forca);
            var r = new System.Random(unchecked(h * 92821 + forca * 31 + (int)proximoRecrutado));
            var x = ResolverNoPapel(e, r);
            int horaDoDia = ((h % 24) + 24) % 24;
            int dia = Mathf.FloorToInt(h / 24f);
            var rel = new RelatorioDaInvasao
            {
                dia = (ushort)Mathf.Clamp(dia, 0, ushort.MaxValue), hora = (byte)horaDoDia, como = (byte)ComoFoiAInvasao.NoPapel,
                fim = (byte)(x.aguentou ? FimDaInvasao.Aguentou : FimDaInvasao.Entraram), invasores = (byte)Mathf.Clamp(forca, 0, 255),
                mortosDeles = (byte)Mathf.Clamp(x.mortosDeles, 0, 255),
            };
            // as fichas: os feridos e o morto entre quem está na base; o herói entre os guardas
            var naBase = new List<int>();
            var guardas = new List<int>();
            var fichas = Fichas;
            for (int k = 0; fichas != null && k < fichas.Count; k++)
            {
                if (fichas[k].estado != (byte)EstadoDoRecrutado.NaBase) continue;
                naBase.Add(k);
                if (fichas[k].trabalho == (byte)TrabalhoDoRecrutado.Guarda) guardas.Add(k);
            }
            if (x.morto && naBase.Count > 0)
            {
                int i = r.Next(naBase.Count);
                int k = naBase[i];
                naBase.RemoveAt(i);
                guardas.Remove(k);
                var f = fichas[k];
                f.vida = 0;
                f.estado = (byte)EstadoDoRecrutado.Morto;
                f.voltaEm = RegrasDaParteB.HorasAgora;
                fichas[k] = f;
                _fomeExata.Remove(f.id);
                _camaDe.Remove(f.id);
                rel.morto = f.id;
                Debug.Log($"[Invasão no papel] {NomeDaFicha(f)} morreu na invasão (ficha {f.id}).");
            }
            for (int n = 0; n < x.feridos && naBase.Count > 0; n++)
            {
                int i = r.Next(naBase.Count);
                int k = naBase[i];
                naBase.RemoveAt(i);
                var f = fichas[k];
                f.vida = (byte)Mathf.Clamp(f.vida - x.vidaDoFerido, 1, 100);
                fichas[k] = f;
                if (n == 0) rel.ferido1 = f.id;
                else rel.ferido2 = f.id;
            }
            if (x.heroi && guardas.Count > 0) rel.heroi = fichas[guardas[r.Next(guardas.Count)]].id;
            // a comida
            int levada = 0;
            for (int i = 0; i < x.comida; i++)
            {
                if (!TirarComida(out _)) break;
                levada++;
            }
            rel.comidaLevada = (byte)Mathf.Clamp(levada, 0, 255);
            // as construções do rumo (nenhuma some)
            var c = ConstrucoesNoMundo.Instancia;
            if (c != null)
            {
                float perdido = c.DanoNoPapel(rumo, x.fracaoDoMuro, x.muroEPortao, out bool portao);
                rel.muroPerdido = (byte)Mathf.Clamp(Mathf.RoundToInt(perdido * 100f), 0, 100);
                rel.eraPortao = (byte)(portao ? 1 : 0);
            }
            Debug.Log(System.FormattableString.Invariant(
                $"[Invasão no papel] F {forca}, D {x.defesa:0.0}, p {x.chance:0.00} → {(x.aguentou ? "Aguentou" : "Entraram")}; {(rel.ferido1 != 0 ? 1 : 0) + (rel.ferido2 != 0 ? 1 : 0)} feridos, {levada} comidas, {(rel.eraPortao != 0 ? "portão" : "muro")} −{rel.muroPerdido}%."));
            return rel;
        }

        // ------------------------------------------------------------------ o que o gerente lê do refúgio (no anfitrião)

        /// <summary>O grupo dos corpos do refúgio (o aviso: um guarda viu um invasor).</summary>
        internal GrupoDeSobreviventes GrupoDoRefugio => _grupoDoRefugio;

        /// <summary>Os corpos do refúgio no mundo, pela ficha (só leitura).</summary>
        internal IReadOnlyDictionary<ushort, Sobrevivente> CorposDoRefugio => _corpos;

        /// <summary>A vida de cada ficha na base (a do corpo, se ele está no mundo). A saída é limpa antes.</summary>
        internal void VidaDasFichasNaBase(Dictionary<ushort, int> saida)
        {
            saida.Clear();
            var fichas = Fichas;
            for (int k = 0; fichas != null && k < fichas.Count; k++)
            {
                var f = fichas[k];
                if (f.estado != (byte)EstadoDoRecrutado.NaBase) continue;
                int vida = f.vida;
                if (_corpos.TryGetValue(f.id, out var s) && s != null && s.IsSpawned && !s.Morto) vida = Mathf.CeilToInt(s.vida);
                saida[f.id] = vida;
            }
        }

        /// <summary>A ficha está Morto (ou já saiu da lista).</summary>
        internal bool FichaMorta(ushort id) => !Ficha(id, out var f) || f.estado == (byte)EstadoDoRecrutado.Morto;
    }
}
