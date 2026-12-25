// Hayaletin tek renk izleri ve tozları (docs/hayalet-efekt-plani.md, HZ1). Saydam şeritler üst üste gelince koyulaşmasın diye
// her piksel karede bir kez boyanır (stencil'in 128 biti): önde görünmesi gereken önce çizilir.
// Mürekkep çizgi boşluktur: alfası 0'dır ama pikselin yerini kapatır. İzde köşe alfasından, tozda dokunun renginden gelir.
Shader "Sprites/Custom/GhostEffect"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Doku", 2D) = "white" {}
        _InkColor ("Renk ve görünürlük", Color) = (0.227, 0.216, 0.275, 0.55)
        _GapColor ("Boşluk sayılan doku rengi", Color) = (0.114, 0.102, 0.141, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Stencil
        {
            Ref 128
            ReadMask 128
            WriteMask 128
            Comp NotEqual
            Pass Replace
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _InkColor, _GapColor;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed alpha : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.alpha = v.color.a;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                clip(tex.a - 0.1); // boş piksel yer kapatmasın
                fixed fill = smoothstep(0.1, 0.45, distance(tex.rgb, _GapColor.rgb));
                return fixed4(_InkColor.rgb, _InkColor.a * tex.a * fill * i.alpha);
            }
            ENDCG
        }
    }
}
