Shader "RockTheGame/FairyJarGlass"
{
    // C2 "Ters Mercek" kavanoz (docs/peri-kavanoz-mercek-plani.md, MK2). Tek quad: boyunlu gövde SDF, kalın dış kontur,
    // içinde arka planın tersi iri desen (açık zeminde mürekkep üstünde şekil konturları, koyu zeminde kâğıt üstünde
    // çapraz çizgiler). Desen kavanoz yürüdükçe ters yöne kayar (_LensOrigin). Kırmızı kapak, krem kareler.
    // Açık/koyu bilgisi global _BackdropDark (LevelBackdropStyle).
    // Koordinatlar kavanozun yerel birimleri (kök ölçek 2'den önce); quad _QuadRect'i kaplar.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        _QuadRect ("Quad Rect (local minX,minY,maxX,maxY)", Vector) = (-0.72, -0.85, 0.72, 0.85)

        _InkColor ("Ink", Color) = (0.0784, 0.0471, 0.1098, 1)
        _CreamColor ("Cream", Color) = (1, 0.984, 0.878, 1)
        _PaperColor ("Paper (koyu zeminde cam içi)", Color) = (0.9451, 0.9020, 0.7804, 1)
        _HatchColor ("Tarama içi çizgi", Color) = (0.1882, 0.2039, 0.4275, 0.75)
        _CircleColor ("Daire", Color) = (0.1216, 0.7176, 0.6980, 1)
        _TriangleColor ("Üçgen", Color) = (0.9608, 0.4784, 0.5569, 1)
        _SquareColor ("Kare", Color) = (0.9922, 0.8510, 0.5412, 1)
        _LidColor ("Lid", Color) = (0.9882, 0.1176, 0, 1)
        _ShineColor ("Shine", Color) = (1, 1, 1, 0.3)

        _Outline ("Dış kontur (gövde dışında)", Float) = 0.105
        _InnerEdge ("İç kenar", Float) = 0.06
        [PerRendererData] _LensOrigin ("Lens Origin (dünya, kodla)", Vector) = (0, 0, 0, 0)
        [PerRendererData] _Crack ("Crack (0/1, kodla)", Float) = 0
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

            // Desen ölçüleri dünya birimi (mockup'ın birimi; yerelin 2 katı).
            #define TILE 1.9

            fixed4 _RendererColor;
            float4 _QuadRect, _LensOrigin;
            float4 _InkColor, _CreamColor, _PaperColor, _HatchColor, _CircleColor, _TriangleColor, _SquareColor;
            float4 _LidColor, _ShineColor;
            float _Outline, _InnerEdge, _Crack;
            float _BackdropDark; // global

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

            // İki şeklin yumuşak birleşimi (omuz-boyun).
            float smoothUnion(float a, float b, float k)
            {
                float h = saturate(0.5 + 0.5 * (b - a) / k);
                return lerp(b, a, h) - k * h * (1.0 - h);
            }

            float jarBody(float2 p)
            {
                float body = fj_roundBox(p - float2(0.0, -0.2), float2(0.575, 0.525), float4(0.2, 0.175, 0.2, 0.175));
                float neck = fj_box(p - float2(0.0, 0.4), float2(0.36, 0.1));
                return smoothUnion(body, neck, 0.06);
            }

            // Doğru parçasına uzaklık.
            float segment(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                return length(pa - ba * saturate(dot(pa, ba) / dot(ba, ba)));
            }

            // Cam içi desen. q: desen uzayı (dünya birimi, y aşağı); aa: bir pikselin q cinsinden boyu.
            // Hücre sınırında uzaklık sıçradığı için fwidth(d) yerine sabit aa kullanılır.
            float3 lens(float2 q, float aa)
            {
                if (_BackdropDark > 0.5)
                {
                    float2 diag = float2(q.y - q.x, q.y + q.x) / (TILE * 0.5);
                    float2 dist = abs(frac(diag + 0.5) - 0.5) * (TILE * 0.5) * 0.70710678;
                    float cover = saturate(0.5 - (min(dist.x, dist.y) - 0.12) / aa);
                    return lerp(_PaperColor.rgb, _HatchColor.rgb, cover * _HatchColor.a);
                }

                float row = floor(q.y / TILE + 0.5);
                float x = q.x - fmod(abs(row), 2.0) * TILE * 0.5;
                float column = floor(x / TILE + 0.5);
                float2 c = float2(x - column * TILE, q.y - row * TILE);
                float kind = floor(fmod(fmod(column + row * 2.0, 3.0) + 3.0, 3.0) + 0.5);

                float d;
                float3 ink;
                if (kind < 0.5)
                {
                    d = abs(length(c) - 0.55);
                    ink = _CircleColor.rgb;
                }
                else if (kind < 1.5)
                {
                    float2 a = float2(-0.65, 0.45), b = float2(0.65, 0.45), top = float2(0.0, -0.65);
                    d = min(segment(c, a, b), min(segment(c, b, top), segment(c, top, a)));
                    ink = _TriangleColor.rgb;
                }
                else
                {
                    d = abs(fj_box(c, float2(0.45, 0.45)));
                    ink = _SquareColor.rgb;
                }
                return lerp(_InkColor.rgb, ink, saturate(0.5 - (d - 0.11) / aa));
            }

            fixed4 frag (fj_v2f i) : SV_Target
            {
                float2 p = lerp(_QuadRect.xy, _QuadRect.zw, i.uv.xy);
                float dark = step(0.5, _BackdropDark);
                float3 edge = lerp(_InkColor.rgb, _CreamColor.rgb, dark);
                float3 rim = lerp(_CreamColor.rgb, _InkColor.rgb, dark);
                float4 col = 0;

                float d = jarBody(p);
                float inside = fj_fill(d);
                col = fj_over(col, edge, fj_fill(d - _Outline));

                // Ters mercek: desen kavanozun hareketinin tersine kayar ve yavaşça aşağı akar. Sarma, desenin kendi
                // periyoduyla (renk ve satır kayması dahil) yapılır, atlama olmaz.
                float2 period = float2(TILE * 3.0, TILE * 6.0);
                float2 offset = -_LensOrigin.xy * 1.6 + float2(0.0, -_Time.y * 0.12);
                offset = frac(offset / period) * period;
                float2 q = p * 2.0 - offset;
                q.y = -q.y;
                col = fj_over(col, lens(q, max(fwidth(p.x) * 2.0, 1e-5)), inside);

                // Solda eğik yansıma bandı.
                float band = fj_quad(p, float2(-0.55, -0.7), float2(-0.375, -0.7), float2(-0.275, 0.4), float2(-0.55, 0.3));
                col = fj_over(col, _ShineColor.rgb, _ShineColor.a * fj_fill(band) * inside);

                col = fj_over(col, rim, fj_stroke(d, _InnerEdge));

                // Kapak: mürekkep konturlu yassı dikdörtgen + beş krem kare.
                float lid = fj_roundBox(p - float2(0.0, 0.615), float2(0.48, 0.125), float4(0.05, 0.05, 0.05, 0.05));
                col = fj_over(col, _LidColor.rgb, _LidColor.a * fj_fill(lid));
                float n = clamp(floor((p.x + 0.36) / 0.17 + 0.5), 0.0, 4.0);
                float square = fj_box(float2(p.x + 0.36 - n * 0.17, p.y - 0.65), float2(0.04, 0.04));
                col = fj_over(col, _CreamColor.rgb, fj_fill(square));
                col = fj_over(col, _InkColor.rgb, _InkColor.a * fj_stroke(lid, 0.065));

                // Dash çatlak karesi: cam içi kâğıt rengine döner, mürekkep kontur ve çatlaklar çıkar.
                if (_Crack > 0.5)
                {
                    col = fj_over(col, _PaperColor.rgb, 0.9 * inside);
                    col = fj_over(col, _InkColor.rgb, fj_stroke(d, 0.077));
                    float c1 = min(segment(p, float2(-0.576, 0.0), float2(-0.144, -0.086)), segment(p, float2(-0.144, -0.086), float2(0.086, 0.173)));
                    c1 = min(c1, segment(p, float2(0.086, 0.173), float2(0.0, 0.432)));
                    c1 = min(c1, segment(p, float2(-0.144, -0.086), float2(-0.274, -0.418)));
                    c1 = min(c1, segment(p, float2(-0.274, -0.418), float2(-0.13, -0.72)));
                    c1 = min(c1, segment(p, float2(0.086, 0.173), float2(0.576, 0.274)));
                    c1 = min(c1, segment(p, float2(-0.144, -0.086), float2(0.245, -0.288)));
                    c1 = min(c1, segment(p, float2(0.245, -0.288), float2(0.576, -0.331)));
                    col = fj_over(col, _InkColor.rgb, fj_fill(c1 - 0.032));
                }

                return col * i.color.a;
            }
        ENDCG
        }
    }
}
