// "Şekerci tentesi" tek yönlü platform görseli (docs/superpowers/specs/2026-11-30-one-way-awning-design.md).
// Quad'ın ÜST kenarı basılan yüzeydir; boyut unity_ObjectToWorld'den okunur (RisoSlab gibi). Quad collider'dan
// aşağı taşar; ters yerçekiminde OneWayAwning y ölçeğini eksiye çevirir, çizim kendiliğinden aynalanır.
// _HitX/_HitAge/_HitStrength'i OneWayAwning verir: vuruşa yakın dilimler kalkıp sönümlenerek oturur.
Shader "Sprites/OneWayAwning"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Colors)]
        _InkColor ("Ink", Color) = (0.078, 0.047, 0.110, 1)       // #140C1C
        _GoldColor ("Gold", Color) = (1.0, 0.824, 0.247, 1)       // #FFD23F
        _VioletColor ("Violet", Color) = (0.294, 0.122, 0.561, 1) // #4B1F8F
        _AmberColor ("Amber", Color) = (0.949, 0.549, 0.0, 1)     // #F28C00

        [Header(Shape in world units)]
        _Deck ("Deck Height", Float) = 0.2
        _ScallopWidth ("Scallop Width", Float) = 0.9
        _Hang ("Hang Below Deck", Float) = 0.55
        _Line ("Outline Width", Float) = 0.08

        [Header(Motion)]
        _SwayAmount ("Idle Sway Amount", Float) = 0.02
        _SwaySpeed ("Idle Sway Speed", Float) = 2
        _KickFrequency ("Kick Frequency", Float) = 14
        _KickDecay ("Kick Decay", Float) = 3.2
        _KickLift ("Kick Lift x Hang", Float) = 0.6
        _KickFalloff ("Kick Falloff (world)", Float) = 1

        [Header(Driven by OneWayAwning)]
        _HitX ("Hit X (from center)", Float) = 0
        _HitAge ("Hit Age", Float) = 100
        _HitStrength ("Hit Strength", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
            "DisableBatching"="True" // boyut unity_ObjectToWorld'den okunuyor; batch'te matris birim olur
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 localPos : TEXCOORD0; // quad merkezine göre, dünya biriminde
                float2 size     : TEXCOORD1;
            };

            fixed4 _Color, _InkColor, _GoldColor, _VioletColor, _AmberColor;
            float _Deck, _ScallopWidth, _Hang, _Line;
            float _SwayAmount, _SwaySpeed, _KickFrequency, _KickDecay, _KickLift, _KickFalloff;
            float _HitX, _HitAge, _HitStrength;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                float3 c0 = float3(unity_ObjectToWorld._m00, unity_ObjectToWorld._m10, unity_ObjectToWorld._m20);
                float3 c1 = float3(unity_ObjectToWorld._m01, unity_ObjectToWorld._m11, unity_ObjectToWorld._m21);
                OUT.size = float2(length(c0), length(c1));
                OUT.localPos = IN.vertex.xy * OUT.size;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.color = IN.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float x = IN.localPos.x;
                float depth = IN.size.y * 0.5 - IN.localPos.y; // yüzeyden aşağı
                float halfWidth = IN.size.x * 0.5;
                float aa = max(fwidth(depth), 1e-4);

                // Basılan yüzey: mürekkep, altın, mor; dilimlerin üstüne çizilir
                if (depth <= _Deck)
                {
                    float band = _Deck / 3.0;
                    float3 deck = depth < band ? _InkColor.rgb : (depth < 2.0 * band ? _GoldColor.rgb : _VioletColor.rgb);
                    if (halfWidth - abs(x) < band) deck = _InkColor.rgb;
                    return fixed4(deck, 1) * IN.color;
                }

                // Tam sayıda dilim
                float count = max(1.0, floor(IN.size.x / max(_ScallopWidth, 0.05) + 0.5));
                float step_ = IN.size.x / count;
                float index = clamp(floor((x + halfWidth) / step_), 0.0, count - 1.0);
                float center = -halfWidth + step_ * (index + 0.5);
                float lx = x - center;

                float lift = 0.0;
                if (_HitAge <= 1.6)
                {
                    float falloff = (center - _HitX) / max(_KickFalloff, 0.01);
                    float k = _HitStrength * exp(-_KickDecay * _HitAge) * sin(_KickFrequency * _HitAge)
                              * exp(-falloff * falloff);
                    lift = abs(k) * _Hang * _KickLift;
                }

                float bottom = _Deck + _Hang - lift + sin(_Time.y * _SwaySpeed + index * 0.6) * _SwayAmount;
                float rx = step_ * 0.5;
                float ry = min(0.4 * step_, 0.55 * _Hang);
                float straight = bottom - ry;

                // Dilim SDF'i: düz yanlar + altta yarım elips
                float d = depth <= straight
                    ? abs(lx) - rx
                    : (length(float2(lx / rx, (depth - straight) / ry)) - 1.0) * min(rx, ry);

                // Kontur kenarın iki yanına yayılır: komşu dilimler tek çizgiyi paylaşır
                float halfLine = _Line * 0.5;
                float alpha = 1.0 - smoothstep(-aa, aa, d - halfLine);
                float ink = smoothstep(-aa, aa, d + halfLine);
                ink = max(ink, step(halfWidth - abs(x), halfLine)); // platform uçları

                float3 fill = fmod(index, 2.0) < 0.5 ? _VioletColor.rgb : _AmberColor.rgb;
                float3 rgb = lerp(fill, _InkColor.rgb, ink);
                return fixed4(rgb, alpha) * IN.color;
            }
        ENDCG
        }
    }
}
