using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Moradores;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O soco, a arma branca e o tiro nos moradores do bunker (29/11/2026, a pedido: "a gente não deve dar dano nos NPC do
    /// nosso bunker, mas seria interessante ter a animação do soco por exemplo, eles tendo reação de dor, e falando para parar
    /// ou melhor não fazer isso"). O corpo do morador fica na camada que os raios não pegam (a cápsula dele é só para andar);
    /// aqui o raio é conferido à parte contra uma cápsula em volta dele (dos pés à cabeça), como as rodas dos carros. Pegou:
    /// o som do golpe aqui, e o anfitrião faz o resto (<see cref="CorpoDoMorador.PedirApanhou"/>): o tranco de dor, o gemido e
    /// o pedido para parar. Ninguém perde vida.
    /// </summary>
    public partial class ArmaJogador
    {
        const float RaioDoMorador = 0.3f, PesDoMorador = 0.25f, CabecaDoMorador = 1.7f;

        /// <summary>
        /// O morador no raio: a distância ao longo dele até a cápsula do morador mais perto (o raio da cápsula mais
        /// <paramref name="folga"/>: a grossura do golpe), ou infinito.
        /// </summary>
        static float MoradorNoRaio(Vector3 origem, Vector3 dir, float alcance, float folga, out CorpoDoMorador quem)
        {
            quem = null;
            float melhor = float.PositiveInfinity;
            var fim = origem + dir * alcance;
            foreach (var m in CorpoDoMorador.Todos)
            {
                if (m == null || !m.IsSpawned) continue;
                var p = m.transform.position;
                if ((p - origem).sqrMagnitude > (alcance + 2f) * (alcance + 2f)) continue;
                PontosMaisPertos(origem, fim, p + Vector3.up * PesDoMorador, p + Vector3.up * CabecaDoMorador, out float s, out float distancia);
                if (distancia > RaioDoMorador + folga) continue;
                float d = s * alcance;
                if (d < melhor)
                {
                    melhor = d;
                    quem = m;
                }
            }
            return melhor;
        }

        // os pontos mais perto entre dois segmentos (p1-q1 e p2-q2): 's' é a fração no primeiro, e a distância entre eles
        static void PontosMaisPertos(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out float s, out float distancia)
        {
            Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
            float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r);
            float t;
            if (a <= 1e-6f) { s = 0f; t = Mathf.Clamp01(f / Mathf.Max(e, 1e-6f)); }
            else
            {
                float c = Vector3.Dot(d1, r);
                if (e <= 1e-6f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                else
                {
                    float b = Vector3.Dot(d1, d2), den = a * e - b * b;
                    s = den > 1e-6f ? Mathf.Clamp01((b * f - c * e) / den) : 0f;
                    t = (b * s + f) / e;
                    if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                    else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - c) / a); }
                }
            }
            distancia = Vector3.Distance(p1 + d1 * s, p2 + d2 * t);
        }

        // o golpe (o soco ou a arma branca) pegou o morador: o som aqui, e o anfitrião faz a reação
        void GolpeNoMorador(CorpoDoMorador m, Vector3 ponto, bool faca)
        {
            Efeitos.Som(faca ? Efeitos.GolpeDaArma(NaMao) : Efeitos.SocoCarne, ponto, faca ? 0.9f : 0.8f, false);
            _marcaAte = Time.time + 0.18f;
            _marcaNaCabeca = false;
            m.PedirApanhou(true);
            rede.AnunciarPancada(ponto, true);
        }

        // o tiro pegou o morador: para nele (como no Capitão: sem sangue), e o anfitrião faz a reação
        JogadorRede.Impacto TiroNoMorador(CorpoDoMorador m, Vector3 ponto, Vector3 normal)
        {
            _marcaAte = Time.time + 0.18f;
            m.PedirApanhou(false);
            return new JogadorRede.Impacto { tipo = JogadorRede.TipoDeAcerto.Outro, ponto = ponto, normal = normal };
        }
    }
}
