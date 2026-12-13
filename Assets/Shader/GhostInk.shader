// Hayaletin "kâğıttan kesik" mürekkebi (docs/hayalet-kagit-kesik-plani.md): dokunun yalnız alfası kalır, renk tek düz
// mürekkep olur. SpriteRenderer, LineRenderer, TrailRenderer ve parçacık için aynı pass.
// Gövdede (_CrownTolerance > 0) taç renklerine uyan piksel sprite'ın sarısında kalır, _Blend ile mürekkebe kayar.
Shader "Sprites/Custom/GhostInk"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _InkColor ("Ink", Color) = (0.227, 0.216, 0.275, 1)

        [Header(Crown)]
        _CrownColor1 ("Crown Color 1", Color) = (1, 1, 0.345, 1)
        _CrownColor2 ("Crown Color 2", Color) = (0.843, 0.737, 0.090, 1)
        _CrownColor3 ("Crown Color 3", Color) = (0.722, 0.624, 0.063, 1)
        _CrownTolerance ("Crown Tolerance (0 = no crown)", Range(0, 1)) = 0
        _Blend ("Crown To Ink", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True"
        }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half  alpha       : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _InkColor;
                half4 _CrownColor1;
                half4 _CrownColor2;
                half4 _CrownColor3;
                float _CrownTolerance;
                float _Blend;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                // Renderer renginin yalnız alfası: rgb'yi mürekkep belirler.
                o.alpha = input.color.a * unity_SpriteColor.a;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 rgb = _InkColor.rgb;
                if (_CrownTolerance > 0 && (distance(tex.rgb, _CrownColor1.rgb) <= _CrownTolerance
                                            || distance(tex.rgb, _CrownColor2.rgb) <= _CrownTolerance
                                            || distance(tex.rgb, _CrownColor3.rgb) <= _CrownTolerance))
                    rgb = lerp(tex.rgb, _InkColor.rgb, _Blend);
                return half4(rgb, tex.a * input.alpha);
            }
            ENDHLSL
        }
    }
}
