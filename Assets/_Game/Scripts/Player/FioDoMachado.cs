using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// Onde o fio do machado encosta na madeira (05/12/2026, a pedido: "Hoje no jogo quando batemos com o machado, não
    /// corresponde ao local exato que a árvore quebra ou se parte"; o Pedro escolheu "a árvore vai se quebrar onde batemos
    /// realmente"). As medidas são as dos clipes novos de 3ª pessoa feitos com a sessão "O Oco" (D:\teste blender\Machado_3P:
    /// INTEGRACAO.md e renders/fio/fio_*.json): o meio do fio quadro a quadro (30 fps), no espaço da raiz do jogador (os pés na
    /// origem, x para a direita, y para cima, z para a frente).
    /// <list type="bullet">
    /// <item>o golpe na árvore (Machado_Lateral): o fio vem do alto do ombro direito, desce cruzando para a esquerda e crava
    /// no quadro 12 (0,40 s) a 1,12 m do chão, quase na frente do corpo (8 cm à esquerda e 0,71 m à frente), no lado direito
    /// de um tronco de 0,16 m de raio com o centro 0,24 m à esquerda e 0,72 m à frente;</item>
    /// <item>o golpe na tora deitada (Machado_Vertical): o fio desce em pé, quase na frente (7 cm à esquerda e 0,58 m à
    /// frente), e para no quadro 11 a 0,30 m do chão, no alto da tora;</item>
    /// <item>o golpe de combate (Machado_Diagonal): do alto, à direita, até a barriga de um zumbi, à direita (0,45 m), no
    /// quadro 11, com o fio para baixo no acerto (o machado cravado no zumbi entra nessa direção).</item>
    /// </list>
    /// (08/12/2026) Os três são os golpes que o Pedro posou de novo, com a pegada nova (o FBX v2 do O Oco:
    /// D:\teste blender\Machado_3P\export\pedro\Personagem_PrincipalBloco_Machado3P_v2.fbx). Os caminhos foram medidos no
    /// próprio FBX, com o meio do fio no osso "arma" em (0; 0,536; -0,113) m (achado pelos fio_*.json de 06/12 contra o FBX
    /// de antes, com erro de 0,08 mm; D:\Zombiegame\Trabalho-Claude\machado_na_madeira\v2_medidas). O Lateral e o Vertical
    /// agora acertam na frente do corpo, e não mais à direita, onde a mira de 3ª pessoa cai: na preparação o corpo gira até a
    /// madeira da mira ficar onde o fio crava (<see cref="AjusteNoLateral"/>, <see cref="AjusteNaTora"/>), e a câmera fica.
    /// O entalhe fica onde o fio encosta, e a árvore se parte ali (World/CorteNoPinheiro.cs). Docs/30-O-Machado-na-Madeira.md.
    /// </summary>
    public static class FioDoMachado
    {
        /// <summary>O instante do acerto nos golpes (s; o quadro 11 a 30 fps, o mesmo nos três: o golpe pega aqui).</summary>
        public const float Acerto = 11f / 30f;
        const float Fps = 30f;
        /// <summary>
        /// O quadro em que o fio para na madeira (a casca da árvore, o alto da tora) e no zumbi: a geometria do acerto. O
        /// Lateral ainda corre 14 cm do 11 ao 12 (a casca fica entre os dois; <see cref="NoTronco"/> acha o instante).
        /// </summary>
        const int QuadroNoLateral = 12, QuadroNoVertical = 11, QuadroNoDiagonal = 11;
        /// <summary>A descida do Lateral (do fim da preparação até depois do acerto), onde o fio pode encostar na casca.</summary>
        const int DescidaDoLateral = 8, FimDaDescidaDoLateral = 13;

        /// <summary>A altura do fio do Machado_Lateral no acerto, do chão (m).</summary>
        public const float AlturaNaArvore = 1.12f;
        /// <summary>O centro do tronco no acerto do Lateral, a partir da raiz (x: para a direita, y: para a frente; m).</summary>
        public static readonly Vector2 TroncoNoLateral = new Vector2(-0.238f, 0.715f);
        public const float RaioNoLateral = 0.16f;

        /// <summary>O ponto do fio no alto da tora, no acerto do Vertical, a partir da raiz (x: para a direita, y: para a frente; m).</summary>
        public static readonly Vector2 ToraNoVertical = new Vector2(-0.067f, 0.576f);
        public const float RaioNoVertical = 0.15f;

        /// <summary>Para onde o fio aponta no acerto do Diagonal, no espaço da raiz (o -Z do osso "arma", no quadro 11).</summary>
        public static readonly Vector3 ApontaNoDiagonal = new Vector3(-0.2587f, -0.9295f, -0.263f);
        /// <summary>Para onde o fio aponta no acerto do Lateral, no chão (x, z da raiz; o quadro 12: para a esquerda).</summary>
        static readonly Vector2 ApontaNoLateral = new Vector2(-0.9428f, 0.049f).normalized;

        /// <summary>A duração dos golpes novos (s; 30 quadros a 30 fps).</summary>
        public const float DuracaoDoGolpe = 1f;
        /// <summary>O fim da preparação (o quadro 7; no 8 a descida começa): até aqui o jogador gira e anda até a madeira.</summary>
        public const float FimDaPreparacao = 7f / 30f;
        /// <summary>O Lateral e o Vertical: parado e sem girar até o quadro 19.</summary>
        public const float FimDaTravaNaMadeira = 19f / 30f;
        /// <summary>O Diagonal parado: sem andar até o acerto (o quadro 11), girando com a mira.</summary>
        public const float FimDaTravaNoDiagonal = 11f / 30f;
        /// <summary>O ajuste máximo até a madeira, nos quadros 0 a 7 (m; INTEGRACAO.md: de 10 a 15 cm).</summary>
        public const float AjusteMaximo = 0.15f;
        /// <summary>
        /// (08/12/2026) O giro máximo do corpo até a madeira na preparação (graus): a mira de 3ª pessoa cai uns 35° à direita
        /// de perto, e o Lateral crava uns 18° à esquerda. Mais que isso, gira até aqui e o resto fica.
        /// </summary>
        public const float GiroMaximo = 75f;
        /// <summary>Os testes (o F1, o MCP): sem o giro até a madeira (o corpo fica como estava, como antes da v2).</summary>
        public static bool SemGiroNoTeste;

        // o meio do fio, quadro a quadro (medido no FBX v2 de 08/12/2026, os golpes do Pedro; 31 pontos, do quadro 0 ao 30)
        static readonly Vector3[] Lateral =
        {
            new Vector3(0.075f, 1.609f, 0.330f), new Vector3(0.082f, 1.618f, 0.329f), new Vector3(0.100f, 1.642f, 0.326f),
            new Vector3(0.126f, 1.671f, 0.325f), new Vector3(0.157f, 1.699f, 0.325f), new Vector3(0.187f, 1.720f, 0.326f),
            new Vector3(0.211f, 1.731f, 0.331f), new Vector3(0.221f, 1.729f, 0.339f), new Vector3(0.223f, 1.668f, 0.383f),
            new Vector3(0.221f, 1.525f, 0.484f), new Vector3(0.179f, 1.343f, 0.613f), new Vector3(0.044f, 1.193f, 0.706f),
            new Vector3(-0.078f, 1.120f, 0.707f), new Vector3(-0.095f, 1.126f, 0.714f), new Vector3(-0.071f, 1.132f, 0.725f),
            new Vector3(-0.066f, 1.130f, 0.723f), new Vector3(-0.052f, 1.125f, 0.716f), new Vector3(-0.031f, 1.118f, 0.704f),
            new Vector3(-0.002f, 1.113f, 0.686f), new Vector3(0.033f, 1.116f, 0.663f), new Vector3(0.072f, 1.133f, 0.637f),
            new Vector3(0.110f, 1.170f, 0.612f), new Vector3(0.140f, 1.229f, 0.589f), new Vector3(0.153f, 1.304f, 0.567f),
            new Vector3(0.150f, 1.385f, 0.541f), new Vector3(0.133f, 1.460f, 0.505f), new Vector3(0.111f, 1.522f, 0.460f),
            new Vector3(0.093f, 1.565f, 0.412f), new Vector3(0.081f, 1.592f, 0.370f), new Vector3(0.076f, 1.605f, 0.341f),
            new Vector3(0.075f, 1.609f, 0.330f),
        };
        static readonly Vector3[] Vertical =
        {
            new Vector3(0.075f, 1.609f, 0.330f), new Vector3(0.083f, 1.630f, 0.324f), new Vector3(0.106f, 1.685f, 0.310f),
            new Vector3(0.136f, 1.760f, 0.292f), new Vector3(0.169f, 1.840f, 0.274f), new Vector3(0.198f, 1.913f, 0.263f),
            new Vector3(0.219f, 1.964f, 0.261f), new Vector3(0.225f, 1.978f, 0.276f), new Vector3(0.156f, 1.752f, 0.420f),
            new Vector3(0.021f, 1.167f, 0.606f), new Vector3(-0.052f, 0.567f, 0.616f), new Vector3(-0.067f, 0.313f, 0.576f),
            new Vector3(-0.067f, 0.303f, 0.576f), new Vector3(-0.067f, 0.303f, 0.576f), new Vector3(-0.067f, 0.303f, 0.576f),
            new Vector3(-0.067f, 0.315f, 0.582f), new Vector3(-0.068f, 0.351f, 0.598f), new Vector3(-0.068f, 0.409f, 0.621f),
            new Vector3(-0.069f, 0.491f, 0.645f), new Vector3(-0.069f, 0.595f, 0.667f), new Vector3(-0.068f, 0.718f, 0.679f),
            new Vector3(-0.063f, 0.854f, 0.677f), new Vector3(-0.053f, 0.996f, 0.659f), new Vector3(-0.038f, 1.135f, 0.623f),
            new Vector3(-0.019f, 1.262f, 0.575f), new Vector3(0.003f, 1.371f, 0.519f), new Vector3(0.026f, 1.460f, 0.462f),
            new Vector3(0.046f, 1.526f, 0.409f), new Vector3(0.061f, 1.573f, 0.367f), new Vector3(0.071f, 1.600f, 0.340f),
            new Vector3(0.075f, 1.609f, 0.330f),
        };
        static readonly Vector3[] Diagonal =
        {
            new Vector3(0.075f, 1.609f, 0.330f), new Vector3(0.082f, 1.626f, 0.327f), new Vector3(0.102f, 1.670f, 0.318f),
            new Vector3(0.131f, 1.731f, 0.307f), new Vector3(0.167f, 1.796f, 0.296f), new Vector3(0.205f, 1.857f, 0.287f),
            new Vector3(0.243f, 1.901f, 0.284f), new Vector3(0.278f, 1.918f, 0.288f), new Vector3(0.292f, 1.805f, 0.401f),
            new Vector3(0.339f, 1.478f, 0.604f), new Vector3(0.416f, 1.083f, 0.707f), new Vector3(0.446f, 0.851f, 0.735f),
            new Vector3(0.459f, 0.781f, 0.760f), new Vector3(0.465f, 0.755f, 0.769f), new Vector3(0.467f, 0.751f, 0.769f),
            new Vector3(0.463f, 0.761f, 0.771f), new Vector3(0.452f, 0.789f, 0.775f), new Vector3(0.434f, 0.834f, 0.780f),
            new Vector3(0.408f, 0.896f, 0.781f), new Vector3(0.375f, 0.971f, 0.777f), new Vector3(0.336f, 1.057f, 0.762f),
            new Vector3(0.292f, 1.149f, 0.735f), new Vector3(0.248f, 1.242f, 0.695f), new Vector3(0.206f, 1.330f, 0.643f),
            new Vector3(0.169f, 1.409f, 0.583f), new Vector3(0.138f, 1.474f, 0.520f), new Vector3(0.114f, 1.526f, 0.460f),
            new Vector3(0.097f, 1.564f, 0.407f), new Vector3(0.084f, 1.589f, 0.366f), new Vector3(0.077f, 1.604f, 0.339f),
            new Vector3(0.075f, 1.609f, 0.330f),
        };

        /// <summary>O meio do fio do Diagonal no acerto, a partir da raiz (o quadro 11).</summary>
        public static Vector3 FioNoDiagonal => Diagonal[QuadroNoDiagonal];

        // (08/12/2026) o giro do corpo (graus, em volta do y; positivo para a direita, como o yaw) que leva a direção 'de' (no
        // corpo, no chão) até 'para', até o GiroMaximo. Com a madeira em cima do jogador (a menos de 20 cm), nada
        static float GiroAte(Vector2 de, Vector2 para)
        {
            if (SemGiroNoTeste || de.sqrMagnitude < 1e-6f || para.sqrMagnitude < 0.04f) return 0f;
            float g = Mathf.DeltaAngle(Mathf.Atan2(de.x, de.y) * Mathf.Rad2Deg, Mathf.Atan2(para.x, para.y) * Mathf.Rad2Deg);
            return Mathf.Clamp(g, -GiroMaximo, GiroMaximo);
        }

        /// <summary>
        /// (06/12/2026, INTEGRACAO.md §3) Quanto o jogador anda (no chão, no mundo) nos quadros 0 a 7 do Lateral para a casca
        /// ficar onde o fio crava no quadro 12: o centro do tronco ideal é o fio do acerto mais o raio na direção em que o fio
        /// aponta. Até <see cref="AjusteMaximo"/>.
        /// (06/12/2026, a rodada 2 das árvores do teste) Quando o tronco está longe do ângulo do clipe (o erro de lado, no corpo,
        /// maior que o <see cref="AjusteMaximo"/>), anda só na linha até o tronco, na distância do clipe: deslizar de lado não
        /// resolve um erro de ângulo, tirava o tronco da mira (o Lateral virava Diagonal) e somava 0,15 m a cada golpe, abrindo
        /// um entalhe novo a cada ~30° (a árvore não caía).
        /// (08/12/2026, a v2) Antes, o corpo gira (<paramref name="giro"/>, graus, até <see cref="GiroMaximo"/>) até o tronco ficar
        /// no ângulo do clipe: o Lateral novo crava na frente, e a mira cai à direita. O ajuste já conta com o giro.
        /// </summary>
        public static Vector3 AjusteNoLateral(Transform raiz, Vector3 centro, float raio, out float giro)
        {
            var f = Lateral[QuadroNoLateral];
            var ideal = new Vector3(f.x + ApontaNoLateral.x * raio, 0f, f.z + ApontaNoLateral.y * raio);
            var noCorpo = Quaternion.Inverse(raiz.rotation) * (centro - raiz.position);
            giro = GiroAte(new Vector2(ideal.x, ideal.z), new Vector2(noCorpo.x, noCorpo.z));
            var rot = raiz.rotation * Quaternion.Euler(0f, giro, 0f);
            var onde = raiz.position + rot * ideal;
            var erro = new Vector3(centro.x - onde.x, 0f, centro.z - onde.z);
            if (Mathf.Abs((Quaternion.Inverse(rot) * erro).x) <= AjusteMaximo) return Limitar(erro);
            var ate = new Vector3(centro.x - raiz.position.x, 0f, centro.z - raiz.position.z);
            float d = ate.magnitude;
            if (d < 1e-3f) return Vector3.zero;
            return Limitar(ate / d * (d - new Vector2(ideal.x, ideal.z).magnitude));
        }

        /// <summary>
        /// Quanto o jogador anda (no chão) nos quadros 0 a 7 do Vertical para o fio do acerto cair no eixo da tora deitada (de
        /// 'a' a 'b', no mundo). Até <see cref="AjusteMaximo"/>.
        /// (08/12/2026, a v2) Antes, o corpo gira (<paramref name="giro"/>) até o fio apontar para o ponto do eixo mais perto de
        /// onde a mira bateu na tora (<paramref name="mira"/>): o Vertical novo crava na frente, e a mira cai à direita.
        /// (09/12/2026, o teste no Play) O giro vai até o ponto do eixo que o fio alcança, o mais perto da mira (girar até a
        /// própria mira deixava a tora longe do fio, e a lâmina batia no chão); longe demais, de frente para o eixo.
        /// </summary>
        public static Vector3 AjusteNaTora(Transform raiz, Vector3 a, Vector3 b, Vector3 mira, out float giro)
        {
            var a2 = new Vector2(a.x, a.z);
            var ab = new Vector2(b.x - a.x, b.z - a.z);
            Vector2 NoEixo(Vector2 p)
            {
                float u = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a2, ab) / ab.sqrMagnitude) : 0f;
                return a2 + ab * u;
            }
            var v = Vertical[QuadroNoVertical];
            var fio2 = new Vector2(v.x, v.z);
            float alcance = fio2.magnitude;
            // (09/12/2026, o teste no Play) no corpo (x direita, y frente): o eixo da tora e o ponto dele mais perto da mira
            Vector2 NoCorpo(Vector2 m)
            {
                var l = Quaternion.Inverse(raiz.rotation) * new Vector3(m.x - raiz.position.x, 0f, m.y - raiz.position.z);
                return new Vector2(l.x, l.z);
            }
            var alvo = NoCorpo(NoEixo(new Vector2(mira.x, mira.z)));
            var pA = NoCorpo(a2);
            var dir = NoCorpo(a2 + ab) - pA;
            // o corpo gira até onde o fio (a 'alcance' m) alcança o eixo, o mais perto da mira; girar até o ponto da mira
            // (na diagonal, a mira cai à direita) deixava o eixo mais longe que o fio, e a lâmina batia no chão antes da tora.
            // Com o eixo longe demais, fica de frente para ele (o ponto mais perto) e o ajuste anda o resto
            Vector2 para = alvo;
            if (dir.sqrMagnitude > 1e-6f)
            {
                var dn = dir.normalized;
                var pe = pA + dn * Vector2.Dot(-pA, dn);
                float h = pe.magnitude;
                if (h >= alcance) para = pe;
                else
                {
                    float meia = Mathf.Sqrt(alcance * alcance - h * h);
                    var i1 = pe + dn * meia;
                    var i2 = pe - dn * meia;
                    bool frente1 = i1.y > 0f, frente2 = i2.y > 0f;
                    if (frente1 != frente2) para = frente1 ? i1 : i2;
                    else para = (i1 - alvo).sqrMagnitude <= (i2 - alvo).sqrMagnitude ? i1 : i2;
                }
            }
            giro = GiroAte(fio2, para);
            var fio = raiz.position + raiz.rotation * Quaternion.Euler(0f, giro, 0f) * v;
            var p = new Vector2(fio.x, fio.z);
            var q = NoEixo(p);
            return Limitar(new Vector3(q.x - p.x, 0f, q.y - p.y));
        }

        static Vector3 Limitar(Vector3 d) => d.sqrMagnitude > AjusteMaximo * AjusteMaximo ? d.normalized * AjusteMaximo : d;

        /// <summary>
        /// Onde o fio do Lateral encosta num tronco em pé, no mundo: o centro do tronco (no chão, o x e o z valem), o raio da
        /// casca e a raiz do jogador. Segue o caminho do fio na descida do golpe (do quadro 8 ao 13) até ele entrar no círculo
        /// da casca; com o tronco fora do caminho (mais longe ou mais perto do que o golpe alcança), o ponto da casca mais
        /// perto do caminho, na altura do acerto. Devolve também o tempo do clipe em que encosta (s).
        /// </summary>
        public static Vector3 NoTronco(Transform raiz, Vector3 centro, float raio, out float tempo)
        {
            var noCorpo = Quaternion.Inverse(raiz.rotation) * (centro - raiz.position);
            var c = new Vector2(noCorpo.x, noCorpo.z);
            raio = Mathf.Max(0.03f, raio);
            Vector3 local;
            if (!Entra(Lateral, DescidaDoLateral, FimDaDescidaDoLateral, c, raio, out local, out tempo))
            {
                // fora do caminho: do ponto do caminho mais perto do centro, a casca na direção dele
                float melhor = float.MaxValue;
                Vector3 perto = Lateral[QuadroNoLateral];
                for (int f = DescidaDoLateral + 1; f < FimDaDescidaDoLateral; f++)
                {
                    var a = Lateral[f];
                    var b = Lateral[f + 1];
                    var ab = new Vector2(b.x - a.x, b.z - a.z);
                    float u = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector2.Dot(c - new Vector2(a.x, a.z), ab) / ab.sqrMagnitude) : 0f;
                    var q = Vector3.Lerp(a, b, u);
                    float d = (new Vector2(q.x, q.z) - c).sqrMagnitude;
                    if (d < melhor)
                    {
                        melhor = d;
                        perto = q;
                    }
                }
                var dir = new Vector2(perto.x, perto.z) - c;
                dir = dir.sqrMagnitude > 1e-8f ? dir.normalized : -c.normalized;
                local = new Vector3(c.x + dir.x * raio, Lateral[QuadroNoLateral].y, c.y + dir.y * raio);
                tempo = Acerto;
            }
            return raiz.position + raiz.rotation * local;
        }

        /// <summary>
        /// Onde o fio do Vertical cai no eixo de uma tora deitada, no mundo (no chão: o x e o z; a altura é a do alto da tora,
        /// que o dono do tronco sabe): o ponto do fio no acerto, a partir da raiz do jogador.
        /// </summary>
        public static Vector3 NaTora(Transform raiz) => raiz.position + raiz.rotation * Vertical[QuadroNoVertical];

        // o primeiro ponto em que o caminho (no chão, do quadro 'de' ao 'ate') entra no círculo; o tempo do clipe ali
        static bool Entra(Vector3[] caminho, int de, int ate, Vector2 c, float r, out Vector3 ponto, out float tempo)
        {
            for (int f = de; f < ate; f++)
            {
                var a = caminho[f];
                var b = caminho[f + 1];
                var p0 = new Vector2(a.x, a.z) - c;
                var d = new Vector2(b.x - a.x, b.z - a.z);
                if (p0.sqrMagnitude <= r * r)
                {
                    ponto = a;
                    tempo = f / Fps;
                    return f > de;   // (já começou dentro: o tronco está em cima do jogador, conta o ponto de fora)
                }
                float A = Vector2.Dot(d, d), B = 2f * Vector2.Dot(p0, d), C = Vector2.Dot(p0, p0) - r * r;
                float disc = B * B - 4f * A * C;
                if (A < 1e-8f || disc < 0f) continue;
                float u = (-B - Mathf.Sqrt(disc)) / (2f * A);
                if (u < 0f || u > 1f) continue;
                ponto = Vector3.Lerp(a, b, u);
                tempo = (f + u) / Fps;
                return true;
            }
            ponto = default;
            tempo = Acerto;
            return false;
        }

        /// <summary>O ângulo (graus, de 0 a 360, como o atan2(x, z) do mundo, a partir do norte) de um ponto em volta de um centro, no chão.</summary>
        public static float Angulo(Vector3 centro, Vector3 ponto)
        {
            var d = ponto - centro;
            d.y = 0f;
            if (d.sqrMagnitude < 1e-8f) return 0f;
            return Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 360f);
        }

        /// <summary>A direção (no chão) de um ângulo em graus, como o atan2(x, z).</summary>
        public static Vector3 Direcao(float graus)
        {
            float a = graus * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        /// <summary>A distância entre dois ângulos (graus, de 0 a 180).</summary>
        public static float Entre(float a, float b) => Mathf.Abs(Mathf.DeltaAngle(a, b));
    }
}
