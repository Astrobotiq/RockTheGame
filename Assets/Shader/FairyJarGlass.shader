Shader "RockTheGame/FairyJarGlass"
{
    // J2 Ben-Day baskı cam kavanoz (docs/peri-kavanoz-gorsel-plani.md, FJV1). Tek quad: silüet SDF, içi soluk kâğıt,
    // kenara doğru büyüyen teal nokta ızgarası, kırmızı/teal kaymış iki kontur (misregistration), eğik beyaz parlama,
    // sarı kapak + ince mürekkep kontur. Mürekkep gövde konturu yok.
    // Koordinatlar kavanozun yerel birimleri: BoxCollider2D 0.8 x 1.0, merkez (0,0); quad _QuadRect'i kaplar.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        _QuadRect ("Quad Rect (local minX,minY,maxX,maxY)", Vector) = (-0.5, -0.57, 0.5, 0.55)

        _InkColor ("Ink", Color) = (0.0784, 0.0471, 0.1098, 1)
        _PaperColor ("Paper (cam içi)", Color) = (0.9451, 0.9020, 0.7804, 0.35)
        _DotColor ("Dot (teal)", Color) = (0.1569, 0.6039, 0.6431, 0.55)
        _RedColor ("Misprint Red", Color) = (0.9882, 0.1176, 0, 0.85)
        _TealColor ("Misprint Teal", Color) = (0.1569, 0.6039, 0.6431, 0.95)
        _LidColor ("Lid", Color) = (0.9882, 0.6824, 0.0157, 1)
        _ShineColor ("Shine", Color) = (1, 1, 1, 0.9)

        _DotPitch ("Dot Pitch (birim)", Float) = 0.084
        _DotMin ("Dot Radius Center (pitch oranı)", Float) = 0.06
        _DotMax ("Dot Radius Edge (pitch oranı)", Float) = 0.48
        _Stroke ("Outline Width", Float) = 0.055
        _RedOffset ("Red Offset", Vector) = (0.032, -0.02, 0, 0)
        _TealOffset ("Teal Offset", Vector) = (-0.028, 0.012, 0, 0)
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
            float4 _QuadRect;
            float4 _InkColor, _PaperColor, _DotColor, _RedColor, _TealColor, _LidColor, _ShineColor;
            float _DotPitch, _DotMin, _DotMax, _Stroke;
            float4 _RedOffset, _TealOffset;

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

            // Boyunlu kavanoz: alt köşeleri yuvarlak gövde + omuzları geniş yuvarlak + dar boyun (kapak altında).
            float jarBody(float2 p)
            {
                float body = fj_roundBox(p - float2(0.0, -0.115), float2(0.4, 0.385), float4(0.17, 0.125, 0.17, 0.125));
                float neck = fj_box(p - float2(0.0, 0.32), float2(0.26, 0.08));
                return min(body, neck);
            }

            fixed4 frag (fj_v2f i) : SV_Target
            {
                float2 p = lerp(_QuadRect.xy, _QuadRect.zw, i.uv.xy);
                float4 col = 0;

                // Cam içi: soluk kâğıt + Ben-Day noktalar (yalnızca gövdenin içinde).
                float d = jarBody(p);
                float inside = fj_fill(d);
                col = fj_over(col, _PaperColor.rgb, _PaperColor.a * inside);

                float row = floor(p.y / _DotPitch + 0.5);
                float shift = fmod(abs(row), 2.0) * 0.5 * _DotPitch;
                float cx = floor((p.x - shift) / _DotPitch + 0.5) * _DotPitch + shift;
                float2 c = float2(cx, row * _DotPitch);
                float e = abs(cx) / 0.4;
                float r = _DotPitch * lerp(_DotMin, _DotMax, saturate(e * e));
                float dot = fj_fill(length(p - c) - r);
                col = fj_over(col, _DotColor.rgb, _DotColor.a * dot * inside);

                // Kaymış iki kontur: kırmızı sağ-aşağı, teal sol-yukarı.
                col = fj_over(col, _RedColor.rgb, _RedColor.a * fj_stroke(jarBody(p - _RedOffset.xy), _Stroke));
                col = fj_over(col, _TealColor.rgb, _TealColor.a * fj_stroke(jarBody(p - _TealOffset.xy), _Stroke));

                // Sol üstte eğik ince parlama.
                float shine = fj_ellipse(fj_rot(p - float2(-0.22, -0.035), 0.35), float2(0.05, 0.16));
                col = fj_over(col, _ShineColor.rgb, _ShineColor.a * fj_fill(shine) * inside);

                // Düz sarı kapak, ince mürekkep kontur.
                float lid = fj_box(p - float2(0.0, 0.4375), float2(0.3, 0.0625));
                col = fj_over(col, _LidColor.rgb, _LidColor.a * fj_fill(lid));
                col = fj_over(col, _InkColor.rgb, _InkColor.a * fj_stroke(lid, 0.04));

                return col * i.color.a;
            }
        ENDCG
        }
    }
}
