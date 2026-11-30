Shader "RockTheGame/FairyBody"
{
    // P1 peri (FJV3): krem çekirdek (sarı iç halka + mürekkep kontur), iki yanda şeffaf açık mavi hızlı çırpan kanatlar,
    // çevresinde dönen üç küçük dört köşeli yıldız. Yumuşak radyal hale yok. Işık ayrı (FairyComicLight), peri onun üstünde.
    // Koordinatlar perinin yerel birimleri, quad _QuadRect'i kaplar. Alfa SpriteRenderer renginden (Fairy.SetAlpha).
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        _QuadRect ("Quad Rect (local minX,minY,maxX,maxY)", Vector) = (-0.4, -0.4, 0.4, 0.4)
        _Unit ("Mockup Unit (s)", Float) = 0.025

        _InkColor ("Ink", Color) = (0.0784, 0.0471, 0.1098, 1)
        _CoreColor ("Core", Color) = (1, 0.984, 0.878, 1)
        _RimColor ("Core Rim (yellow)", Color) = (0.9882, 0.6824, 0.0157, 1)
        _WingColor ("Wing", Color) = (0.8235, 0.9412, 1, 0.75)
        _StarColor ("Star", Color) = (1, 1, 1, 1)
        _FlapFps ("Flap Poses per Second (iki poz)", Float) = 12
        _StarSpeed ("Star Orbit Speed (rad/s)", Float) = 2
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
            float _Unit, _FlapFps, _StarSpeed;
            float4 _InkColor, _CoreColor, _RimColor, _WingColor, _StarColor;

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
                float s = _Unit;
                float2 p = lerp(_QuadRect.xy, _QuadRect.zw, i.uv.xy) / s; // mockup birimi
                float t = _Time.y;
                float4 col = 0;

                // Kanatlar: dış uçları hafif aşağı; iki sabit poz arasında atlar (açık / kapalı).
                float flap = fmod(floor(t * _FlapFps), 2.0) < 0.5 ? 1.0 : 0.4;
                [unroll] for (int k = 0; k < 2; k++)
                {
                    float side = k == 0 ? -1.0 : 1.0;
                    float2 q = fj_rot(p - float2(side * 6.0, 2.0), side * 0.5);
                    float w = fj_ellipse(q, float2(5.0, max(3.0 * flap, 0.4)));
                    col = fj_over(col, _WingColor.rgb, _WingColor.a * fj_fill(w));
                    col = fj_over(col, _InkColor.rgb, _InkColor.a * fj_stroke(w, 1.1));
                }

                // Çekirdek: krem, ince sarı iç halka, mürekkep kontur.
                float c = length(p) - 4.0;
                col = fj_over(col, _CoreColor.rgb, _CoreColor.a * fj_fill(c));
                col = fj_over(col, _RimColor.rgb, _RimColor.a * fj_stroke(c + 1.2, 1.0));
                col = fj_over(col, _InkColor.rgb, _InkColor.a * fj_stroke(c, 1.6));

                // Dönen üç yıldız (açık zeminde kaybolmasın diye ince mürekkep konturlu).
                [unroll] for (int j = 0; j < 3; j++)
                {
                    float an = t * _StarSpeed + j * 2.1;
                    float2 sp = float2(cos(an) * 11.0, sin(an) * 9.0);
                    float st = fj_star4(p - sp, 2.6, 0.9);
                    col = fj_over(col, _StarColor.rgb, _StarColor.a * fj_fill(st));
                    col = fj_over(col, _InkColor.rgb, _InkColor.a * fj_stroke(st, 0.5));
                }

                return col * i.color.a;
            }
        ENDCG
        }
    }
}
