// Diken yolu: dikenler SpikePath bileşeninin ürettiği şerit mesh üzerinde UV'den çizilir; shader şekli bilmez.
// UV0 = (s: yol boyunca mesafe, n: yola dik işaretli mesafe, dışa +), UV1 = (yol uzunluğu L, kapalı mı).
// Çizim docs/ui-research/spike-arc/preview.html içindeki GLSL'den taşındı. Ölçüler dünya birimi.
Shader "RockTheGame/SpikePath"
{
    Properties
    {
        [Header(Colors)]
        _Light ("Light", Color) = (0.72, 0.74, 1.00, 1)
        _Mid ("Mid", Color) = (0.38, 0.40, 0.95, 1)
        _Dark ("Dark", Color) = (0.20, 0.16, 0.55, 1)
        _Ink ("Ink", Color) = (0.07, 0.05, 0.18, 1)

        // Oyun kamerasında (ortho 12, CRT 480x360) ~15 piksel/birim: 0.14 yaklaşık 2 CRT pikseli.
        _OutlineWidth ("Outline Width (world)", Float) = 0.14

        // Aşağıdakileri SpikePath bileşeni örnek başına MaterialPropertyBlock ile yazar.
        [Header(Per instance (written by SpikePath))]
        [Enum(Soft,0,Quartz,1)] _Style ("Style", Float) = 0
        _SpikeHeight ("Spike Height", Float) = 0.6
        _SpikeHeightIn ("Spike Height (inner side)", Float) = 0.6
        _Spacing ("Spacing", Float) = 0.45
        _Core ("Core Thickness", Float) = 0.24
        _Taper ("Taper Length", Float) = 1.2
        [Enum(Both,0,Outward,1,Inward,2)] _Dir ("Direction", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 coords : TEXCOORD0; // (s, n)
                float2 info   : TEXCOORD1; // (L, kapalı)
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 coords : TEXCOORD0;
                float2 info   : TEXCOORD1;
            };

            fixed4 _Light, _Mid, _Dark, _Ink;
            float _OutlineWidth, _SpikeHeight, _SpikeHeightIn, _Spacing, _Core, _Taper, _Dir;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.coords = v.coords;
                o.info = v.info;
                return o;
            }

            float hash(float n)
            {
                return frac(sin(n * 127.1) * 43758.5453);
            }

            // iq: ikizkenar üçgen, uç orijinde, taban y = q.y'de
            float sdTri(float2 p, float2 q)
            {
                p.x = abs(p.x);
                float2 a = p - q * saturate(dot(p, q) / dot(q, q));
                float2 b = p - q * float2(saturate(p.x / q.x), 1.0);
                float s = -sign(q.y);
                float2 d = min(float2(dot(a, a), s * (p.x * q.y - p.y * q.x)),
                               float2(dot(b, b), s * (p.y - q.y)));
                return -sqrt(d.x) * sign(d.y);
            }

            float smin(float a, float b, float k)
            {
                float h = saturate(0.5 + 0.5 * (b - a) / k);
                return lerp(b, a, h) - k * h * (1.0 - h);
            }

            // Açık yolun uçlarına yaklaştıkça 0'a inen incelme; kapalı halkada edge çok büyüktür.
            float taper(float edge, float len)
            {
                return len > 0.0 ? smoothstep(0.0, len, edge) : step(0.0, edge);
            }

            // Bir taraftaki tek diken katmanının SDF'i. side: +1 dışa, -1 içe; layer: 0 arkada uzun, 1 önde kısa.
            float spikesSide(float s, float n, float L, bool closed, float side, float layer)
            {
                // Diken sayısı tam sayıya yuvarlanır: uçlar temiz, halkada dikiş yok.
                float count = max(1.0, floor(L / _Spacing + 0.5));
                float w = L / count;
                float off = layer > 0.5 ? 0.5 : 0.0;            // ön katman yarım aralık kaydırılmış
                float nn = n * side - _Core * 0.5;              // gövde yüzeyinden dışa
                float d = 1e3;
                float ci = floor(s / w - off);
                // Merkeze bakan taraf küçük yarıçapta kısalır; 0 ise o tarafta yalnız gövde kalır.
                float height = side > 0.0 ? _SpikeHeight : _SpikeHeightIn;

                for (int k = -1; k <= 1; k++)
                {
                    float i = ci + k;
                    float sc = (i + 0.5 + off) * w;             // dikenin yol üstündeki merkezi
                    // Halkada dikişin iki yanındaki komşu aynı diken olmalı.
                    float id = closed ? i - count * floor((i + 0.5) / count) : i;
                    float hj = hash(id * 1.7 + side * 13.0 + layer * 31.0);
                    float h = height * (layer > 0.5 ? 0.55 + 0.25 * hj : 0.85 + 0.30 * hj);
                    h *= 1.0 + 0.06 * sin(_Time.y * 2.2 + id * 1.3 + side); // nefes
                    h *= taper(closed ? 1e3 : min(sc, L - sc), _Taper);
                    if (h < 0.02) continue;

                    float hw = w * (layer > 0.5 ? 0.42 : 0.55);
                    float di = sdTri(float2(s - sc, h - nn), float2(hw, h)) - 0.04; // köşeler yuvarlak
                    d = min(d, di);
                }

                return d;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float s = IN.coords.x;
                float n = IN.coords.y;
                float L = IN.info.x;
                bool closed = IN.info.y > 0.5;
                float edge = closed ? 1e3 : min(s, L - s);

                // Gövde şeridi; tek yönlüde dikensiz tarafa taşmaz (orayı kontur kaplar).
                float body = abs(n) - _Core * 0.5;
                if (_Dir > 0.5 && _Dir < 1.5) body = max(body, -n);
                if (_Dir > 1.5) body = max(body, n);
                body += (1.0 - taper(edge, _Taper * 0.6)) * _Core;

                float back = 1e3, front = 1e3;
                if (_Dir < 1.5) // iki yana ya da dışa
                {
                    back = min(back, spikesSide(s, n, L, closed, 1.0, 0.0));
                    front = min(front, spikesSide(s, n, L, closed, 1.0, 1.0));
                }
                if (_Dir < 0.5 || _Dir > 1.5) // iki yana ya da içe
                {
                    back = min(back, spikesSide(s, n, L, closed, -1.0, 0.0));
                    front = min(front, spikesSide(s, n, L, closed, -1.0, 1.0));
                }

                float d = smin(smin(body, back, 0.18), front, 0.12);

                float aa = max(fwidth(d) * 0.75, 1e-4);
                float cover = 1.0 - smoothstep(_OutlineWidth - aa, _OutlineWidth + aa, d); // kontur dahil
                float inner = 1.0 - smoothstep(-aa, aa, d);

                // Yumuşak: gövdeden uca degrade, parlak uç, yol boyunca ağır dalga
                float sideHeight = n < 0.0 && _SpikeHeightIn > 0.0 ? _SpikeHeightIn : _SpikeHeight;
                float t = saturate(abs(n) / (_Core * 0.5 + sideHeight));
                float3 col = lerp(_Dark.rgb, _Mid.rgb, smoothstep(0.1, 0.8, t));
                col = lerp(col, _Light.rgb, smoothstep(0.75, 1.0, t) * 0.7);
                // Halkada dalga sayısı tam olmalı, yoksa dikişte renk atlar.
                float frequency = closed ? UNITY_TWO_PI * max(1.0, floor(L * 2.0 / UNITY_TWO_PI + 0.5)) / L : 2.0;
                col = lerp(col, _Light.rgb, 0.25 * (0.5 + 0.5 * sin(s * frequency - _Time.y * 1.5)));

                float3 outColor = lerp(_Ink.rgb, col, inner);
                return fixed4(outColor * cover, cover);
            }
        ENDCG
        }
    }
}
