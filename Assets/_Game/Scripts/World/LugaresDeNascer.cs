using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// As regiões do lugar de nascer (10/12/2026, a etapa 2 do Docs/32-Os-Dois-Modos-e-o-Mapa.md, a pedido do Pedro: "uma nova
    /// tela, onde vai aparecer o local de spawn que você deseja... o mapa seria dividido em regiões e a região escolhida daria
    /// um spawn aleatório"). Cada região sorteia um ponto do mapa sem perigo: em terra (fora da água e das ilhas), longe das
    /// bases (Fort Crowley, a pedreira, o laboratório da ilha), num chão sem barranco; nas cidades, na rua (fora dos lotes).
    /// A tela é a <see cref="Player.TelaDoLugarDeNascer"/>; tudo aqui é no espaço do mapa (<see cref="OrigemDeLakewood"/>).
    /// </summary>
    public static class LugaresDeNascer
    {
        public enum Tipo : byte { Cidade, Mata, BeiraDoLago }

        public sealed class Regiao
        {
            public string nome, descricao;
            public Tipo tipo;
            /// <summary>A cidade do mapa (as regiões de cidade).</summary>
            public string cidade;
            /// <summary>A caixa do sorteio no mapa (as matas).</summary>
            public Rect caixa;
        }

        public static readonly Regiao[] Todas =
        {
            new Regiao { nome = "Woodcreek", descricao = "a vila florestal do nordeste", tipo = Tipo.Cidade, cidade = "Woodcreek" },
            new Regiao { nome = "Lakewood", descricao = "a cidade principal, no sudeste", tipo = Tipo.Cidade, cidade = "Lakewood" },
            new Regiao { nome = "Riverside", descricao = "a cidade turística do noroeste", tipo = Tipo.Cidade, cidade = "Riverside" },
            new Regiao { nome = "Fairview", descricao = "a cidade agrícola do oeste", tipo = Tipo.Cidade, cidade = "Fairview" },
            new Regiao { nome = "Sullivan Farms", descricao = "as fazendas do sudoeste", tipo = Tipo.Cidade, cidade = "Sullivan Farms" },
            new Regiao { nome = "Matas do norte", descricao = "a floresta do norte do lago", tipo = Tipo.Mata, caixa = new Rect(400f, 7000f, 11200f, 2700f) },
            new Regiao { nome = "Matas do sul", descricao = "a floresta do sul do lago", tipo = Tipo.Mata, caixa = new Rect(400f, 300f, 11200f, 2500f) },
            new Regiao { nome = "Beira do lago", descricao = "as margens do reservatório", tipo = Tipo.BeiraDoLago },
        };

        // (10/12/2026, a Parte B do Docs/32: Mapa, Chao, Seguro e PertoDeUmaCidade passam a internal, para o sorteio dos
        // acampamentos da mata, AcampamentosDaMata)
        internal static MapaDeLakewood Mapa => LakewoodNaCena.Instancia != null ? LakewoodNaCena.Instancia.Mapa : null;
        internal static ChaoDeLakewood Chao => LakewoodNaCena.Instancia != null ? LakewoodNaCena.Instancia.ChaoNoMapa : null;

        /// <summary>(10/12/2026, a Parte B) O AcampamentosDaMata põe: verdadeiro se o ponto (no espaço do MAPA) está a menos de 80 m de
        /// um acampamento da mata. (11/12/2026, a Parte C, lote 1) Uma lista: quem põe guarda o delegate e tira o mesmo; o
        /// sorteio pula o ponto se algum devolver verdadeiro. Zerada no SubsystemRegistration.</summary>
        internal static readonly List<System.Func<Vector2, bool>> Evitar = new List<System.Func<Vector2, bool>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarOEvitar() => Evitar.Clear();

        // algum dos que evitam pede para pular o ponto
        static bool Evitado(Vector2 p)
        {
            for (int i = 0; i < Evitar.Count; i++)
                if (Evitar[i] != null && Evitar[i](p)) return true;
            return false;
        }

        /// <summary>As regiões já podem sortear (o Lakewood com o chão).</summary>
        public static bool Prontas => Mapa != null && Chao != null;

        static CidadeDoMapa Cidade(string nome)
        {
            var mapa = Mapa;
            if (mapa == null) return null;
            foreach (var c in mapa.cidades) if (c != null && c.nome == nome) return c;
            return null;
        }

        /// <summary>Onde vai o nome da região no mapa (no espaço do mapa).</summary>
        public static Vector2 Centro(int regiao)
        {
            var r = Todas[Mathf.Clamp(regiao, 0, Todas.Length - 1)];
            var mapa = Mapa;
            switch (r.tipo)
            {
                case Tipo.Cidade:
                    var c = Cidade(r.cidade);
                    return c != null ? c.centro : Vector2.zero;
                case Tipo.Mata:
                    return r.caixa.center;
                default:
                    if (mapa == null) return Vector2.zero;
                    int l = mapa.LagoPrincipal();
                    return l >= 0 ? MapaDeLakewood.CentroDe(mapa.lagos[l].contorno) : mapa.Meio;
            }
        }

        /// <summary>
        /// Sorteia o ponto (no mapa, com a altura do chão) da região. Falso se nenhuma das tentativas deu um lugar seguro.
        /// </summary>
        public static bool Sortear(int regiao, System.Random acaso, out Vector3 noMapa)
        {
            noMapa = default;
            var mapa = Mapa;
            var chao = Chao;
            if (mapa == null || chao == null || regiao < 0 || regiao >= Todas.Length) return false;
            var r = Todas[regiao];
            List<Vector2> contorno = null, lago = null;
            Rect caixa = r.caixa;
            Vector2 meioDoLago = default;
            if (r.tipo == Tipo.Cidade)
            {
                var c = Cidade(r.cidade);
                if (c == null || c.contorno == null || c.contorno.Count < 3) return false;
                contorno = c.contorno;
                caixa = Caixa(contorno);
            }
            else if (r.tipo == Tipo.BeiraDoLago)
            {
                int l = mapa.LagoPrincipal();
                if (l < 0) return false;
                lago = mapa.lagos[l].contorno;
                if (lago == null || lago.Count < 3) return false;
                meioDoLago = MapaDeLakewood.CentroDe(lago);
            }
            for (int t = 0; t < 600; t++)
            {
                Vector2 p;
                if (r.tipo == Tipo.BeiraDoLago)
                {
                    // um ponto da margem, para fora do lago, a 60 a 200 m da beira
                    int i = acaso.Next(lago.Count);
                    var a = lago[i];
                    var b = lago[(i + 1) % lago.Count];
                    var naBeira = Vector2.Lerp(a, b, (float)acaso.NextDouble());
                    var fora = naBeira - meioDoLago;
                    if (fora.sqrMagnitude < 1f) continue;
                    p = naBeira + fora.normalized * Mathf.Lerp(60f, 200f, (float)acaso.NextDouble());
                }
                else p = new Vector2(Mathf.Lerp(caixa.xMin, caixa.xMax, (float)acaso.NextDouble()), Mathf.Lerp(caixa.yMin, caixa.yMax, (float)acaso.NextDouble()));
                if (!Seguro(mapa, chao, p)) continue;
                if (Evitado(p)) continue;   // (10/12/2026, a Parte B: longe dos acampamentos da mata; 11/12/2026: a lista)
                switch (r.tipo)
                {
                    case Tipo.Cidade:
                        // dentro da cidade, na rua: fora dos lotes (as casas, as lojas e os quintais)
                        if (!Linhas.Dentro(p, contorno) || chao.LoteEm(p.x, p.y, 2f) != null) continue;
                        break;
                    case Tipo.Mata:
                        var cob = mapa.CoberturaEm(p.x, p.y);
                        if (cob != Cobertura.Mata && cob != Cobertura.Campo) continue;
                        if (PertoDeUmaCidade(mapa, p, 250f)) continue;
                        break;
                    default:
                        // a beira do lago de verdade: a água a menos de 220 m (e não a de um rio)
                        float d = chao.DistanciaDaAgua(p.x, p.y, 260f, out _);
                        if (d < 25f || d > 220f || PertoDeUmaCidade(mapa, p, 0f)) continue;
                        break;
                }
                noMapa = new Vector3(p.x, chao.Altura(p.x, p.y), p.y);
                return true;
            }
            return false;
        }

        // em terra (fora da água e das ilhas), dentro do mapa, longe das bases e sem barranco
        internal static bool Seguro(MapaDeLakewood mapa, ChaoDeLakewood chao, Vector2 p)
        {
            if (p.x < 200f || p.y < 200f || p.x > mapa.largura - 200f || p.y > mapa.comprimento - 200f) return false;
            if (chao.Agua(p.x, p.y, out _, 8f)) return false;
            foreach (var ilha in mapa.ilhas)
                if (ilha != null && ilha.contorno != null && ilha.contorno.Count >= 3 && Linhas.Dentro(p, ilha.contorno)) return false;
            foreach (var l in mapa.lugares)
            {
                if (l == null) continue;
                float longe = l.tipo switch
                {
                    TipoDeLugarDoMapa.BaseMilitar => 700f,
                    TipoDeLugarDoMapa.Pedreira => 450f,
                    TipoDeLugarDoMapa.Laboratorio => 350f,
                    _ => -1f,
                };
                if (longe > 0f && Vector2.Distance(p, l.ponto) < l.raio + longe) return false;
            }
            // sem barranco: a 3 m para cada lado, o chão muda menos de 1,5 m
            float h = chao.Altura(p.x, p.y);
            if (Mathf.Abs(chao.Altura(p.x + 3f, p.y) - h) > 1.5f || Mathf.Abs(chao.Altura(p.x - 3f, p.y) - h) > 1.5f ||
                Mathf.Abs(chao.Altura(p.x, p.y + 3f) - h) > 1.5f || Mathf.Abs(chao.Altura(p.x, p.y - 3f) - h) > 1.5f) return false;
            // (11/12/2026, a Parte C, lote 1) fora dos lugares da Parte C com o SemNascer (as fazendas, 150 m; o Teste, 50 m). Vale
            // sempre (é físico), também para o sorteio dos acampamentos da mata. (11/12/2026, a revisão do C1: todos os lugares,
            // cada um com a folga dele; o LugarEm devolvia só o primeiro, e um lugar sem o SemNascer na frente, o sítio, escondia
            // o Teste que vem depois dele no registro)
            if (chao != null)
            {
                var lugares = chao.Lugares;
                for (int i = 0; i < lugares.Count; i++)
                {
                    var lc = lugares[i];
                    if (!lc.Ativo || !lc.SemNascer) continue;
                    // (11/12/2026, o T1: o raio que cobre a caixa inteira com a folga, os cantos também; com o Raio + a folga,
                    // um ponto no canto da caixa + folga passava)
                    float r = new Vector2(lc.MeiaCaixa.x + lc.FolgaDeNascer, lc.MeiaCaixa.y + lc.FolgaDeNascer).magnitude;
                    if ((p - lc.Centro).sqrMagnitude > r * r) continue;
                    if (lc.Dentro(p, lc.FolgaDeNascer)) return false;
                }
            }
            return true;
        }

        internal static bool PertoDeUmaCidade(MapaDeLakewood mapa, Vector2 p, float folga)
        {
            foreach (var c in mapa.cidades)
            {
                if (c == null || c.contorno == null || c.contorno.Count < 3) continue;
                if (Linhas.Dentro(p, c.contorno)) return true;
                if (folga > 0f && Linhas.Distancia(p, c.contorno, true) < folga) return true;
            }
            return false;
        }

        static Rect Caixa(List<Vector2> pontos)
        {
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            foreach (var v in pontos)
            {
                x0 = Mathf.Min(x0, v.x); z0 = Mathf.Min(z0, v.y);
                x1 = Mathf.Max(x1, v.x); z1 = Mathf.Max(z1, v.y);
            }
            return Rect.MinMaxRect(x0, z0, x1, z1);
        }
    }
}
