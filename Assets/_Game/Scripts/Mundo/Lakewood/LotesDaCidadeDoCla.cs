using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F0, o projeto 5.3, 9.1, 9.4 e 9.5) A cidade do clã na pedreira de Crowley ("Crowley
    /// Quarry"): os 8 lotes de casa no Degrau da cidade do lote 2 (a faixa k = 1 do Corte da cava, v de -27 a +21, u de -55 a
    /// +55), a rua de cascalho, a praça, as 2 escadas entre as faixas, a escada de serviço do rombo do alambrado norte e a placa.
    /// Tudo no quadro da cava (u para o norte, v para o oeste; o centro (11373; 8167), o giro 270): no mapa, x = 11373 - v e
    /// y = 8167 + u, pelo <see cref="ChaoDeLakewood.DoQuadroDaCava"/>. Puro e seguro em thread.
    /// Os lotes entram no TodosOsLotes pelo <see cref="LugaresDaParteC.LotesEmCodigo"/>, depois dos 2 da serraria e antes do lote
    /// de prova (o índice de cada casa é a chave do saque dela: a feira da onda 2 entra DEPOIS destes 8). Ficam fora do
    /// mapa.cidades (o povoamento das cidades não os vê); a obra só monta com a Parte C (o F11a).
    /// </summary>
    public static class LotesDaCidadeDoCla
    {
        /// <summary>Quantas casas (2 fileiras de 4) e o lado do lote (m, quadrado).</summary>
        public const int Casas = 8;
        public const float LadoDoLote = 20f;

        /// <summary>
        /// A casa no lote (o F11a, no ObrasDeLakewood.DaCasa da cidade do clã): 1 m dos lados, 2 m da frente e 2 m do fundo
        /// (sobram 18 × 16 m: só sobrados cabem).
        /// </summary>
        public const float LadosDaCasa = 1f, RecuoDaCasa = 2f, FundosDaCasa = 2f;

        /// <summary>A semente fixa da Casa h + 1 (h = 0 a 7) e a volta quando a planta não cabe (+0x100 por volta, até 7 voltas).</summary>
        public const int SementeDaCasa = 0x7C1A00, VoltaDaSemente = 0x100, VoltasDaSemente = 7;

        /// <summary>A casa do chefe (o h da Casa 4: a mais perto da praça), com a porta trancada e sem moradores.</summary>
        public const int CasaDoChefe = 3;
        /// <summary>A dica da porta da casa do chefe (o PortaTrancadaNaMira).</summary>
        public const string DicaDaCasaDoChefe = "Trancada por dentro. Alguém importante mora aqui.";

        /// <summary>O u do meio das casas de cada fileira (do sul para o norte) e o v de cada fileira.</summary>
        static readonly float[] _uDasCasas = { -44f, -24f, -4f, 16f };
        public const float VDaFileiraOeste = 10f, VDaFileiraLeste = -16f;
        /// <summary>O giro dos lotes (a convenção do LoteDoMapa): a fileira oeste de frente para o leste (-90), a leste para o oeste (+90).</summary>
        public const float GiroDaFileiraOeste = -90f, GiroDaFileiraLeste = 90f;

        /// <summary>A faixa k = 1 (o Degrau da cidade), no quadro da cava.</summary>
        public const float FaixaDeU = -55f, FaixaAteU = 55f, FaixaDeV = -27f, FaixaAteV = 21f;
        /// <summary>A rua de cascalho (6 m, ao longo de u).</summary>
        public const float RuaDeV = -6f, RuaAteV = 0f;
        /// <summary>A praça: a ponta norte da faixa, de u +26 a +55.</summary>
        public const float PracaDeU = 26f, PracaAteU = 55f;

        /// <summary>As 2 escadas (KitDaCidadeDoCla.Escada(4; 2,5)), em u = +47; a funda sobe da faixa funda para a cidade, a rasa da cidade para o pátio do clã (as duas sobem para -v).</summary>
        public const float EscadasEmU = 47f, AlturaDasEscadas = 4f, LarguraDasEscadas = 2.5f;
        /// <summary>(16/12/2026, o conserto do Play, TD1-1) O patamar depois do topo de cada escada (m): cobre a rampa de ~2 m da malha do chão.</summary>
        public const float PatamarDasEscadas = 2.6f;
        public static readonly Vector2 PeDaEscadaFunda = new Vector2(47f, 26.6f), TopoDaEscadaFunda = new Vector2(47f, 21f);
        public static readonly Vector2 PeDaEscadaRasa = new Vector2(47f, -21.4f), TopoDaEscadaRasa = new Vector2(47f, -27f);

        /// <summary>
        /// A escada de serviço do rombo do alambrado norte (o vão v +12…+16 é do KitDaPedreira, o F11a): no meio do vão (v +14),
        /// 2 m de largura, o topo na linha do alambrado (u = +61) e o pé para -u; a queda é medida na hora (o Fazer da peça).
        /// </summary>
        public const float UDoAlambrado = 61f, VDaEscadaDeServico = 14f, LarguraDaEscadaDeServico = 2f;

        /// <summary>A placa "CROWLEY QUARRY / PRIVATE PROPERTY" na praça, virada para +u (o norte: quem desce das escadas lê).</summary>
        public static readonly Vector2 PlacaDaCidade = new Vector2(30f, -10f);

        /// <summary>A grade do fosso da arena (o círculo: a regra das escadas), no quadro da cava.</summary>
        public static readonly Vector2 GradeDoFosso = new Vector2(30f, 45f);
        public const float RaioDaGradeDoFosso = 17f;

        /// <summary>O meio da praça (o ponto P1 da régua e a ação 161), no quadro da cava.</summary>
        public static readonly Vector2 MeioDaPraca = new Vector2(38f, -3f);

        /// <summary>O ponto do quadro da cava (u, v) no mapa.</summary>
        public static Vector2 NoMapa(Vector2 uv) => ChaoDeLakewood.DoQuadroDaCava(uv);

        /// <summary>O meio do lote da Casa h + 1 (h = 0 a 7), no quadro da cava: h 0 a 3 a fileira oeste, 4 a 7 a leste.</summary>
        public static Vector2 MeioNoQuadro(int h) => new Vector2(_uDasCasas[h & 3], h < 4 ? VDaFileiraOeste : VDaFileiraLeste);

        /// <summary>A semente da Casa h + 1 na volta k (0: a primeira).</summary>
        public static int SementeDe(int h, int volta = 0) => SementeDaCasa + h + VoltaDaSemente * volta;

        /// <summary>O nome da Casa h + 1 ("Casa 1" … "Casa 8"), o do LoteDoMapa.nome e dos logs.</summary>
        public static string NomeDaCasa(int h) => "Casa " + (h + 1);

        /// <summary>
        /// Os 8 lotes (uma lista nova a cada chamada), da Casa 1 à Casa 8: tipo Casa, a cidade "Crowley Quarry", sem rua, 20 × 20 m,
        /// a frente para a rua, a semente fixa.
        /// </summary>
        public static List<LoteDoMapa> Lotes()
        {
            var l = new List<LoteDoMapa>(Casas);
            for (int h = 0; h < Casas; h++)
            {
                bool oeste = h < 4;
                l.Add(new LoteDoMapa
                {
                    cidade = LugaresDaParteC.NomeDaCidadeDoCla, tipo = UsoDoLote.Casa, nome = NomeDaCasa(h), rua = "",
                    meio = NoMapa(MeioNoQuadro(h)), giro = oeste ? GiroDaFileiraOeste : GiroDaFileiraLeste,
                    largura = LadoDoLote, fundo = LadoDoLote, semente = SementeDe(h),
                });
            }
            return l;
        }

        /// <summary>Se o lote é uma casa da cidade do clã.</summary>
        public static bool DaCidade(LoteDoMapa l) => l != null && l.cidade == LugaresDaParteC.NomeDaCidadeDoCla;

        /// <summary>O h (0 a 7) do lote da cidade do clã (pelo nome "Casa N"), ou -1.</summary>
        public static int CasaDe(LoteDoMapa l)
        {
            if (!DaCidade(l) || l.nome == null || !l.nome.StartsWith("Casa ")) return -1;
            return int.TryParse(l.nome.Substring(5), out int n) && n >= 1 && n <= Casas ? n - 1 : -1;
        }

        /// <summary>
        /// A conferência do log da ação 160 (e do lote 2 com a serraria): a frente de cada lote aponta para a rua (v -6…0), e o
        /// lote fica dentro da faixa k = 1 com 1 m de folga. Devolve o texto (uma linha por lote) e se tudo bate.
        /// </summary>
        public static bool Conferir(out string texto)
        {
            var sb = new System.Text.StringBuilder();
            bool ok = true;
            var lotes = Lotes();
            float meioDaRua = (RuaDeV + RuaAteV) * 0.5f;
            for (int h = 0; h < lotes.Count; h++)
            {
                var l = lotes[h];
                var uv = MeioNoQuadro(h);
                // a frente, no quadro da cava: o mapa (x, y) → (u, v) = (y - 8167, 11373 - x), o vetor (fx, fy) → (fy, -fx)
                var f = l.Frente;
                float fv = -f.x;
                bool paraARua = Mathf.Sign(meioDaRua - uv.y) == Mathf.Sign(fv) && Mathf.Abs(fv) > 0.99f;
                float meio = LadoDoLote * 0.5f;
                bool naFaixa = uv.x - meio >= FaixaDeU + 1f - 1e-3f && uv.x + meio <= PracaDeU + 1e-3f
                    && uv.y - meio >= FaixaDeV + 1f - 1e-3f && uv.y + meio <= FaixaAteV - 1f + 1e-3f
                    && (uv.y + meio <= RuaDeV + 1e-3f || uv.y - meio >= RuaAteV - 1e-3f);
                ok &= paraARua && naFaixa;
                sb.Append($"{l.nome}: ({l.meio.x:0.0}; {l.meio.y:0.0}), u {uv.x:0} v {uv.y:0}, giro {l.giro:0}, a frente ({f.x:0.00}; {f.y:0.00})"
                    + $"{(paraARua ? " para a rua" : " NÃO APONTA PARA A RUA")}{(naFaixa ? "" : ", FORA DA FAIXA")}, semente 0x{l.semente:X}"
                    + $"{(h == CasaDoChefe ? ", a casa do chefe" : "")}\n");
            }
            texto = sb.ToString().TrimEnd('\n');
            return ok;
        }
    }
}
