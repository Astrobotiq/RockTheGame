Shader "RockTheGame/FairyJarShard"
{
    // Kırık kavanozun parçaları (FJV1, particle). Her parçacık quad'ında rastgele düzensiz 3–5 köşeli bir cam çokgeni:
    // gövdenin teal-şeffaf rengi + ince mürekkep kontur. Rastgelelik custom vertex stream'den (StableRandom.x → TEXCOORD0.z).
    // _Shape 1: kapak parçası (kare quad içinde sarı yassı dikdörtgen + mürekkep kontur).
    // _Shape 2: zincir boncuğu (daire, rengi particle renginden, mürekkep kontur; FairyJarChainScatter).
    // Solma particle'ın Color over Lifetime alfasıyla.
    Properties
    {
        _MainTex ("Unused", 2D) = "white" {}
        _GlassColor ("Glass", Color) = (0.1569, 0.6039, 0.6431, 0.6)
        _InkColor ("Ink", Color) = (0.0784, 0.0471, 0.1098, 1)
        _InkWidth ("Ink Width (quad oranı)", Float) = 0.09
        [Enum(Shard,0,Lid,1,Bead,2)] _Shape ("Shape", Float) = 0
        _LidColor ("Lid", Color) = (0.9882, 0.6824, 0.0157, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "FairyJarCommon.cginc"

            float4 _GlassColor, _InkColor, _LidColor;
            float _InkWidth, _Shape;

            fj_v2f vert (fj_appdata v)
            {
                fj_v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color;
                return o;
            }

            float hash(float n) { return frac(sin(n) * 43758.5453); }

            fixed4 frag (fj_v2f i) : SV_Target
            {
                float2 p = i.uv.xy - 0.5;
                float d;
                float3 fillRgb;
                float fillA;
                if (_Shape > 1.5)
                {
                    d = length(p) - (0.5 - _InkWidth);
                    fillRgb = i.color.rgb; fillA = 1;
                }
                else if (_Shape > 0.5)
                {
                    // Kare quad içinde kapak oranı (0.6 x 0.125): kontur her yönde aynı kalınlıkta kalsın.
                    d = fj_box(p, float2(0.5 - _InkWidth, 0.104 - _InkWidth * 0.5));
                    fillRgb = _LidColor.rgb; fillA = _LidColor.a;
                }
                else
                {
                    // Rastgele dışbükey çokgen: 3–5 köşe, eşit açı + sapma; sonra en uzak kenar doğrusu (sivri köşe).
                    float seed = i.uv.z * 97.0 + 1.0;
                    int n = 3 + (int)floor(hash(seed) * 2.999);
                    float a0 = hash(seed + 1.7) * 6.2831853;
                    d = -1e5;
                    float2 prev = 0;
                    [unroll] for (int k = 0; k < 6; k++)
                    {
                        if (k > n) continue;
                        int kk = k == n ? 0 : k;
                        float an = a0 + kk / (float)n * 6.2831853 + (hash(seed + kk * 3.1) - 0.5) * 0.6;
                        float rr = 0.5 - _InkWidth - hash(seed + kk * 5.3) * 0.12;
                        float2 v = float2(cos(an), sin(an)) * rr;
                        if (k > 0)
                        {
                            float2 e = normalize(v - prev);
                            d = max(d, dot(p - prev, float2(e.y, -e.x)));
                        }
                        prev = v;
                    }
                    fillRgb = _GlassColor.rgb; fillA = _GlassColor.a;
                }

                float4 col = 0;
                col = fj_over(col, fillRgb, fillA * fj_fill(d));
                col = fj_over(col, _InkColor.rgb, _InkColor.a * fj_stroke(d, _InkWidth));
                return col * i.color.a;
            }
        ENDCG
        }
    }
}
