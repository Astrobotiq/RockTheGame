Shader "RockTheGame/FairyBody"
{
    // C2 kelebek peri (docs/peri-kavanoz-mercek-plani.md, MK3): kırmızı üst ve sarı alt kanat, ince dik gövde, iki anten.
    // Serbestken çevresinde yanıp sönen dört adet dört köşeli parıltı. Cam içinde (_InGlass 1) biraz küçük ve parıltısız;
    // kontur ve gövde rengi camın içine (arka planın tersine) göre seçilir.
    // Koordinatlar 1x'te dünya birimi, quad _QuadRect'i kaplar. Alfa SpriteRenderer renginden (Fairy.SetAlpha).
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        _QuadRect ("Quad Rect (local minX,minY,maxX,maxY)", Vector) = (-1.75, -1.75, 1.75, 1.75)

        _InkColor ("Ink", Color) = (0.0784, 0.0471, 0.1098, 1)
        _CreamColor ("Cream", Color) = (1, 0.984, 0.878, 1)
        _UpperWingColor ("Üst kanat", Color) = (0.9882, 0.1176, 0, 1)
        _LowerWingColor ("Alt kanat", Color) = (0.9882, 0.6824, 0.0157, 1)
        _FlapSpeed ("Kanat çırpma (rad/s)", Float) = 9
        _InGlass ("Cam içinde (0/1)", Float) = 0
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
            float _FlapSpeed, _InGlass;
            float4 _InkColor, _CreamColor, _UpperWingColor, _LowerWingColor;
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

            // Doğru parçasına uzaklık (anten).
            float segment(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                return length(pa - ba * saturate(dot(pa, ba) / dot(ba, ba)));
            }

            fixed4 frag (fj_v2f i) : SV_Target
            {
                float2 p = lerp(_QuadRect.xy, _QuadRect.zw, i.uv.xy);
                float t = _Time.y;
                bool inGlass = _InGlass > 0.5;
                float backdropDark = step(0.5, _BackdropDark);
                float dark = inGlass ? 1.0 - backdropDark : backdropDark;
                float3 edge = lerp(_InkColor.rgb, _CreamColor.rgb, dark);
                float4 col = 0;

                float2 m = inGlass ? p / 0.84 : p;

                // Kanatlar: yatayda daralıp açılır; iki yan |x| ile aynalanır.
                float flap = 0.55 + 0.45 * abs(sin(t * _FlapSpeed));
                float2 w = float2(abs(m.x) / flap, m.y);
                float upper = fj_ellipse(fj_rot(w - float2(0.58, 0.45), -0.5236), float2(0.52, 0.36));
                col = fj_over(col, _UpperWingColor.rgb, fj_fill(upper));
                col = fj_over(col, edge, fj_stroke(upper, 0.13));
                float lower = fj_ellipse(w - float2(0.38, -0.35), float2(0.3, 0.36));
                col = fj_over(col, _LowerWingColor.rgb, fj_fill(lower));
                col = fj_over(col, edge, fj_stroke(lower, 0.13));

                // Gövde ve antenler.
                float body = fj_ellipse(m - float2(0.0, -0.05), float2(0.13, 0.52));
                col = fj_over(col, edge, fj_fill(body));
                if (dark > 0.5) col = fj_over(col, _InkColor.rgb, fj_stroke(body, 0.07));
                float2 a = float2(abs(m.x), m.y);
                // Uçlar mockup'tan (0.8) yüksek: elips kanatlar merkeze yakın daha yüksek, anteni yutuyordu.
                float antenna = min(segment(a, float2(0.0, 0.42), float2(0.08, 0.86)), segment(a, float2(0.08, 0.86), float2(0.34, 1.02)));
                col = fj_over(col, edge, fj_fill(antenna - 0.04));

                // Toplanabilirlik parıltıları (yalnızca serbestken; halka yok, node'larla karışmasın).
                if (!inGlass)
                {
                    float3 spark = dark > 0.5 ? _CreamColor.rgb : _LowerWingColor.rgb;
                    [unroll] for (int k = 0; k < 4; k++)
                    {
                        float angle = k * 1.5708 + t * 1.1;
                        float size = 0.34 * sin(3.14159 * frac(t * 1.3 + k * 0.25));
                        float star = fj_star4(p - float2(cos(angle), -sin(angle)) * 1.35, max(size, 0.02), max(size, 0.02) * 0.3);
                        float visible = step(0.02, size);
                        col = fj_over(col, spark, fj_fill(star) * visible);
                        col = fj_over(col, _InkColor.rgb, fj_stroke(star, 0.05) * visible);
                    }
                }

                return col * i.color.a;
            }
        ENDCG
        }
    }
}
