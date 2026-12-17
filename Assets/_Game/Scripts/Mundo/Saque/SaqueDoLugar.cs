using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: a seção 8.1 do projeto) O saque dos baús e dos caixotes dos lugares (as
    /// fazendas; depois, a base militar, a usina e o rival): as unidades 1010–1013 (<see cref="PontoDeMovel.Fazenda"/>), o
    /// sorteio do que vai dentro de uma caixa, a chave dela (pela posição, o molde da chave do lixo) e o gancho do fator das
    /// armas (o lote 2 põe a exceção da base militar). Puro e seguro em várias threads.
    ///  - o que vai dentro: o "dentro" da regra da unidade (<see cref="CatalogoDoSaque.RegraDaLoja"/> com o cômodo "caixa"),
    ///    com as chances da unidade (<see cref="CatalogoDoSaque.ChancesDa"/>) e o mesmo caminho do item do
    ///    <see cref="SaqueDaObra"/> (a raridade, a de baixo se nada dela couber, o fator das armas e da munição reais com um
    ///    sorteio à parte, a pilha, o desgaste e o pente);
    ///  - só o que cabe na caixa de verdade (o fundo dela, deitado ou girado: o rifle de 1 m não entra no baú);
    ///  - o baú leva de 3 a 6 itens, o caixote de 2 a 4;
    ///  - os cartuchos 12 da fazenda: cada baú da unidade Fazenda tem 15% de 1 caixa de Municao12 (6 a 18 balas, a quantidade do
    ///    catálogo), à parte da regra (a fazenda não tem munição nas gavetas); o caixote, não.
    /// </summary>
    public static class SaqueDoLugar
    {
        /// <summary>As formas da caixa (<see cref="PontoDeCaixa.Forma"/>).</summary>
        public const byte Bau = 0, Caixote = 1;
        /// <summary>
        /// (12/12/2026, a Parte C, lote 3: o F10b) O caixote de armas do comando do Fort Crowley (o S5): o caixote verde comprido
        /// com as alças (o modelo é do Loot.CaixoteDeArmas), com o sorteio próprio (<see cref="SortearOCaixoteDeArmas"/>).
        /// </summary>
        public const byte CaixoteDeArmas = 2;

        /// <summary>O fundo de dentro (largura em x, altura, fundo em z; m), onde o item tem de caber.</summary>
        public static readonly Vector3 DentroDoBau = new Vector3(0.92f, 0.48f, 0.47f), DentroDoCaixote = new Vector3(0.64f, 0.44f, 0.39f);

        /// <summary>
        /// (F10b) O fundo do caixote de armas (1,3 × 0,42 × 0,36 m; o projeto dizia 0,32 de fundo, mas o rifle tem 0,318 de largura
        /// e, com a folga de 1 cm de cada lado, não cabia) e o tamanho dele por fora (o gatilho da CaixaNaMira e o modelo).
        /// </summary>
        public static readonly Vector3 DentroDoCaixoteDeArmas = new Vector3(1.3f, 0.42f, 0.36f), TamanhoDoCaixoteDeArmas = new Vector3(1.42f, 0.5f, 0.46f);

        /// <summary>
        /// (F10b) Os números do saque do forte (os mesmos do RegrasDoLote3, que mora no Assembly-CSharp: o Mundo não o vê; a conferência
        /// do carregar, no Loot.CaixoteDeArmas, loga se eles se desencontrarem): o fator das armas reais no comando (1014), a chance da
        /// arma no caixote de armas e a chance de a caixa do forte (1011 e 1014) abrir vazia.
        /// </summary>
        public const float FatorDasArmasDoComando = 5f, ChanceDaArmaNoCaixote = 0.5f, ChanceDaCaixaVazia = 0.25f;

        /// <summary>A chance dos cartuchos 12 num baú da fazenda.</summary>
        public const float ChanceDosCartuchos = 0.15f;

        /// <summary>Quantos itens a caixa leva (o baú de 3 a 6; o caixote de 2 a 4).</summary>
        public static (int min, int max) QuantosNa(byte forma) => QuantosNa(forma, 0);

        /// <summary>
        /// (F10b) Quantos itens pela forma e pela unidade: o dobro na base militar e no comando do forte (1011 e 1014: o caixote de 4
        /// a 8, o baú de 6 a 12). O caixote de armas tem o sorteio dele (não passa por aqui).
        /// </summary>
        public static (int min, int max) QuantosNa(byte forma, int unidade)
        {
            var (min, max) = forma == Caixote ? (2, 4) : (3, 6);
            return EmDobro(unidade) ? (min * 2, max * 2) : (min, max);
        }

        /// <summary>(F10b) As unidades do forte (1011 e 1014): o saque em dobro e a caixa que abre vazia.</summary>
        public static bool EmDobro(int unidade) => unidade == PontoDeMovel.Militar || unidade == PontoDeMovel.MilitarForte;

        /// <summary>A grade da tela do saque (o baú 6 × 4, o caixote 5 × 3; o caixote de armas 7 × 3: a sniper ocupa 7 × 2).</summary>
        public static Vector2Int GradeDa(byte forma) =>
            forma == CaixoteDeArmas ? new Vector2Int(7, 3) : forma == Caixote ? new Vector2Int(5, 3) : new Vector2Int(6, 4);

        /// <summary>O título da tela do saque ("o baú da fazenda", "o caixote de ferramentas"; nos outros lugares, "o baú").</summary>
        public static string NomeDaCaixa(int unidade, byte forma) =>
            forma == CaixoteDeArmas ? "o caixote de armas"   // (F10b)
            : unidade == PontoDeMovel.Fazenda ? (forma == Caixote ? "o caixote de ferramentas" : "o baú da fazenda")
            : forma == Caixote ? "o caixote" : "o baú";

        /// <summary>
        /// O fator das armas de fogo e da munição reais de cada unidade, por cima do <see cref="CatalogoDoSaque.FatorDe"/> (1:
        /// como em todo o mapa). O ponto onde o lote 2 põe a exceção da base militar (Fort Crowley).
        /// </summary>
        public static float FatorDasArmas(int unidade) => unidade == PontoDeMovel.MilitarForte ? FatorDasArmasDoComando : 1f;   // (F10b: o comando do forte, 5)

        /// <summary>A chave da caixa pela posição dela no MAPA (meio metro; o molde do ChaveDoLixo): a mesma em todas as máquinas.</summary>
        public static int ChaveDaCaixa(Vector2 mapa) => ((int)(mapa.x * 2) << 16) | ((int)(mapa.y * 2) & 0xffff);

        /// <summary>O que a caixa da unidade aceita (o "dentro" da regra "caixa"); Nenhuma fora das unidades dos lugares.</summary>
        public static EspecieDoSaque AceitaNaCaixa(int unidade)
        {
            var r = CatalogoDoSaque.RegraDaLoja(unidade, "caixa");
            return r != null ? r.dentro : EspecieDoSaque.Nenhuma;
        }

        /// <summary>
        /// O sorteio de uma caixa inteira (o que o anfitrião põe dentro dela ao abrir): quantos pela forma, os itens pela regra da
        /// unidade e, no baú da fazenda, os cartuchos 12 à parte. A mesma semente dá a mesma caixa.
        /// </summary>
        public static void SortearACaixa(int unidade, byte forma, int semente, List<ItemDoSaque> saida)
        {
            if (saida == null) return;
            // (F10b) a caixa do forte que abre vazia (25%, pela semente: a mesma em todas as máquinas) e o caixote de armas
            if (AbreVazia(unidade, semente)) return;
            if (forma == CaixoteDeArmas)
            {
                SortearOCaixoteDeArmas(semente, saida);
                return;
            }
            var rng = new Sorteio(Sorteio.Misturar((ulong)(uint)semente ^ ((ulong)forma << 40) ^ 0xCA1A_D0B0_0000_0000UL));
            var (min, max) = QuantosNa(forma, unidade);
            int n = rng.Entre(min, max + 1);
            Sortear(unidade, semente, n, forma == Caixote ? DentroDoCaixote : DentroDoBau, saida);
            if (forma == Bau && unidade == PontoDeMovel.Fazenda && rng.Chance(ChanceDosCartuchos))
            {
                var c = DoCatalogo("Municao12");
                if (c != null) saida.Add(Item(rng, c, unidade));
            }
        }

        /// <summary>'quantos' itens da regra "caixa" da unidade (no fundo do baú), em 'saida'.</summary>
        public static void Sortear(int unidade, int semente, int quantos, List<ItemDoSaque> saida) =>
            Sortear(unidade, semente, quantos, DentroDoBau, saida);

        /// <summary>'quantos' itens da regra "caixa" da unidade que cabem em 'dentro', em 'saida'.</summary>
        public static void Sortear(int unidade, int semente, int quantos, Vector3 dentro, List<ItemDoSaque> saida)
        {
            var aceita = AceitaNaCaixa(unidade);
            if (aceita == EspecieDoSaque.Nenhuma || quantos <= 0 || saida == null) return;
            var chances = CatalogoDoSaque.ChancesDa(unidade);
            var rng = new Sorteio(Sorteio.Misturar(((ulong)(uint)semente << 16) ^ (ulong)(uint)unidade ^ 0x5A0E_CA1A_0000UL));
            // o sorteio à parte das armas e da munição reais (o molde do SaqueDaObra): mudar o fator não muda o resto da caixa
            ulong sal = Sorteio.Misturar(((ulong)(uint)semente << 24) ^ (ulong)(uint)unidade ^ 0xA2A5_EA15_0000_0000UL);
            var cabem = new List<CatalogoDoSaque.Item>();
            for (int k = 0; k < quantos; k++)
            {
                int r = Raridade(rng, chances);
                CatalogoDoSaque.Item esc = null;
                // sem nada da raridade que caiba e que a caixa aceite, a de baixo
                for (; r >= 0 && esc == null; r--)
                {
                    Juntar(r, aceita, dentro, true, cabem);
                    if (cabem.Count > 0) esc = cabem[rng.Entre(0, cabem.Count)];
                }
                if (esc == null) continue;
                float fator = CatalogoDoSaque.FatorDe(esc);
                if (fator < 1f)
                {
                    fator = Mathf.Min(1f, fator * FatorDasArmas(unidade));
                    var r2 = new Sorteio(Sorteio.Misturar(sal ^ ((ulong)(uint)k << 20)));
                    if (!r2.Chance(fator))
                    {
                        var outro = OutroSemArmas(r2, (int)esc.raridade, aceita, dentro, cabem);
                        if (outro != null) esc = outro;
                    }
                }
                saida.Add(Item(rng, esc, unidade));
            }
        }

        // a raridade pelas chances da unidade (o molde do SaqueDaObra.Colocar)
        static int Raridade(Sorteio rng, float[] chances)
        {
            float x = rng.Fracao();
            int r = 0;
            for (; r < 4; r++)
            {
                x -= chances[r];
                if (x < 0f) break;
            }
            return r;
        }

        // os itens da raridade que a caixa aceita e que cabem nela (sem as armas e a munição reais, com 'comArmas' falso)
        static void Juntar(int raridade, EspecieDoSaque aceita, Vector3 dentro, bool comArmas, List<CatalogoDoSaque.Item> saida)
        {
            saida.Clear();
            foreach (var c in CatalogoDoSaque.DaRaridade((Raridade)raridade))
            {
                if ((c.especie & aceita) == 0) continue;
                if (!comArmas && CatalogoDoSaque.FatorDe(c) < 1f) continue;
                if (!SaqueDaObra.Cabe(c.tamanho, dentro, out _)) continue;
                saida.Add(c);
            }
        }

        // outro item, sem as armas e a munição reais: da raridade de baixo (e das outras de baixo), ou, sem nenhum, da mesma e
        // das de cima (o molde do SaqueDaObra.OutroNoLugar)
        static CatalogoDoSaque.Item OutroSemArmas(Sorteio rng, int raridade, EspecieDoSaque aceita, Vector3 dentro, List<CatalogoDoSaque.Item> lista)
        {
            for (int passo = 0; passo < 5; passo++)
            {
                int r = passo < raridade ? raridade - 1 - passo : passo;
                if (r < 0 || r > 4) continue;
                Juntar(r, aceita, dentro, false, lista);
                if (lista.Count > 0) return lista[rng.Entre(0, lista.Count)];
            }
            return null;
        }

        // o item com a pilha e o estado (o molde do SaqueDaObra.Item, sem o lugar no móvel)
        static ItemDoSaque Item(Sorteio rng, CatalogoDoSaque.Item esc, int unidade)
        {
            var it = new ItemDoSaque
            {
                item = esc.numero, nome = esc.nome, raridade = esc.raridade, ponto = -1, peca = -1, lugar = -1,
                tamanho = esc.tamanho, qtd = rng.Entre(esc.min, esc.max + 1), comodo = "caixa", unidade = unidade,
            };
            if ((esc.especie & (EspecieDoSaque.ArmaCurta | EspecieDoSaque.ArmaLonga)) != 0)
            {
                var (a, b) = CatalogoDoSaque.DesgasteDaArma(esc.raridade);
                it.desgaste = rng.Entre(a, b + 1);
                it.pente = rng.Entre(0f, CatalogoDoSaque.PenteMaximo);
            }
            else if ((esc.especie & (EspecieDoSaque.Faca | EspecieDoSaque.Machado)) != 0)
                it.desgaste = rng.Entre(CatalogoDoSaque.DesgasteDaBranca.min, CatalogoDoSaque.DesgasteDaBranca.max + 1);
            return it;
        }

        // ------------------------------------------------------------------ (12/12/2026, a Parte C, lote 3: o F10b) o forte

        /// <summary>A caixa do forte (1011 e 1014) abre vazia: 25%, pela semente da chave (o mesmo em todas as máquinas).</summary>
        public static bool AbreVazia(int unidade, int semente) =>
            EmDobro(unidade) && new Sorteio(Sorteio.Misturar(((ulong)(uint)semente << 12) ^ 0x7A21_0E5A_C0FE_0000UL)).Chance(ChanceDaCaixaVazia);

        /// <summary>
        /// O caixote de armas (sem a regra da caixa vazia: quem chama confere antes): com chance 0,5, UMA arma real (as do catálogo de
        /// espécie ArmaCurta ou ArmaLonga que não são de sucata e que cabem no fundo dele, pesadas pelas chances da raridade de todo o
        /// mapa) e, sempre, 1 ou 2 caixas da munição dela (a munição sai também sem a arma: a da arma sorteada). A mesma semente dá o
        /// mesmo caixote. Puro.
        /// </summary>
        public static void SortearOCaixoteDeArmas(int semente, List<ItemDoSaque> saida)
        {
            if (saida == null) return;
            var rng = new Sorteio(Sorteio.Misturar(((ulong)(uint)semente << 8) ^ 0xA2A5_CA1A_0E5A_0002UL));
            var arma = ArmaDoCaixote(rng);
            if (arma == null) return;
            if (rng.Chance(ChanceDaArmaNoCaixote)) saida.Add(Item(rng, arma, PontoDeMovel.MilitarForte));
            var municao = DoCatalogo(MunicaoDa(arma.nome));
            if (municao == null) return;
            int caixas = rng.Entre(1, 3);
            for (int k = 0; k < caixas; k++) saida.Add(Item(rng, municao, PontoDeMovel.MilitarForte));
        }

        /// <summary>A munição de cada arma real (o nome no catálogo): a pistola e a submetralhadora 9 mm, a espingarda 12, o rifle 5,56 e a sniper 7,62.</summary>
        public static string MunicaoDa(string arma) => arma switch
        {
            "Pistola" or "Submetralhadora" => "Municao9mm",
            "Espingarda" => "Municao12",
            "Rifle" => "Municao556",
            "Sniper" => "Municao762",
            _ => "Municao9mm",
        };

        /// <summary>As armas reais do catálogo (de fogo, sem as de sucata), na ordem do catálogo, em 'saida'.</summary>
        public static void ArmasReais(List<CatalogoDoSaque.Item> saida)
        {
            saida.Clear();
            foreach (var c in CatalogoDoSaque.Itens)
                if ((c.especie & (EspecieDoSaque.ArmaCurta | EspecieDoSaque.ArmaLonga)) != 0 && !c.nome.Contains("Sucata")) saida.Add(c);
        }

        // a arma do caixote: entre as reais que cabem nele, pelo peso da raridade (as Chances de todo o mapa)
        static CatalogoDoSaque.Item ArmaDoCaixote(Sorteio rng)
        {
            var armas = new List<CatalogoDoSaque.Item>(6);
            ArmasReais(armas);
            float total = 0f;
            for (int i = armas.Count - 1; i >= 0; i--)
            {
                if (!SaqueDaObra.Cabe(armas[i].tamanho, DentroDoCaixoteDeArmas, out _)) armas.RemoveAt(i);
                else total += CatalogoDoSaque.Chances[(int)armas[i].raridade];
            }
            if (armas.Count == 0 || total <= 0f) return null;
            float x = rng.Fracao() * total;
            foreach (var a in armas)
            {
                x -= CatalogoDoSaque.Chances[(int)a.raridade];
                if (x < 0f) return a;
            }
            return armas[armas.Count - 1];
        }

        /// <summary>
        /// A conferência do carregar (o F10b loga): toda arma real do catálogo cabe no fundo do caixote de armas e a munição dela
        /// está no catálogo. O texto traz uma linha por arma (o tamanho, se cabe, a munição e o peso no sorteio).
        /// </summary>
        public static bool ConferirOCaixoteDeArmas(out string texto)
        {
            var armas = new List<CatalogoDoSaque.Item>(6);
            ArmasReais(armas);
            var sb = new System.Text.StringBuilder();
            bool tudo = armas.Count > 0;
            float total = 0f;
            foreach (var a in armas) total += CatalogoDoSaque.Chances[(int)a.raridade];
            foreach (var a in armas)
            {
                bool cabe = SaqueDaObra.Cabe(a.tamanho, DentroDoCaixoteDeArmas, out bool girado);
                var m = DoCatalogo(MunicaoDa(a.nome));
                tudo &= cabe && m != null;
                float peso = total > 0f ? CatalogoDoSaque.Chances[(int)a.raridade] / total : 0f;
                sb.Append($"\n  {a.nome} ({a.raridade}, {a.tamanho.x:0.000} × {a.tamanho.y:0.000} × {a.tamanho.z:0.000} m): ")
                  .Append(cabe ? (girado ? "cabe girada" : "cabe") : "NÃO CABE")
                  .Append($"; a munição {(m != null ? $"{m.nome} ({m.min}–{m.max})" : "FORA DO CATÁLOGO")}; {peso * 100f:0}% do sorteio");
            }
            texto = $"{armas.Count} armas reais, o fundo {DentroDoCaixoteDeArmas.x:0.00} × {DentroDoCaixoteDeArmas.y:0.00} × {DentroDoCaixoteDeArmas.z:0.00} m: "
                + (tudo ? "todas cabem" : "ALGUMA NÃO CABE") + sb;
            return tudo;
        }

        /// <summary>O item do catálogo pelo nome (a primeira entrada), ou null se ele não está no jogo.</summary>
        public static CatalogoDoSaque.Item DoCatalogo(string nome)
        {
            foreach (var c in CatalogoDoSaque.Itens)
                if (c.nome == nome) return c;
            return null;
        }
    }
}
