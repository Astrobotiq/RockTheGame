Shader "RockTheGame/FlagCloth"
{
    // Yarış bayrağı (Efekt Stüdyosu D.bayrak "Dönen kareler"): bayrak alınınca bezdeki 6x4 kare soldan sağa döner,
    // arkasında sarı görünür ve dama renkleri yer değiştirip öyle kalır. _Flip = geçen süre / süre çarpanı (-1 kapalı).
    // Kare ızgarası "Checkpoint (Flag ...)(64x64)" şeridindeki bezin piksel dikdörtgenine göredir.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Flip ("Flip", Float) = -1
        _Cloth ("Bez: x, y, genişlik, yükseklik (kare içi piksel)", Vector) = (25, 22, 24, 16)
        _FrameSize ("Kare genişliği (piksel)", Float) = 64
        _Dark ("Koyu kare", Color) = (0.2824, 0.2784, 0.3569, 1)
        _Light ("Açık kare", Color) = (0.8471, 0.8824, 0.8941, 1)
        _LightShade ("Açık gölge", Color) = (0.6863, 0.7333, 0.7647, 1)
        _DarkShade ("Koyu gölge (kontur rengi)", Color) = (0.1294, 0.1216, 0.1882, 1)
        _Back ("Arka yüz", Color) = (0.9882, 0.6824, 0.0157, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Cloth, _Dark, _Light, _LightShade, _DarkShade, _Back;
            float _Flip, _FrameSize;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            // Dis kontur: ustu, alti ya da sagi saydam piksel. Koyu golge ile ayni renk, konumla ayrilir.
            bool Contour(float2 uv)
            {
                float2 t = _MainTex_TexelSize.xy;
                return tex2Dlod(_MainTex, float4(uv + float2(0, t.y), 0, 0)).a < 0.5
                    || tex2Dlod(_MainTex, float4(uv - float2(0, t.y), 0, 0)).a < 0.5
                    || tex2Dlod(_MainTex, float4(uv + float2(t.x, 0), 0, 0)).a < 0.5;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                float2 sampled = i.uv;
                float2 px = i.uv * _MainTex_TexelSize.zw;
                float frameStart = floor(px.x / _FrameSize) * _FrameSize;
                float2 local = float2(px.x - frameStart, px.y) - _Cloth.xy;
                if (_Flip < 0 || any(local < 0) || any(local >= _Cloth.zw)) return col * i.color;

                float2 cell = _Cloth.zw / float2(6, 4);
                float2 index = floor(local / cell);
                float q = (_Flip - 0.22 - index.x * 0.075 - index.y * 0.02) / 0.2;
                if (q <= 0) return col * i.color;

                if (q < 1)
                {
                    float z = abs(cos(q * 3.14159265));
                    float center = (index.x + 0.5) * cell.x;
                    float away = local.x - center;
                    if (abs(away) > z * cell.x * 0.5)
                        return col.a > 0 ? fixed4(_Back.rgb, col.a) * i.color : col * i.color;
                    float x = center + away / max(z, 0.001);
                    sampled = float2((frameStart + _Cloth.x + x) * _MainTex_TexelSize.x, i.uv.y);
                    col = tex2D(_MainTex, sampled);
                }

                if (q > 0.5 && col.a > 0)
                {
                    if (distance(col.rgb, _Light.rgb) < 0.08) col.rgb = _Dark.rgb;
                    else if (distance(col.rgb, _Dark.rgb) < 0.08) col.rgb = _Light.rgb;
                    else if (distance(col.rgb, _LightShade.rgb) < 0.08) col.rgb = _DarkShade.rgb;
                    else if (distance(col.rgb, _DarkShade.rgb) < 0.08 && !Contour(sampled)) col.rgb = _LightShade.rgb;
                }
                return col * i.color;
            }
        ENDCG
        }
    }
}
