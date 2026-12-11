// As plantas rasteiras da mata (06/12/2026, Docs/31-A-Vegetacao-Nova.md): as folhas caídas no chão, o mato, as flores e
// os pés de mirtilo, desenhados em instâncias pela CamadasDoChao (Graphics.RenderMeshInstanced). É uma cópia do
// GramaDensa.shader (que não muda), com o vento, o _Some, o _Aparece e o _Desbota iguais, e:
// - A dobra com quem passa amassa a peça em vez de abrir as folhas num leque (o Dobrar, mais abaixo, conta por quê).
// - Offset [_DesvioFator], [_DesvioUnidades] em todos os passes (a cor, a sombra, a profundidade e as normais): -1, -1 nas
//   folhas do chão, que ficam a poucos milímetros do chão e brigavam com ele pela profundidade (o piscar); 0 no resto.
//   O desvio é estado de render: vem do material (um MaterialPropertyBlock não muda), e é o mesmo em todos os passes
//   para a profundidade da pré-passada bater com a da cor (o depth priming da URP desenha a cor com ZTest Equal).
// - O recorte pelo alfa é opcional (_Recortar, a palavra-chave _RECORTE): as folhas do chão e o mirtilo são polígonos
//   opacos (o contorno já recortado no Blender), sem clip (a pré-passada de profundidade fica com o early-Z e nada cintila);
//   o mato e as flores recortam pelo alfa e ligam o alpha-to-coverage (AlphaToMask [_A2C]): onde há MSAA, a borda da folha
//   vira cobertura parcial em vez de um degrau que pisca; sem MSAA (o _AlphaToMaskAvailable da URP em 0) a cobertura
//   fica 1 e vale o recorte de sempre. O alfa que vai para a cobertura é o afiado ((a - corte) / fwidth(a) + 0,5); com o
//   A2C, a cor só recorta a cobertura zero (como o AlphaClip da URP), e os passes de profundidade recortam no corte.
// - Os lados por propriedade (_Cull): Back nas folhas do chão (só se vê de cima); Off nas cartas do mato e das flores e
//   nas folhinhas do mirtilo (um lado só na malha).
// - _Cima puxa a normal para o "cima" DA INSTÂNCIA (a coluna Y da matriz do objeto), não para o +Y do mundo: a folha
//   deitada na encosta ilumina como o chão embaixo dela.
// - _Colunas = 1 e _CorDaBase branca por padrão (as texturas daqui não são o atlas de colunas da grama, e o escurecer do
//   pé pelo uv.y não serve para uma textura comum).
// - Sem vento (_Balanco e _Tremor 0, as folhas do chão), o vértice pula a conta do vento (as folhas são milhares).
// Iluminação: a PBR da URP, como a grama.
Shader "ZombieCityCleaner/PlantaRasteira"
{
    Properties
    {
        _BaseMap("Textura (A: o alfa, se recorta)", 2D) = "white" {}
        _Cor("Tinta", Color) = (1, 1, 1, 1)
        _CorDaBase("Tinta do pé (pelo uv.y)", Color) = (1, 1, 1, 1)
        [Toggle(_RECORTE)] _Recortar("Recortar pelo alfa", Float) = 1
        _Cutoff("Corte do alfa", Range(0, 1)) = 0.5
        [ToggleUI] _A2C("Alpha to coverage (com MSAA)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Lados (Off: os dois; Back: só a frente)", Float) = 0
        _DesvioFator("Desvio da profundidade: fator (as folhas do chão: -1)", Float) = 0
        _DesvioUnidades("Desvio da profundidade: unidades (as folhas do chão: -1)", Float) = 0
        _Suavidade("Brilho", Range(0, 1)) = 0.04
        _Translucencia("Luz atravessando (as folhas)", Range(0, 2)) = 0.3
        _Balanco("Balanço (vezes o vento)", Range(0, 3)) = 1
        _Tremor("Tremor das pontas (m)", Range(0, 0.3)) = 0.03
        _Variacao("Variação de tom entre as peças", Range(0, 1)) = 0.5
        _Dobra("Dobra com quem passa", Range(0, 1)) = 1
        _Cima("Normal para o cima da peça", Range(0, 1)) = 0.6
        _Colunas("Colunas do atlas", Float) = 1
        _Some("Some de (m), até (m)", Vector) = (0, 0, 0, 0)
        _Aparece("Cresce de (m), até (m)", Vector) = (0, 0, 0, 0)
        _Desbota("Vai para a cor do chão de (m), até (m)", Vector) = (0, 0, 0, 0)
        _CorDoChao("Cor média do chão (a peça de longe vai para ela)", Color) = (0.353, 0.433, 0.208, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" "UniversalMaterialType" = "Lit" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Cor;
            half4 _CorDaBase;
            half _Recortar;
            half _Cutoff;
            half _A2C;
            half _Cull;
            half _DesvioFator;
            half _DesvioUnidades;
            half _Suavidade;
            half _Translucencia;
            half _Balanco;
            half _Tremor;
            half _Variacao;
            half _Dobra;
            half _Cima;
            half _Colunas;
            float4 _Some;
            float4 _Aparece;
            float4 _Desbota;
            half4 _CorDoChao;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        float4 _ZccVento;
        float4 _ZccDobradores[24];
        float _ZccDobradoresN;

        float3 Pe()
        {
            float4x4 M = GetObjectToWorldMatrix();
            return float3(M._m03, M._m13, M._m23);
        }

        // o "cima" da instância: a coluna Y da matriz do objeto (a folha deitada na normal do chão tem o Y nela)
        float3 CimaDaPeca()
        {
            float4x4 M = GetObjectToWorldMatrix();
            return normalize(float3(M._m01, M._m11, M._m21));
        }

        // (06/12/2026, o clarão branco na TesteDoE) o normalize que nunca divide por zero: um vetor nulo vira a reserva. A
        // mistura da normal com o cima (_Cima 0,5 no mirtilo) zera numa folha virada para baixo, e o normalize(0) dava NaN,
        // que o bloom espalhava pela tela inteira.
        float3 DirecaoSegura(float3 v, float3 reserva)
        {
            float l = dot(v, v);
            return l > 1e-8 ? v * rsqrt(l) : reserva;
        }

        float2 Hashes(float2 pe)
        {
            return float2(frac(sin(dot(pe, float2(12.9898, 78.233))) * 43758.5453), frac(sin(dot(pe, float2(39.3467, 11.135))) * 24634.6345));
        }

        // quem passa amassa a peça: ela abaixa e deita um pouco para longe do pé, sem nunca crescer.
        // (06/12/2026, à noite: o Pedro viu as moitas ficarem maiores com o jogador em cima e pulsando.) A conta de antes,
        // a do Vegetacao.shader e da grama, empurrava cada vértice até 0,5 m para longe do pé, qualquer que fosse o
        // tamanho da peça: uma hortelã de 12 cm se abria num leque de 0,6 m em volta do jogador. E somava os 5 pontos (o
        // pé e os 4 do rastro, com raios que mudam a cada ponto novo): o empurrão total subia e descia (o pulsar) e
        // chegava a 2,5 m. Agora (conferido em Trabalho-Claude/vegetacao/pisada/igual_ao_shader.py, com a mesma conta, e
        // por 3 revisões; a mesma função no GramaDensa.shader e no Vegetacao.shader):
        // - o peso de cada ponto cai em linha reta do centro até a borda do raio, como antes; abaixo de 0,4 m de raio ele
        //   cai também com o raio (o ponto velho do rastro, que só encolhe, perde a força, e a folha volta aos poucos);
        // - o teste de altura usa o pé da planta, não a folha: a planta alta (a taboa e o milho do mapa) abaixa junto, sem
        //   a base afundar com o topo parado (a distância no chão é a de cada folha);
        // - vale o ponto que mais empurra (o máximo, não a soma): pontos repetidos no mesmo lugar não mudam nada;
        // - a direção é a média dos pontos pesada pelo empurrão, sem normalizar, e cada ponto conta menos nos 0,2 m em
        //   volta dele: com o pé bem embaixo da folha, ou dois pontos empurrando para lados opostos, o empurrão para o
        //   lado vai a zero aos poucos, em vez de virar 180° de um quadro para o outro;
        // - o vértice abaixa até 55% da altura sobre o pé (no máximo 0,35 m) e deita para longe de quem pisa só 0,08 vez
        //   a altura, e não se afasta do eixo da planta mais que 15% (ou 3 cm): uma moita de 50 cm abre de 0,50 para
        //   0,55 m (antes, até 1,32 m), e a taboa e a espiga, altas e finas, também não se abrem em leque;
        // - e nunca fica mais longe do pé da peça do que estava (a peça amassa, não estica).
        float3 Dobrar(float3 p, float3 pe)
        {
            if (_Dobra <= 0.0) return p;
            float3 v = p - pe;
            float altura = v.y;
            if (altura <= 0.0) return p;
            int n = (int)_ZccDobradoresN;
            float forte = 0.0, pesos = 0.0;
            float2 soma = float2(0.0, 0.0);
            [loop] for (int i = 0; i < n; i++)
            {
                float4 b = _ZccDobradores[i];
                float2 longe = p.xz - b.xz;
                float d = length(longe);
                float w = saturate((b.w - d) / max(0.4, b.w)) * saturate(2.5 - abs(pe.y - b.y));
                forte = max(forte, w);
                soma += longe / max(d, 0.2) * w;
                pesos += w;
            }
            if (forte <= 0.0) return p;
            float k = forte * forte * (3.0 - 2.0 * forte) * _Dobra;
            float2 lado = soma / max(pesos, 1e-4);
            float comprimento = length(v);
            float raio0 = length(v.xz);
            v.xz += lado * (altura * 0.08 * k);
            // e a folha só se afasta do eixo da planta 15% (ou 3 cm) do que estava: a taboa e a espiga, altas e finas,
            // não se abrem em leque
            float raio1 = length(v.xz), raioMax = max(raio0 * 1.15, 0.03);
            if (raio1 > raioMax) v.xz *= raioMax / raio1;
            v.y = altura - min(altura * 0.55 * k, 0.35);
            float agora = length(v);
            if (agora > comprimento) v *= comprimento / agora;
            return pe + v;
        }

        // o vértice no mundo: encolhido no fim do alcance, com o vento e com quem passa (o vento igual ao da grama)
        float3 Vento(float3 positionOS, half4 cor, float3 pe)
        {
            float3 p = mul(GetObjectToWorldMatrix(), float4(positionOS, 1.0)).xyz;
            if (_Some.y > 0.0 || _Aparece.y > 0.0)
            {
                float d = distance(pe.xz, GetCameraPositionWS().xz);
                float tamanho = 1.0;
                if (_Some.y > 0.0) tamanho = saturate((_Some.y - d) / max(_Some.y - _Some.x, 0.01));
                if (_Aparece.y > 0.0) tamanho *= saturate((d - _Aparece.x) / max(_Aparece.y - _Aparece.x, 0.01));
                p = pe + (p - pe) * tamanho;
            }
            // a força com um teto suave (de 0,22 a uns 0,38 m): a calma fica igual, e a tempestade (até 0,95 no jogo)
            // não faz a ponta ir quase 1 m de um lado ao outro
            float forca = 0.42 * tanh(max(_ZccVento.z, 0.0) / 0.42);
            // sem balanço e sem tremor (as folhas do chão) o vento não mexe nada: pula a conta
            if (forca <= 0.0 || (_Balanco <= 0.0 && _Tremor <= 0.0)) return Dobrar(p, pe);
            float firme = saturate((forca - 0.2) / 0.18);
            float t = _Time.y;
            float fase = cor.g * 6.2832 + pe.x * 0.61 + pe.z * 0.47;
            // a onda que passa pelo campo (numa direção fixa, como na grama) e o balanço de cada peça; com o vento forte,
            // a peça deita para o lado do vento e balança menos
            float onda = sin(t * 1.6 - dot(pe.xz, float2(0.92, 0.38)) * 0.35 + fase * 0.3);
            float balanco = (onda * 0.5 + sin(t * 2.3 + fase) * 0.3) * (1.0 - 0.45 * firme) + 0.35 + 0.35 * firme + _ZccVento.w * 0.3;
            float b = cor.r * forca * _Balanco * balanco * 0.6;
            p.xz += _ZccVento.xy * b;
            p.y -= abs(b) * 0.25;
            float tremor = cor.b * _Tremor * (0.5 + 0.5 * saturate(forca / 0.38));
            float q = t * 6.0 + pe.x * 3.1 + pe.z * 2.7;
            p += float3(sin(q), sin(q * 1.3 + 1.0) * 0.4, cos(q * 0.8)) * tremor;
            return Dobrar(p, pe);
        }

        // com mais de uma coluna no atlas, cada peça pega uma pelo pé dela (com 1, o UV fica como veio)
        float2 UV(float2 uv, float3 pe)
        {
            float colunas = max(_Colunas, 1.0);
            if (colunas <= 1.0) return uv;
            float coluna = floor(Hashes(pe.xz).x * colunas);
            return float2(frac(uv.x + coluna / colunas), uv.y);
        }

        // cada peça num tom (pelo pé): umas mais amareladas, outras mais azuladas, mais claras ou mais escuras
        half3 Tinta(float3 pe)
        {
            float2 h = Hashes(pe.xz + 7.0);
            half3 tom = lerp(half3(1.08, 1.0, 0.8), half3(0.88, 1.0, 1.08), h.x);
            tom *= 0.8 + 0.35 * h.y;
            return lerp(half3(1, 1, 1), tom, _Variacao);
        }

        half4 Cor(float2 uv)
        {
            return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
        }

        void Recortar(half alfa)
        {
            clip(alfa - _Cutoff);
        }
        ENDHLSL

        // ------------------------------------------------------------------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            Offset [_DesvioFator], [_DesvioUnidades]
            AlphaToMask [_A2C]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _RECORTE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                half3 tinta : TEXCOORD4;
                half altura : TEXCOORD5;
                half desbota : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 pe = Pe();
                o.positionWS = Vento(input.positionOS.xyz, input.color, pe);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = DirecaoSegura(lerp(TransformObjectToWorldNormal(input.normalOS), CimaDaPeca(), _Cima), CimaDaPeca());
                o.uv = UV(TRANSFORM_TEX(input.uv, _BaseMap), pe);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.tinta = Tinta(pe);
                o.altura = input.uv.y;
                o.desbota = _Desbota.y > 0.0 ? saturate((distance(pe.xz, GetCameraPositionWS().xz) - _Desbota.x) / max(_Desbota.y - _Desbota.x, 0.01)) : 0.0;
                return o;
            }

            half4 Frag(Varyings input, bool frente : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 cor = Cor(input.uv);
                half cobertura = 1.0;
            #if defined(_RECORTE)
                // o alfa afiado (largo de um pixel na borda) para o alpha-to-coverage, só onde ele existe de fato (06/12/2026):
                // o _AlphaToMaskAvailable global da URP (o que o IsAlphaToMaskAvailable lê; a função só existe com o
                // _ALPHATEST_ON, que este shader não usa) só vale 1 com MSAA; sem ele (Média e Baixa,
                // msaaSampleCount = 1) o AlphaToMask sobre uma amostra dá um resultado que muda com a placa (algumas
                // pontilham), então a cobertura fica 1 e vale o clip no corte de sempre. Com o A2C, como o AlphaClip da URP:
                // o clip só tira o que tem cobertura zero, e a rampa inteira (os dois lados do corte) vira antisserrilhado
                // (a profundidade recorta no corte; com o depth priming, o ZTest Equal só descartaria a metade de fora).
                // (o fwidth fora do if: a derivada antes de qualquer desvio)
                half afiado = saturate((cor.a - _Cutoff) / max(fwidth(cor.a), 0.0001) + 0.5);
                if (_A2C > 0.5 && _AlphaToMaskAvailable != 0.0)
                {
                    cobertura = afiado;
                    clip(cobertura - 0.0001);
                }
                else Recortar(cor.a);
            #endif

                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 n = DirecaoSegura(input.normalWS, float3(0.0, 1.0, 0.0));
                // a parte da normal que ainda é da folha vira para quem olha (os dois lados iluminam igual). (06/12/2026) A
                // conta antiga, normalize(lerp(-n, n, _Cima)), é (2 _Cima - 1) n: só vira o sinal (abaixo de 0,5) ou não, e
                // em 0,5 dava normalize(0) = NaN (o mirtilo, o clarão branco). Agora o mesmo sinal, sem a divisão.
                if (!frente && _Cima < 0.5) n = -n;

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = cor.rgb * _Cor.rgb * lerp(_CorDaBase.rgb, half3(1, 1, 1), saturate(input.altura * 1.6)) * input.tinta;
                // longe, a cor média do chão (o fim da camada some no chão)
                surface.albedo = lerp(surface.albedo, _CorDoChao.rgb, input.desbota * 0.85);
                surface.alpha = 1.0;
                surface.smoothness = _Suavidade;
                surface.occlusion = 1.0;
                surface.normalTS = half3(0.0, 0.0, 1.0);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = viewDir;
            #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #else
                inputData.shadowCoord = float4(0, 0, 0, 0);
            #endif
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.bakedGI = SampleSH(n);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                if (_Translucencia > 0.0)
                {
                    Light sol = GetMainLight(inputData.shadowCoord);
                    half atras = pow(saturate(dot(viewDir, -sol.direction)), 4.0);
                    color.rgb += surface.albedo * sol.color * sol.shadowAttenuation * sol.distanceAttenuation * atras * _Translucencia;
                }
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return half4(color.rgb, cobertura);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]
            Offset [_DesvioFator], [_DesvioUnidades]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _RECORTE
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 pe = Pe();
                float3 positionWS = Vento(input.positionOS.xyz, input.color, pe);
                float3 normalWS = CimaDaPeca();
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS)));
                o.uv = UV(TRANSFORM_TEX(input.uv, _BaseMap), pe);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
            #if defined(_RECORTE)
                Recortar(Cor(input.uv).a);
            #endif
                return 0;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]
            Offset [_DesvioFator], [_DesvioUnidades]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _RECORTE
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 pe = Pe();
                o.positionCS = TransformWorldToHClip(Vento(input.positionOS.xyz, input.color, pe));
                o.uv = UV(TRANSFORM_TEX(input.uv, _BaseMap), pe);
                return o;
            }

            half Frag(Varyings input) : SV_Target
            {
            #if defined(_RECORTE)
                Recortar(Cor(input.uv).a);
            #endif
                return input.positionCS.z;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]
            Offset [_DesvioFator], [_DesvioUnidades]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _RECORTE
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 pe = Pe();
                o.positionCS = TransformWorldToHClip(Vento(input.positionOS.xyz, input.color, pe));
                o.normalWS = DirecaoSegura(lerp(TransformObjectToWorldNormal(input.normalOS), CimaDaPeca(), _Cima), CimaDaPeca());
                o.uv = UV(TRANSFORM_TEX(input.uv, _BaseMap), pe);
                return o;
            }

            void Frag(Varyings input, out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
            #if defined(_RECORTE)
                Recortar(Cor(input.uv).a);
            #endif
                float3 n = DirecaoSegura(input.normalWS, float3(0.0, 1.0, 0.0));
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = saturate(PackNormalOctQuadEncode(n) * 0.5 + 0.5);
                outNormalWS = half4(PackFloat2To888(oct), 0.0);
            #else
                outNormalWS = half4(n, 0.0);
            #endif
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
