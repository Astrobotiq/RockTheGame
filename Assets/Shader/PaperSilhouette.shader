// Gövdenin düz renkli, kâğıt ve mürekkep kenarlı kopyası (izlerdeki gövde kopyaları; tools/efekt-studyosu flat()).
// Köşe rengi: silüetin rengi ve sönme alfası. TEXCOORD1: karenin uv sınırı, yan kare kenara sızmasın.
Shader "RockTheGame/PaperSilhouette"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Sprite", 2D) = "white" {}
        _Paper ("Kağıt", Color) = (1, 0.973, 0.902, 1)
        _Ink ("Mürekkep", Color) = (0.114, 0.102, 0.141, 1)
        _PaperRadius ("Kağıt kenar (piksel)", Float) = 1.1
        _InkRadius ("Mürekkep kenar (piksel)", Float) = 2
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Paper, _Ink;
            float _PaperRadius, _InkRadius;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 frame : TEXCOORD1; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 frame : TEXCOORD1; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.frame = v.frame;
                o.color = v.color;
                return o;
            }

            float Solid(float2 uv, float4 frame)
            {
                float2 inside = step(frame.xy, uv) * step(uv, frame.zw);
                return tex2Dlod(_MainTex, float4(uv, 0, 0)).a * inside.x * inside.y;
            }

            float Ring(float2 uv, float4 frame, float radius)
            {
                float a = 0;
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * 0.392699;
                    a = max(a, Solid(uv + float2(cos(angle), sin(angle)) * radius * _MainTex_TexelSize.xy, frame));
                }
                return a;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed3 color = i.color.rgb;
                float a = Solid(i.uv, i.frame);
                if (a < 0.5)
                {
                    if (Ring(i.uv, i.frame, _PaperRadius) >= 0.5) color = _Paper.rgb;
                    else if (Ring(i.uv, i.frame, _InkRadius) >= 0.5) color = _Ink.rgb;
                    else discard;
                }
                return fixed4(color, i.color.a);
            }
            ENDCG
        }
    }
}
