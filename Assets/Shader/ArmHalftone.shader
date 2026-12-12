// Tutunan kolun halftone yükü (docs/kol-gorseli-plani.md KV5). Köşe rengi (kol rengi) üstüne 45° döndürülmüş,
// dünya uzayına kilitli nokta ızgarası; nokta yarıçapı yükle elden (uv.x = 1) omza (uv.x = 0) tırmanır.
// Değerler ArmVisual'dan MPB ile gelir (ArmVisualSettingsSO). _Tension = 0 iken düz renk: boştaki kol,
// hayalet kolu ve süpürme izi mesh'i aynı materyali property vermeden kullanır.
Shader "Custom/ArmHalftone"
{
    Properties
    {
        _DotColor ("Dot Color", Color) = (0.784, 0.251, 0.102, 1)
        _Tension ("Tension", Range(0,1)) = 0
        _DotSpacing ("Dot Spacing (units)", Float) = 0.28
        _DotMaxRadius ("Dot Max Radius (units)", Float) = 0.11
        _TensionGain ("Tension Gain", Float) = 1.5
        _ShoulderFalloff ("Shoulder Falloff", Float) = 1.1
        _DotBase ("Dot Base", Float) = 0.15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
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
            #include "RisoCircle.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                fixed4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color  : COLOR;
                float2 uv     : TEXCOORD0;
                float2 world  : TEXCOORD1;
            };

            fixed4 _DotColor;
            float _Tension;
            float _DotSpacing;
            float _DotMaxRadius;
            float _TensionGain;
            float _ShoulderFalloff;
            float _DotBase;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.color = IN.color;
                OUT.uv = IN.uv;
                OUT.world = mul(unity_ObjectToWorld, IN.vertex).xy;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 col = IN.color;

                float2 q = float2(IN.world.x + IN.world.y, IN.world.y - IN.world.x) * 0.7071068 / _DotSpacing;
                float2 p = (frac(q) - 0.5) * _DotSpacing; // en yakın nokta merkezine uzaklık, dünya birimi
                float radius = saturate(_Tension * _TensionGain - (1.0 - IN.uv.x) * _ShoulderFalloff + _DotBase)
                               * _DotMaxRadius * step(1e-4, _Tension);
                // Yarıçap 0'da yumuşatma yarım piksellik leke bırakmasın.
                float ink = Circle(p, 0, radius) * step(1e-3, radius);

                col.rgb = lerp(col.rgb, _DotColor.rgb, ink);
                return col;
            }
        ENDCG
        }
    }
}
