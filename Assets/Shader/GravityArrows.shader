// Yercekimi bolgesi yer tutucu deseni (GravityArrowsVisual): yercekimi yonunde kayan ok uclari, doku yok.
// UV dunya birimi (bolgenin sol-alt kosesinden). _Direction: +1 asagi, -1 yukari (PlayerController.GravitySign ile ayni).
Shader "RockTheGame/World/GravityArrows"
{
    Properties
    {
        _Color ("Renk (alfa dahil)", Color) = (0.2, 0.5, 1, 0.35)
        _Direction ("Yon (+1 asagi, -1 yukari)", Float) = 1
        _CellSize ("Ok araligi (birim)", Float) = 2
        _ArrowSize ("Ok yari genisligi (birim)", Float) = 0.35
        _Thickness ("Cizgi kalinligi (birim)", Float) = 0.14
        _Speed ("Kayma hizi (birim/sn)", Float) = 1.5
        _FillAlpha ("Zemin alfasi (renk alfasinin orani)", Range(0,1)) = 0.2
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

            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv     : TEXCOORD0;
            };

            fixed4 _Color;
            float _Direction;
            float _CellSize;
            float _ArrowSize;
            float _Thickness;
            float _Speed;
            float _FillAlpha;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.uv;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float cell = max(_CellSize, 0.01);
                // along: yercekimi yonunde artan koordinat; zamanla kayma da o yone.
                float along = -IN.uv.y * _Direction - _Time.y * _Speed;
                float2 p = float2(IN.uv.x / cell, along / cell);
                p = (frac(p) - 0.5) * cell;

                // Ok ucu "V": tepe yercekimi tarafinda (buyuk along).
                float d = abs(p.y + abs(p.x) - _ArrowSize * 0.5) - _Thickness * 0.5;
                d = max(d, abs(p.x) - _ArrowSize);
                float aa = max(fwidth(IN.uv.x), 1e-4);
                float arrow = 1.0 - smoothstep(-aa, aa, d);

                fixed4 color = _Color;
                color.a *= lerp(_FillAlpha, 1.0, arrow);
                return color;
            }
        ENDCG
        }
    }
}
