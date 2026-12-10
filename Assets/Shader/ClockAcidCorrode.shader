// İnen saatin asit aşınması (docs/saat-asit-batis-plani.md C1, "Yenme"). URP Sprite-Lit-Default'un kopyası:
// ışık aynı, yalnızca asit yüzeyinin hemen üstündeki bantta saat gürültü eşiğiyle oyulur, eşik kenarı köpük renginde
// parlar, üstü asit yeşiline çekilir. Yüzey, asidin dalgası (PixelArtAcid) aynı _Time ve aynı ızgarayla yeniden
// hesaplanarak bulunur; böylece bant su çizgisini piksel piksel izler.
// Değerleri ClockAcidSink her kare MaterialPropertyBlock ile yazar. _CorrodeSurface.y (güç) 0 iken çıktı Sprite-Lit ile aynı.
Shader "Sprites/Custom/ClockAcidCorrode"
{
    Properties
    {
        _MainTex("Diffuse", 2D) = "white" {}
        _MaskTex("Mask", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha("Enable External Alpha", Float) = 0

        [HideInInspector] _CorrodeSurface("Surface (base y, strength, band px, pixel world)", Vector) = (0, 0, 16, 0.0625)
        [HideInInspector] _CorrodeGrid("Acid grid (origin x, px/unit x, px/unit y, noise cell world)", Vector) = (0, 16, 16, 0.125)
        [HideInInspector] _CorrodeWave("Acid wave (freq px, amp px, speed, fps)", Vector) = (128, 2, 0.5, 8)
        [HideInInspector] _CorrodeEdge("Edge color", Color) = (0.78, 1, 0.44, 1)
        [HideInInspector] _CorrodeTint("Tint color", Color) = (0.12, 0.73, 0.16, 1)
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex LitVertex
            #pragma fragment LitFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color        : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color        : COLOR;
                float3 corrodeWS   : TEXCOORD6;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            // Renderer başına (MaterialPropertyBlock); UnityPerMaterial dışında.
            float4 _CorrodeSurface;
            float4 _CorrodeGrid;
            float4 _CorrodeWave;
            half4 _CorrodeEdge;
            half4 _CorrodeTint;

            float CorrodeHash(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            // 0 = dokunma, 1 = oy (at), 2 = parlak kenar; tint = yeşile çekme payı.
            int Corrode(float3 ws, out half tint)
            {
                tint = 0;
                float strength = _CorrodeSurface.y;
                if (strength <= 0.0) return 0;

                // Asidin yüzeyi bu sütunda (PixelArtAcid ile aynı formül, dünya uzayına çevrilmiş).
                float px = floor((ws.x - _CorrodeGrid.x) * _CorrodeGrid.y);
                float fps = max(_CorrodeWave.w, 1.0);
                float t = floor(_Time.y * fps) / fps;
                float wave = sin(px * 6.2831853 / max(_CorrodeWave.x, 1.0) + t * _CorrodeWave.z) * _CorrodeWave.y;
                float surface = _CorrodeSurface.x + wave / max(_CorrodeGrid.z, 1e-3);

                float cell = max(_CorrodeSurface.w, 1e-3);           // bir oyun pikseli (dünya)
                float up = (floor(ws.y / cell) * cell - surface) / cell;   // yüzeyin kaç piksel üstünde
                float band = max(_CorrodeSurface.z, 1.0);
                if (up < -2.0 || up > band) return 0;

                float k = saturate(1.0 - up / band) * strength;
                float n = CorrodeHash(floor(ws.xy / max(_CorrodeGrid.w, 1e-3)));
                float threshold = k * 0.85;
                if (n < threshold - 0.12) return 1;
                if (n < threshold) return 2;
                tint = k * 0.45;
                return 0;
            }

            Varyings LitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.corrodeWS = TransformObjectToWorld(input.positionOS);
                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                half tint;
                int corrode = Corrode(input.corrodeWS, tint);
                if (corrode == 1) discard;

                half4 main = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                main.rgb = lerp(main.rgb, _CorrodeTint.rgb, tint);
                const half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.uv);
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));

                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(main.rgb, main.a, mask, normalTS, surfaceData);
                InitializeInputData(input.uv, input.lightingUV, inputData);

            #if defined(DEBUG_DISPLAY)
                SETUP_DEBUG_TEXTURE_DATA_2D_NO_TS(inputData, input.positionWS, input.positionCS, _MainTex);
                surfaceData.normalWS = input.normalWS;
            #endif

                half4 lit = CombinedShapeLightShared(surfaceData, inputData);
                // Kenar ışıktan bağımsız parlar (asidin köpüğü gibi).
                if (corrode == 2 && main.a > 0.05) lit.rgb = _CorrodeEdge.rgb;
                return lit;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "NormalsRendering"}

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex NormalsRenderingVertex
            #pragma fragment NormalsRenderingFragment

            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_NORMALS_INPUTS
                float4 color        : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_NORMALS_OUTPUTS
                half4   color           : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

            CBUFFER_START( UnityPerMaterial )
                half4 _Color;
            CBUFFER_END

            Varyings NormalsRenderingVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonNormalsVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 NormalsRenderingFragment(Varyings input) : SV_Target
            {
                return CommonNormalsFragment(input, input.color);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue"="Transparent" "RenderType"="Transparent"}

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color *_Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                return CommonUnlitFragment(input, input.color);
            }
            ENDHLSL
        }
    }
}
