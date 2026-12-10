// Saat node'unun menzil dalgası (docs/saat-node-dalga-plani.md, stil A): mürekkep konturlu tek pirinç halka.
// Node merkezinden ease-out cubic ile yayılır, _Progress = 1'de tam _Radius'ta durur, kalınlaşıp açık pirince döner;
// _Fade ile söner. Bütün ölçüler dünya birimi: quad büyüklüğü değişse de çizgi kalınlığı değişmez.
// Değerleri ClockRangePulse MaterialPropertyBlock ile yazar; quad'ın merkezi dalganın merkezidir.
Shader "Sprites/Custom/ClockRangePulse"
{
    Properties
    {
        _Progress ("Yayılma (0-1)", Range(0, 1)) = 0
        _Fade ("Sönme (0-1)", Range(0, 1)) = 0
        _Radius ("Menzil (dünya)", Float) = 10
        _Width ("Halka kalınlığı (dünya)", Float) = 0.3
        _EdgeWidthMul ("Sınırda kalınlık çarpanı", Float) = 1.4
        _InkWidth ("Mürekkep kontur, kenar başına (dünya)", Float) = 0.11
        _Color ("Pirinç", Color) = (0.988, 0.682, 0.016, 1)
        _GlowColor ("Sınır parıltısı", Color) = (1, 0.878, 0.541, 1)
        _InkColor ("Mürekkep", Color) = (0.078, 0.047, 0.110, 1)
        _Flash ("Sınır parlaması: beyaza karışım (0-1)", Range(0, 1)) = 0

        _RoomClipRect ("Room Clip Rect (world minX,minY,maxX,maxY)", Vector) = (-100000,-100000,100000,100000)
        _RoomClipSoftness ("Room Clip Softness (world)", Float) = 0.25
    }

    SubShader
    {
        // DisableBatching: merkez unity_ObjectToWorld'den okunur; batch'lenen quad'da o birim matris olur.
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "RoomClip.cginc"

            float _Progress, _Fade, _Radius, _Width, _EdgeWidthMul, _InkWidth, _Flash;
            fixed4 _Color, _GlowColor, _InkColor;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 world : TEXCOORD0;
                float2 centre : TEXCOORD1;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                o.centre = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xy;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float p = saturate(_Progress);
                float inverse = 1.0 - p;
                float radius = _Radius * (1.0 - inverse * inverse * inverse);
                float atEdge = step(0.9999, p);

                float halfWidth = 0.5 * _Width * lerp(1.0, _EdgeWidthMul, atEdge);
                float d = length(i.world - i.centre);
                float fromLine = abs(d - radius);
                float aa = max(fwidth(d), 1e-4);

                float brass = saturate((halfWidth - fromLine) / aa + 0.5);
                float line_ = saturate((halfWidth + _InkWidth - fromLine) / aa + 0.5);

                fixed4 ring = lerp(_Color, _GlowColor, atEdge);
                ring.rgb = lerp(ring.rgb, 1.0, saturate(_Flash));
                fixed4 col = lerp(_InkColor, ring, brass);
                col.a *= line_ * (1.0 - saturate(_Fade)) * RoomClipMask(i.world);
                return col;
            }
            ENDCG
        }
    }
}
