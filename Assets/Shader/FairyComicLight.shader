Shader "RockTheGame/FairyComicLight"
{
    // P5 çizgi roman ışığı (FJV3): perinin çevresinde yalnızca dörtgenlerden oluşan 3 sert kenarlı, düzensiz çokgen.
    // Her biri kendi hızında döner, boyları hafifçe titrer. Degrade yok: çakışan yerler basamaklı parlar.
    // İki malzemeyle iki SpriteRenderer'da çizilir (URP 2D tek pass çiziyor):
    //   _Mode 0 (Screen): sıcak krem-sarı screen karışımı. Blend One OneMinusSrcColor.
    //   _Mode 1 (Tint):   ince sıcak sarı normal katman (kırık beyaz zeminde screen görünmez) + kaymış pembe kenar çizgisi.
    //                     Blend One OneMinusSrcAlpha.
    // Sıralama: kavanoz camının ve konturunun üstünde, perinin (FairyBody) altında. Alfa SpriteRenderer renginden.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        _QuadRect ("Quad Rect (local minX,minY,maxX,maxY)", Vector) = (-0.75, -0.75, 0.75, 0.75)
        _Unit ("Size Unit (kavanoz genişliği / 40)", Float) = 0.02

        [Enum(Screen,0,Tint,1)] _Mode ("Mode", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 6

        _ScreenColor ("Screen Light", Color) = (1, 0.8039, 0.5098, 0.42)
        _TintColor ("Tint (normal)", Color) = (1, 0.7255, 0.1569, 0.16)
        _EdgeColor ("Edge Line (pink)", Color) = (1, 0.3137, 0.5098, 0.4)
        _EdgeWidth ("Edge Width (unit)", Float) = 1
        _EdgeOffset ("Edge Offset (unit)", Vector) = (1.3, -0.9, 0, 0)
        _Sizes ("Sizes (unit)", Vector) = (30, 22, 14, 0)
        _Spins ("Spins (rad/s)", Vector) = (0.15, -0.25, 0.4, 0)
        _Flicker ("Flicker Amount", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        Blend [_SrcBlend] [_DstBlend]

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "FairyJarCommon.cginc"

            fixed4 _RendererColor;
            float4 _QuadRect;
            float _Unit, _Mode, _EdgeWidth, _Flicker;
            float4 _ScreenColor, _TintColor, _EdgeColor, _EdgeOffset, _Sizes, _Spins;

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

            // Dörtgen L: köşe açıları ve yarıçap çarpanları mockup'tan (fairy-jar-yonler.html, COMIC_LIGHT).
            float lightQuad(float2 p, int L, float t, float flick)
            {
                float4 ang = L == 0 ? float4(-0.3, 0.9, 2.6, 4.1) : (L == 1 ? float4(0.5, 1.9, 3.7, 5.1) : float4(0.1, 1.7, 3.3, 4.8));
                float4 rad = L == 0 ? float4(1, 0.8, 1.05, 0.75) : (L == 1 ? float4(1, 0.85, 1, 0.8) : float4(0.9, 1, 0.85, 1));
                float size = (L == 0 ? _Sizes.x : (L == 1 ? _Sizes.y : _Sizes.z)) * flick;
                float spin = (L == 0 ? _Spins.x : (L == 1 ? _Spins.y : _Spins.z)) * t;
                float4 a = ang + spin;
                float4 r = rad * size;
                return fj_quad(p,
                    float2(cos(a.x), sin(a.x)) * r.x, float2(cos(a.y), sin(a.y)) * r.y,
                    float2(cos(a.z), sin(a.z)) * r.z, float2(cos(a.w), sin(a.w)) * r.w);
            }

            fixed4 frag (fj_v2f i) : SV_Target
            {
                float2 p = lerp(_QuadRect.xy, _QuadRect.zw, i.uv.xy) / _Unit;
                float t = _Time.y;
                float flick = 1.0 + _Flicker * (0.03 * sin(t * 7.0) + 0.02 * sin(t * 13.3));
                float alpha = i.color.a;

                if (_Mode < 0.5)
                {
                    // Screen: 1 - Π(1 - c·a). Çıktı rgb; Blend One OneMinusSrcColor ile zemine screen olur.
                    float3 keep = 1;
                    [unroll] for (int L = 0; L < 3; L++)
                        keep *= 1.0 - _ScreenColor.rgb * (_ScreenColor.a * alpha * fj_fill(lightQuad(p, L, t, flick)));
                    return fixed4(1.0 - keep, 0);
                }

                float4 col = 0;
                [unroll] for (int L = 0; L < 3; L++)
                    col = fj_over(col, _TintColor.rgb, _TintColor.a * fj_fill(lightQuad(p, L, t, flick)));
                [unroll] for (int E = 0; E < 3; E++)
                    col = fj_over(col, _EdgeColor.rgb, _EdgeColor.a * fj_stroke(lightQuad(p - _EdgeOffset.xy, E, t, flick), _EdgeWidth));
                return col * alpha;
            }
        ENDCG
        }
    }
}
