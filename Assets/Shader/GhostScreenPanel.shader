// Hayalet ekranının panosu (docs/systems/ghost-screen.md). Ölçüler dünya birimi; mockup'ta 45 px = 1 birim
// (docs/ui-research/hayalet-ekran/index.html: wireHalo, wireNode, ball, panel).
Shader "Unlit/GhostScreenPanel"
{
    Properties
    {
        [NoScaleOffset] _RampTex ("Ramp Texture (node halkası)", 2D) = "white" {}
        // Bilerek UnityPerMaterial dışında: shader SRP Batcher'a girerse materyalden yazılan diziler (pano dikdörtgenleri,
        // node'lar) iki pano aynı anda çizilirken birbirine karışıyor.
        [HideInInspector] _GhostNodeCount ("Node Count", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        // LightMode etiketi yok: 2D renderer da hayalet ekranının temiz dokusu da aynı pass'i çizer.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "RoomClip.cginc"

            #define GROUND  fixed3(0.0157, 0.0627, 0.0471)  // #04100c
            #define WIRE    fixed3(0.3843, 1.0, 0.6039)     // #62ff9a
            #define FRAME   fixed3(0.1843, 0.6039, 0.3608)  // #2f9a5c
            #define INK     fixed3(0.1137, 0.1020, 0.1412)  // #1d1a24

            #define INK_WIDTH   0.10
            #define FRAME_WIDTH 0.11
            #define RING_WIDTH  0.045
            #define BALL_RADIUS 0.98
            #define BRACKET     1.378
            #define TAU 6.2831853
            #define REFILL_DISC    fixed3(0.1216, 0.4196, 0.2745)  // #1f6b45
            #define REFILL_RADIUS  1.7
            #define REFILL_BRACKET 2.0
            #define REFILL_RING    3.2
            #define REFILL_BURST   0.35

            sampler2D _RampTex;
            float4 _GhostNodes[8];   // xy: dünya konumu, z: tutuldu, w: yok
            float _GhostNodeCount;
            float4 _GhostRefills[4]; // xy: dünya konumu, z: alınalı beri (<0 alınmadı), w: yok
            float _GhostRefillCount;
            float _GhostRefillDisc;
            float _GhostTime; // ölçeksiz, pause'da durur (GhostScreenPanel.Advance)

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 world : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(vertex);
                o.world = mul(unity_ObjectToWorld, vertex).xy;
                return o;
            }

            // Uzaklığa göre kenarı yumuşatılmış çizgi.
            float Stroke(float dist, float width, float px)
            {
                return saturate((width * 0.5 - abs(dist)) / px + 0.5);
            }

            float EllipseDist(float2 p, float2 r)
            {
                float k0 = length(p / r);
                float k1 = length(p / (r * r));
                return k0 * (k0 - 1.0) / max(k1, 1e-4);
            }

            // Kenar sayılmak için noktanın herhangi bir dikdörtgenin içinde olması yeter: iç birleşime çizgi gelmez.
            bool InPanel(float2 p)
            {
                int count = (int)_RoomClipRectCount;
                bool inside = false;
                for (int i = 0; i < 8; i++)
                    if (i < count)
                        inside = inside || (all(p >= _RoomClipRects[i].xy - 0.001) && all(p <= _RoomClipRects[i].zw + 0.001));
                return inside;
            }

            bool NearEdge(float2 p, float d)
            {
                return !InPanel(p + float2(d, 0)) || !InPanel(p + float2(-d, 0))
                    || !InPanel(p + float2(0, d)) || !InPanel(p + float2(0, -d))
                    || !InPanel(p + float2(d, d)) || !InPanel(p + float2(-d, d))
                    || !InPanel(p + float2(d, -d)) || !InPanel(p + float2(-d, -d));
            }

            fixed3 RingColor(int i)
            {
                fixed3 c = tex2Dlod(_RampTex, float4((i - 0.5) / 10.0, 0.5, 0, 0)).rgb;
                // Koyu zeminde kaybolan iki renk açılır.
                if (distance(c, fixed3(0.0157, 0.3451, 0.4235)) < 0.02) return fixed3(0.1216, 0.5451, 0.6392); // #04586c -> #1f8ba3
                if (distance(c, fixed3(0.2118, 0.1765, 0.4392)) < 0.02) return fixed3(0.4157, 0.3725, 0.7686); // #362d70 -> #6a5fc4
                return c;
            }

            // Dolu halkanın tel karşılığı: aynı yarıçaplar, arkasında yavaş dönen ışınlar.
            fixed3 Halo(fixed3 col, float2 p, float px)
            {
                float r = length(p);
                if (r > 10.0 + RING_WIDTH) return col;

                int i = (int)floor(r + 0.5);
                if (i >= 1 && i <= 10)
                {
                    float q = i / 10.0;
                    float f = q > 0.4 ? pow(saturate(1.0 - (q - 0.4) / 0.6), 0.96) : 1.0;
                    col = lerp(col, RingColor(i), (0.18 + 0.5 * f) * Stroke(r - i, RING_WIDTH, px));
                }

                if (r >= 1.33 && r <= 10.0)
                {
                    float step = TAU / 24.0;
                    float a = atan2(p.y, p.x) + _GhostTime * 0.05; // mockup'taki yön: saat yönünde
                    float off = a - round(a / step) * step;
                    col = lerp(col, WIRE, 0.1 * Stroke(sin(off) * r, 0.022, px));
                }
                return col;
            }

            // Tel küre (ball()) ve dört köşe ayracı. Tutulunca beyaz ve %8 titreşir.
            fixed3 Node(fixed3 col, float2 p, float grabbed, float px)
            {
                if (max(abs(p.x), abs(p.y)) > BRACKET + 0.1) return col;

                fixed3 wire = grabbed > 0.5 ? fixed3(1, 1, 1) : WIRE;
                float radius = BALL_RADIUS * (grabbed > 0.5 ? 1.0 + 0.08 * sin(_GhostTime * 22.0) : 1.0);
                float r = length(p);
                col = lerp(col, GROUND, saturate((radius - r) / px + 0.5));

                float thin = 0.0;
                float rot = _GhostTime * 0.9;
                for (int i = 0; i < 5; i++) // boylamlar
                {
                    float a = max(abs(cos(rot + i * TAU / 10.0)) * radius, 0.02);
                    thin = max(thin, Stroke(EllipseDist(p, float2(a, radius)), 0.033, px));
                }
                for (int k = -1; k <= 1; k++) // enlemler: yalnız öndeki (alt) yay
                {
                    float q = k * 0.5;
                    float w = radius * sqrt(1.0 - q * q);
                    float2 local = p + float2(0, q * radius);
                    if (local.y <= 0.0)
                        thin = max(thin, Stroke(EllipseDist(local, float2(w, w * 0.22)), 0.033, px));
                }
                col = lerp(col, wire, 0.55 * thin);
                col = lerp(col, wire, Stroke(r - radius, grabbed > 0.5 ? 0.089 : 0.067, px));

                float2 m = abs(p);
                float leg = 0.0;
                if (m.y >= 0.978 && m.y <= BRACKET + 0.022) leg = Stroke(m.x - BRACKET, 0.044, px);
                if (m.x >= 0.978 && m.x <= BRACKET + 0.022) leg = max(leg, Stroke(m.y - BRACKET, 0.044, px));
                return lerp(col, wire, 0.7 * leg);
            }

            // Yenileyicinin (kelebek) arkası: koyu yeşil disk ve dört köşe ayracı. Alınınca ayraçlar beyaz parlayıp söner,
            // bir halka açılır.
            fixed3 Refill(fixed3 col, float2 p, float age, float px)
            {
                if (max(abs(p.x), abs(p.y)) > REFILL_RING + 0.1) return col;
                float r = length(p);
                if (_GhostRefillDisc > 0.5)
                    col = lerp(col, REFILL_DISC, saturate((REFILL_RADIUS - r) / px + 0.5));

                float burst = age < 0.0 ? 0.0 : saturate(age / REFILL_BURST);
                float2 m = abs(p);
                float leg = 0.0;
                if (m.y >= REFILL_BRACKET - 0.55 && m.y <= REFILL_BRACKET + 0.03)
                    leg = Stroke(m.x - REFILL_BRACKET, 0.066, px);
                if (m.x >= REFILL_BRACKET - 0.55 && m.x <= REFILL_BRACKET + 0.03)
                    leg = max(leg, Stroke(m.y - REFILL_BRACKET, 0.066, px));
                col = lerp(col, age < 0.0 ? WIRE : fixed3(1, 1, 1), (1.0 - burst) * leg);

                if (age >= 0.0 && burst < 1.0)
                {
                    float ring = lerp(REFILL_RADIUS, REFILL_RING, burst);
                    col = lerp(col, fixed3(1, 1, 1), (1.0 - burst) * Stroke(r - ring, 0.089, px));
                }
                return col;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 world = IN.world;
                float px = max(fwidth(world.x), 1e-4);

                if (NearEdge(world, INK_WIDTH)) return fixed4(INK, 1);
                if (NearEdge(world, INK_WIDTH + FRAME_WIDTH)) return fixed4(FRAME, 1);

                fixed3 col = GROUND;
                int count = (int)_GhostNodeCount;
                for (int i = 0; i < 8; i++)
                    if (i < count && _GhostNodes[i].w < 0.5) col = Halo(col, world - _GhostNodes[i].xy, px);
                for (int k = 0; k < 4; k++)
                    if (k < (int)_GhostRefillCount && _GhostRefills[k].w < 0.5)
                        col = Refill(col, world - _GhostRefills[k].xy, _GhostRefills[k].z, px);
                for (int j = 0; j < 8; j++)
                    if (j < count && _GhostNodes[j].w < 0.5)
                        col = Node(col, world - _GhostNodes[j].xy, _GhostNodes[j].z, px);

                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
