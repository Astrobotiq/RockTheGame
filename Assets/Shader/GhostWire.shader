// Hayalet ekranındaki tel kafes hayalet (docs/systems/ghost-screen.md, HE3). Görünüş:
// docs/ui-research/hayalet-ekran/index.html, görünüm D (wire, ball); mockup'ta 45 px = 1 birim.
// SpriteRenderer ve LineRenderer için aynı pass; ışıksız (ekranın temiz dokusu sahnedekiyle aynı çıkmalı).
Shader "Sprites/Custom/GhostWire"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [Enum(Body,0,Arm,1,Hand,2,Solid,3)] _Mode ("Mode", Float) = 0
        _WireColor ("Wire", Color) = (0.384, 1, 0.604, 1)
        _FillColor ("Fill", Color) = (0.016, 0.063, 0.047, 1)
        _InnerAlpha ("Inner Wire Alpha", Range(0, 1)) = 0.55
        _Flash ("Flash", Range(0, 1)) = 0
        _WireOrigin ("Body Origin (world)", Vector) = (0, 0, 0, 0)

        [Header(Crown)]
        _CrownColor1 ("Crown Color 1", Color) = (1, 1, 0.345, 1)
        _CrownColor2 ("Crown Color 2", Color) = (0.843, 0.737, 0.090, 1)
        _CrownColor3 ("Crown Color 3", Color) = (0.722, 0.624, 0.063, 1)
        _CrownTolerance ("Crown Tolerance (0 = no crown)", Range(0, 1)) = 0
        _CrownWire ("Crown Wire", Color) = (1, 0.784, 0.239, 1)
        _CrownSpent ("Crown Spent", Color) = (0.435, 0.561, 0.502, 1)
        _Blend ("Crown To Spent", Range(0, 1)) = 0
        _Exhausted ("Arm And Hand To Spent", Range(0, 1)) = 0

        _RoomClipRect ("Room Clip Rect (world minX,minY,maxX,maxY)", Vector) = (-100000,-100000,100000,100000)
        _RoomClipSoftness ("Room Clip Softness (world)", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True"
        }
        // Alfa ayrı: panonun üstüne yarı saydam çizilen poz hedef alfasını 1'de bırakır, CRT'li sahne sızmaz.
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        // LightMode etiketi yok: 2D renderer da ekranın temiz dokusu da aynı pass'i çizer.
        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "RoomClip.cginc"

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            #define MODE_ARM 1
            #define MODE_HAND 2
            #define MODE_SOLID 3

            #define OUTLINE_PIXELS 2.0
            #define THREAD_WIDTH 0.018     // mockup: 0.8 px
            #define LATITUDE_STEP 0.17
            #define BODY_RADIUS 0.55
            #define MERIDIAN_STEP 0.3926991 // 22.5 derece
            #define ROLL_PER_UNIT 0.45
            #define ARM_STEP 0.33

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
                float2 world      : TEXCOORD1;
                half  alpha       : TEXCOORD2;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            // UnityPerMaterial bloğu bilerek yok: kırpma dizileri (RoomClip.cginc) materyalden yazılıyor.
            float _Mode;
            half4 _WireColor;
            half4 _FillColor;
            float _InnerAlpha;
            float _Flash;
            float4 _WireOrigin;
            half4 _CrownColor1;
            half4 _CrownColor2;
            half4 _CrownColor3;
            float _CrownTolerance;
            half4 _CrownWire;
            half4 _CrownSpent;
            float _Blend;
            float _Exhausted;

            Varyings Vert(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                // Kol bir LineRenderer: unity_SpriteProps ve unity_SpriteColor yalnız SpriteRenderer'da dolu, çizgide
                // önceki çizimden kalıyor ya da sıfır (kol yok oluyor).
                bool isLine = (int)_Mode == MODE_ARM;
                if (!isLine) input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o;
                float3 world = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(world);
                o.world = world.xy;
                o.uv = input.uv;
                o.alpha = input.color.a * (isLine ? 1.0 : unity_SpriteColor.a);
                return o;
            }

            // Uzaklığa göre kenarı yumuşatılmış çizgi.
            float Stroke(float dist, float width, float px)
            {
                return saturate((width * 0.5 - abs(dist)) / px + 0.5);
            }

            // Çizginin uzaklığı: aralığı `step` olan tekrarın en yakın teline.
            float Repeat(float value, float step)
            {
                return (frac(value / step + 0.5) - 0.5) * step;
            }

            bool Outside(float2 uv)
            {
                if (any(uv < 0) || any(uv > 1)) return true;
                return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).a < 0.5;
            }

            bool IsCrown(half3 rgb)
            {
                return _CrownTolerance > 0 && (distance(rgb, _CrownColor1.rgb) <= _CrownTolerance
                                               || distance(rgb, _CrownColor2.rgb) <= _CrownTolerance
                                               || distance(rgb, _CrownColor3.rgb) <= _CrownTolerance);
            }

            bool OutsideCrown(float2 uv)
            {
                return Outside(uv) || !IsCrown(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb);
            }

            // 2 ekran pikseli ötedeki komşu taç değilse tacın çerçevesi.
            bool OnCrownEdge(float2 uv)
            {
                float2 d = fwidth(uv) * OUTLINE_PIXELS;
                return OutsideCrown(uv + float2(d.x, 0)) || OutsideCrown(uv - float2(d.x, 0))
                    || OutsideCrown(uv + float2(0, d.y)) || OutsideCrown(uv - float2(0, d.y))
                    || OutsideCrown(uv + d) || OutsideCrown(uv - d)
                    || OutsideCrown(uv + float2(d.x, -d.y)) || OutsideCrown(uv + float2(-d.x, d.y));
            }

            // 2 ekran pikseli ötedeki 8 komşudan biri boşsa siluet çizgisi.
            bool OnSilhouette(float2 uv)
            {
                float2 d = fwidth(uv) * OUTLINE_PIXELS;
                return Outside(uv + float2(d.x, 0)) || Outside(uv - float2(d.x, 0))
                    || Outside(uv + float2(0, d.y)) || Outside(uv - float2(0, d.y))
                    || Outside(uv + d) || Outside(uv - d)
                    || Outside(uv + float2(d.x, -d.y)) || Outside(uv + float2(-d.x, d.y));
            }

            // Gövdenin içi: enlemler ve koştukça dönen boylamlar.
            float BodyThreads(float2 local, float px)
            {
                float thin = Stroke(Repeat(local.y, LATITUDE_STEP), THREAD_WIDTH, px);
                float x = local.x / BODY_RADIUS;
                if (abs(x) < 1.0)
                {
                    float angle = asin(x) + _WireOrigin.x * ROLL_PER_UNIT;
                    float dist = Repeat(angle, MERIDIAN_STEP) * BODY_RADIUS * sqrt(1.0 - x * x);
                    thin = max(thin, Stroke(dist, THREAD_WIDTH, px));
                }
                return thin;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                int mode = (int)_Mode;
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half alpha = tex.a * input.alpha * RoomClipMask(input.world);
                // Sapan hakkı bitince kol ve el söner (yalnız o iki modda); parlama önceliklidir.
                half spent = mode == MODE_ARM || mode == MODE_HAND ? _Exhausted : 0;
                half3 wire = lerp(lerp(_WireColor.rgb, _CrownSpent.rgb, spent), half3(1, 1, 1), _Flash);
                if (mode == MODE_SOLID) return half4(wire, alpha);

                if (IsCrown(tex.rgb))
                {
                    half3 crown = lerp(lerp(_CrownWire.rgb, _CrownSpent.rgb, _Blend), half3(1, 1, 1), _Flash);
                    return half4(OnCrownEdge(input.uv) ? crown : _FillColor.rgb, alpha);
                }

                float px = max(length(float2(ddx(input.world.x), ddy(input.world.x))), 1e-4);
                half3 col = _FillColor.rgb;
                if (mode == MODE_ARM)
                {
                    // LineRenderer (Tile): uv.x omuzdan dünya boyu, uv.y enine 0..1. Uçlar gövdenin ve elin altında.
                    float edge = fwidth(input.uv.y) * OUTLINE_PIXELS;
                    if (input.uv.y < edge || input.uv.y > 1.0 - edge) return half4(wire, alpha);
                    col = lerp(col, wire, _InnerAlpha * Stroke(Repeat(input.uv.x, ARM_STEP), THREAD_WIDTH, px));
                }
                else
                {
                    if (OnSilhouette(input.uv)) return half4(wire, alpha);
                    if (mode != MODE_HAND)
                        col = lerp(col, wire, _InnerAlpha * BodyThreads(input.world - _WireOrigin.xy, px));
                }
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
