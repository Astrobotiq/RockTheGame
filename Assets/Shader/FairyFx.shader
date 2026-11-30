Shader "RockTheGame/FairyFx"
{
    // Peri ve kavanozun küçük efektleri (FairyFx.cs). Tek quad, SpriteRenderer rengi dolgu rengi:
    // _Shape 0: dört köşeli yıldız, 1: nokta (damla / toz), 2: halka. Hepsi mürekkep konturlu, açık zeminde okunsun.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [Enum(Star,0,Dot,1,Ring,2)] _Shape ("Shape", Float) = 0
        _InkColor ("Ink", Color) = (0.0784, 0.0471, 0.1098, 1)
        _InkWidth ("Ink Width (quad oranı)", Float) = 0.08
        _RingWidth ("Ring Width (quad oranı)", Float) = 0.07
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "FairyJarCommon.cginc"

            fixed4 _RendererColor;
            float4 _InkColor;
            float _Shape, _InkWidth, _RingWidth;

            fj_v2f vert (fj_appdata v)
            {
                fj_v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _RendererColor;
                return o;
            }

            fixed4 frag (fj_v2f i) : SV_Target
            {
                float2 p = i.uv.xy - 0.5;
                float d;
                if (_Shape > 1.5) d = abs(length(p) - (0.5 - _InkWidth - _RingWidth)) - _RingWidth;
                else if (_Shape > 0.5) d = length(p) - (0.5 - _InkWidth);
                else d = fj_star4(p, 0.5 - _InkWidth, 0.16);

                float4 col = 0;
                col = fj_over(col, i.color.rgb, fj_fill(d));
                col = fj_over(col, _InkColor.rgb, _InkColor.a * fj_stroke(d, _InkWidth));
                return col * i.color.a;
            }
        ENDCG
        }
    }
}
