// Diken yolu: dikenler SpikePath bileşeninin ürettiği şerit mesh üzerinde UV'den çizilir; shader şekli bilmez.
// UV0 = (s: yol boyunca mesafe, n: yola dik işaretli mesafe, dışa +), UV1 = (yol uzunluğu L, kapalı mı, S=0 ucu açık mı,
// S=L ucu açık mı), UV2 = orta çizginin yerel teğeti (Kuvars'ta ışık yönü için),
// UV3 = (yanal ölçek λ: S'nin bir biriminin gerçek uzunluğu, arkadaki ve öndeki iç köşe düzleminin S'si).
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
        [Enum(Both,0,Outward,1,Inward,2,Surface,3)] _Dir ("Direction", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "DisableBatching"="True" // UV2 teğeti unity_ObjectToWorld ile dünyaya çevriliyor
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
                float4 info   : TEXCOORD1; // (L, kapalı, başlangıç açık, bitiş açık)
                float2 tangent : TEXCOORD2; // yerel teğet
                float4 extra  : TEXCOORD3; // (λ, arka düzlem, ön düzlem)
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 coords : TEXCOORD0;
                float4 info   : TEXCOORD1;
                float2 tangent : TEXCOORD2; // dünya uzayı teğeti
                float2 world  : TEXCOORD3;  // dünya konumu (normalin hangi yanda olduğu için)
                float4 extra  : TEXCOORD4;
            };

            fixed4 _Light, _Mid, _Dark, _Ink;
            float _Style, _OutlineWidth, _SpikeHeight, _SpikeHeightIn, _Spacing, _Core, _Taper, _Dir;

            // Boyanan uçlar (SpikePaint, MaterialPropertyBlock): xy ölüm noktası, z yarıçap (0 = kapalı).
            float4 _PaintPoint;
            fixed4 _PaintColor;
            float _PaintTime;

            // HazardFxMath.PaintHeight ile aynı eğri.
            float paintHeight(float q, float dist)
            {
                float u = saturate((q - dist * 0.05) / 0.12) - 1.0;
                float back = 1.0 + 2.9 * u * u * u + 1.9 * u * u;
                float dry = q < 0.75 ? 1.0 : 1.0 - 0.6 * saturate((q - 0.75) / 0.25);
                return max(0.62 - dist * 0.16, 0.0) * clamp(back, 0.0, 1.1) * dry;
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.coords = v.coords;
                o.info = v.info;
                o.extra = v.extra;
                o.tangent = mul((float3x3)unity_ObjectToWorld, float3(v.tangent, 0.0)).xy;
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            // Parça başına değerler: frag başında yazılır, aşağıdaki yardımcılar okur.
            static bool gStartOpen, gEndOpen;
            static float gLambda, gBackPlane, gAheadPlane;

            // s konumunun açık uca uzaklığı. Kapalı halka ve duvara dayanan uç sonsuzdur: orada ne incelme ne kapak var.
            float edgeAt(float x, float L, bool closed)
            {
                if (closed) return 1e3;
                return min(gStartOpen ? x : 1e3, gEndOpen ? L - x : 1e3);
            }

            // İç köşede iki yüzün alanı köşegende ayrılır: diken ucu kendi yüzünün yarısında kalsın diye boy, merkezin
            // komşu duvar düzlemine uzaklığıyla sınırlanır (köşeye yaklaşırken dikenler köşegende V çizerek kısalır).
            float cornerLimit(float sc)
            {
                return max(min(gAheadPlane - sc, sc - gBackPlane) - 0.22, 0.0);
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

            // Açık yolun uçlarına yaklaştıkça 0'a inen incelme; kapalı halkada ve duvara dayanan uçta edge çok büyüktür.
            float taper(float edge, float len)
            {
                return len > 0.0 ? smoothstep(0.0, len, edge) : step(0.0, edge);
            }

            // Tek dikenin yol üstündeki merkezi, boyu ve yarı genişliği; çizilmeyecek kadar kısaysa false.
            bool spikeAt(float i, float w, float count, float L, bool closed, float side, float layer,
                         out float sc, out float h, out float hw)
            {
                float off = layer > 0.5 ? 0.5 : 0.0;            // ön katman yarım aralık kaydırılmış
                // Merkeze bakan taraf küçük yarıçapta kısalır; 0 ise o tarafta yalnız gövde kalır.
                float height = side > 0.0 ? _SpikeHeight : _SpikeHeightIn;
                sc = (i + 0.5 + off) * w;                       // dikenin yol üstündeki merkezi
                // Halkada dikişin iki yanındaki komşu aynı diken olmalı.
                float id = closed ? i - count * floor((i + 0.5) / count) : i;
                float hj = hash(id * 1.7 + side * 13.0 + layer * 31.0);
                h = height * (layer > 0.5 ? 0.55 + 0.25 * hj : 0.85 + 0.30 * hj);
                h *= taper(edgeAt(sc, L, closed), _Taper);
                h = min(h, cornerLimit(sc));
                hw = w * (layer > 0.5 ? 0.42 : 0.55);
                return h >= 0.02;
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

                for (int k = -1; k <= 1; k++)
                {
                    float sc, h, hw;
                    if (!spikeAt(ci + k, w, count, L, closed, side, layer, sc, h, hw)) continue;

                    // Yelpazede s gerçek uzunluğa λ ile çevrilir: diken, köşe etrafında dönen katı bir üçgendir (aynı gerçek
                    // genişlik, eşit açı aralığı) ve kontur her yarıçapta aynı gerçek kalınlıktadır.
                    float di = sdTri(float2((s - sc) * gLambda, h - nn), float2(hw, h)) - 0.04; // köşeler yuvarlak
                    d = min(d, di);
                }

                return d;
            }

            // Boyanan uç damlasının alt kenarı (stüdyo D.diken, pal 1): üç dil. u: dikenin yarı genişliğine göre -1..1.
            float dripEdge(float u)
            {
                if (u < -0.4) return lerp(1.0, 0.8, (u + 1.0) / 0.6);
                if (u < 0.08) return lerp(0.8, 1.15, (u + 0.4) / 0.48);
                if (u < 0.48) return lerp(1.15, 0.8, (u - 0.08) / 0.4);
                return lerp(0.8, 1.0, (u - 0.48) / 0.52);
            }

            // Yumuşak stilde yalnız arka (uzun) katmanın dikeni boyanır: aralar ve ön kısa dikenler boyasız.
            // along: ölüm noktasından bu pikselin yol boyunca işaretli uzaklığı.
            void paintSoftTip(float s, float n, float L, bool closed, float side, float along, inout float3 col)
            {
                float count = max(1.0, floor(L / _Spacing + 0.5));
                float w = L / count;
                float nn = n * side - _Core * 0.5;
                float ci = floor(s / w);

                for (int k = -1; k <= 1; k++)
                {
                    float sc, h, hw;
                    if (!spikeAt(ci + k, w, count, L, closed, side, 0.0, sc, h, hw)) continue;
                    float x = (s - sc) * gLambda;
                    if (sdTri(float2(x, h - nn), float2(hw, h)) - 0.04 > 0.0) continue;

                    float dist = abs(along - (s - sc));     // diken başına tek uzaklık
                    if (dist > _PaintPoint.z) continue;
                    float paint = paintHeight(_PaintTime, dist) * h;
                    if (paint <= 0.01) continue;

                    float u = clamp(x / max(hw * min(paint, h) / h, 1e-3), -1.0, 1.0);
                    float edge = paint * dripEdge(u);
                    float depth = h - nn;                   // dikenin gerçek ucundan
                    if (depth <= edge) col = _PaintColor.rgb;
                    else if (depth <= edge + 0.035) col = _Ink.rgb;
                }
            }

            // Kuvars kümesi: üçlü altıgen prizma "kalemler", yelpaze gibi açılır; en yakın prizma d'yi günceller.
            // face: prizmanın soldan sağa konumu (yüz rengi), tipF: 1 = sivri uç bölgesi.
            void quartzSide(float s, float n, float L, bool closed, float side, inout float d, inout float face, inout float tipF)
            {
                float count = max(1.0, floor(L / (_Spacing * 2.4) + 0.5));
                float W = L / count;
                float base = _Core * 0.5;
                float y = n * side - base;
                float height = side > 0.0 ? _SpikeHeight : _SpikeHeightIn;
                float ci = floor(s / W);

                for (int k = -1; k <= 1; k++)
                {
                    float i = ci + k;
                    float cc = (i + 0.5) * W;
                    // Halkada dikişin iki yanındaki komşu aynı küme olmalı.
                    float id = closed ? i - count * floor((i + 0.5) / count) : i;
                    float tp = taper(edgeAt(cc, L, closed), _Taper);

                    for (int j = 0; j < 3; j++)
                    {
                        float fj = j - 1.0;
                        float hj = hash(id * 3.1 + fj * 7.7 + side * 11.0);
                        float sc = cc + fj * W * 0.26 + (hj - 0.5) * W * 0.08;
                        float phi = radians(-fj * 24.0 + (hj - 0.5) * 14.0); // yanlar dışa yatar
                        float h = height * (j == 1 ? 1.15 + 0.25 * hj : 0.65 + 0.30 * hj) * tp; // sert madde: nefes yok
                        h = min(h, cornerLimit(sc) * 0.7);                   // yana yatan prizma köşegene daha erken varır
                        if (h < 0.03) continue;

                        float hw = W * (j == 1 ? 0.13 : 0.10);
                        float2 lp = float2((s - sc) * gLambda, y + base * 0.6);          // taban gövdeye gömülü
                        float c = cos(phi), sn = sin(phi);
                        lp = float2(c * lp.x + sn * lp.y, -sn * lp.x + c * lp.y);
                        float hb = h * 0.72;                                 // prizma gövdesi, kalanı uç
                        float2 bq = abs(lp - float2(0.0, hb * 0.5)) - float2(hw, hb * 0.5);
                        float dBox = length(max(bq, 0.0)) + min(max(bq.x, bq.y), 0.0);
                        float dTip = sdTri(float2(lp.x, h - lp.y), float2(hw, h - hb));
                        float di = min(dBox, dTip);
                        if (di < d)
                        {
                            d = di;
                            face = lp.x / hw;
                            tipF = step(hb, lp.y);
                        }
                    }
                }
            }

            // Kuvars'ın kalın gövdesi: yol boyunca dizili üç tonlu kristaller, sırayla parlar.
            // n: omurga eksenine göre, r: omurganın yarı kalınlığı, hand: normal teğetin +90°'sinde ise +1.
            float3 crystalSpine(float s, float n, float L, bool closed, float r, float2 tangent, float2 dTds, float hand, float aa)
            {
                float count = max(1.0, floor(L / max(r * 2.7, 0.7) + 0.5));
                float w = L / count;
                float id = floor(s / w);
                float x = s - (id + 0.5) * w;

                // Işık kristalin ortasındaki teğete göre seçilir, yoksa yüz renkleri kristalin içinde yer değiştirir.
                float2 t = normalize(tangent - dTds * x);
                float2 normal = float2(-t.y, t.x) * hand;
                float v = clamp(n / r, -1.0, 1.0) * (dot(normal, float2(-0.33, 0.94)) >= 0.0 ? 1.0 : -1.0); // +: aydınlık yan

                float halfLength = w * 0.47;
                float gem = max(abs(n) - r * 0.8, (abs(x) + abs(n) * 0.75 - halfLength) * 0.8);

                float3 face = v > 0.22 ? _Light.rgb : (v > -0.30 ? _Mid.rgb : lerp(_Dark.rgb, _Mid.rgb, 0.35));
                if (abs(x) > halfLength - r * 0.62)                 // sivri uç yüzleri
                    face = lerp(face, x * dot(t, float2(-1.0, 1.0)) > 0.0 ? _Light.rgb : _Dark.rgb, 0.35);

                // Halkada dalga sayısı tam olmalı, yoksa dikişte parıltı atlar.
                float phase = closed ? UNITY_TWO_PI * max(1.0, floor(count * 0.55 / UNITY_TWO_PI + 0.5)) / count : 0.55;
                face = lerp(face, 1.0, 0.55 * pow(0.5 + 0.5 * sin(_Time.y * 2.2 - id * phase), 8.0));

                float3 col = lerp(_Ink.rgb, _Dark.rgb, 0.35);       // kristallerin arası
                col = lerp(col, _Ink.rgb, 1.0 - smoothstep(0.09 - aa, 0.09 + aa, gem));
                return lerp(col, face, 1.0 - smoothstep(-aa, aa, gem));
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float s = IN.coords.x;
                float n = IN.coords.y;
                float L = IN.info.x;
                bool closed = IN.info.y > 0.5;
                gStartOpen = IN.info.z > 0.5;
                gEndOpen = IN.info.w > 0.5;
                gLambda = max(IN.extra.x, 0.15);
                gBackPlane = IN.extra.y;
                gAheadPlane = IN.extra.z;
                float edge = edgeAt(s, L, closed);

                // Gövde şeridi; tek yönlüde dikensiz tarafa taşmaz (orayı kontur kaplar). Açık uçta gövde, uç noktada
                // yuvarlak kapakla biter (incelmez, kıvrılmaz); incelme yalnız diken boyunu etkiler.
                float capRadius = _Core * 0.5;
                float body = abs(n) - capRadius;
                if (edge < capRadius) body = length(float2(capRadius - edge, n)) - capRadius;
                if (_Dir > 0.5 && _Dir < 1.5) body = max(body, -n);
                if (_Dir > 1.5 && _Dir < 2.5) body = max(body, n);

                bool quartz = _Style > 0.5;
                bool outwardSpikes = _Dir < 1.5 || _Dir > 2.5; // iki yana, dışa ya da duvar
                bool inwardSpikes = _Dir < 0.5 || (_Dir > 1.5 && _Dir < 2.5); // iki yana ya da içe

                float d, face = 0.0, tipF = 0.0;
                if (quartz)
                {
                    float dq = 1e3;
                    if (outwardSpikes) quartzSide(s, n, L, closed, 1.0, dq, face, tipF);
                    if (inwardSpikes) quartzSide(s, n, L, closed, -1.0, dq, face, tipF);
                    d = min(body, dq);
                }
                else
                {
                    float back = 1e3, front = 1e3;
                    if (outwardSpikes)
                    {
                        back = min(back, spikesSide(s, n, L, closed, 1.0, 0.0));
                        front = min(front, spikesSide(s, n, L, closed, 1.0, 1.0));
                    }
                    if (inwardSpikes)
                    {
                        back = min(back, spikesSide(s, n, L, closed, -1.0, 0.0));
                        front = min(front, spikesSide(s, n, L, closed, -1.0, 1.0));
                    }

                    d = smin(smin(body, back, 0.18), front, 0.12);
                }

                float aa = max(fwidth(d) * 0.75, 1e-4);
                float cover = 1.0 - smoothstep(_OutlineWidth - aa, _OutlineWidth + aa, d); // kontur dahil
                float inner = 1.0 - smoothstep(-aa, aa, d);

                float3 col;
                if (quartz)
                {
                    // Işık ekranda sol üstten: teğetin ona göre yönü hangi yüzün aydınlık olduğunu seçer.
                    float lightSide = sign(dot(normalize(IN.tangent), normalize(float2(-1.0, 1.0))) + 1e-4);
                    // lp.x iki tarafta da teğet yönünde (side yalnız n'yi aynalar); f < 0 ışığa bakan yüz.
                    float f = -face * lightSide;
                    if (tipF < 0.5)
                    {
                        col = f < -0.33 ? _Light.rgb : (f < 0.33 ? _Mid.rgb : _Dark.rgb);
                        if (abs(abs(f) - 0.33) < 0.07) col = lerp(col, _Ink.rgb, 0.3); // yüz çizgisi
                    }
                    else
                    {
                        col = f < 0.0 ? lerp(_Light.rgb, 1.0, 0.35) : _Mid.rgb;
                    }

                    // Yol boyunca kayan parıltı
                    float sweep = exp(-pow((frac(s / max(L, 1e-3) - _Time.y * 0.12) - 0.5) * 9.0, 2.0));
                    col = lerp(col, 1.0, 0.3 * sweep);
                    if (body < 0.0) col = _Dark.rgb;

                    // İnce gövde düz kalır; kalınında düz alan yerine kristal omurga.
                    if (_Core > 0.28)
                    {
                        // Tek yönlüde gövde yarım şerittir: omurga onun ortasında.
                        bool oneSided = _Dir > 0.5 && _Dir < 2.5;
                        float axis = oneSided ? (_Dir < 1.5 ? 0.25 : -0.25) * _Core : 0.0;
                        float r = _Core * (oneSided ? 0.25 : 0.5) * taper(edge, _Taper * 0.9);
                        if (r > 0.04)
                        {
                            float2 dx = float2(ddx(s), ddy(s));
                            float2 dTds = (ddx(IN.tangent) * dx.x + ddy(IN.tangent) * dx.y) / max(dot(dx, dx), 1e-8);
                            // (s, n) ile dünya türevlerinin yönü aynıysa normal teğetin +90°'sinde (yay ve çizgi ters).
                            float hand = sign((dx.x * ddy(n) - dx.y * ddx(n)) *
                                              (ddx(IN.world.x) * ddy(IN.world.y) - ddy(IN.world.x) * ddx(IN.world.y)));
                            float aaN = max(fwidth(n) * 0.75, 1e-4);
                            float seam = abs(n - axis) - r;
                            col = lerp(col, _Ink.rgb, 1.0 - smoothstep(0.08 - aaN, 0.08 + aaN, seam)); // dikenlerden ayıran çizgi
                            col = lerp(col, crystalSpine(s, n - axis, L, closed, r, IN.tangent, dTds, hand, aaN),
                                       1.0 - smoothstep(-aaN, aaN, seam));
                        }
                    }
                }
                else
                {
                    // Yumuşak: gövdeden uca degrade, parlak uç, yol boyunca ağır dalga
                    float sideHeight = n < 0.0 && _SpikeHeightIn > 0.0 ? _SpikeHeightIn : _SpikeHeight;
                    float t = saturate((_Dir > 2.5 ? max(n, 0.0) : abs(n)) / (_Core * 0.5 + sideHeight));
                    col = lerp(_Dark.rgb, _Mid.rgb, smoothstep(0.1, 0.8, t));
                    col = lerp(col, _Light.rgb, smoothstep(0.75, 1.0, t) * 0.7);
                    // Halkada dalga sayısı tam olmalı, yoksa dikişte renk atlar.
                    float frequency = closed ? UNITY_TWO_PI * max(1.0, floor(L * 2.0 / UNITY_TWO_PI + 0.5)) / L : 2.0;
                    col = lerp(col, _Light.rgb, 0.25 * (0.5 + 0.5 * sin(s * frequency - _Time.y * 1.5)));
                }

                if (_PaintPoint.z > 0.0)
                {
                    // Uzaklık yol boyunca ölçülür; dikine yalnız ölümün olduğu taraf boyanır.
                    float2 along = normalize(IN.tangent);
                    float2 from = IN.world - _PaintPoint.xy;
                    if (abs(dot(from, float2(-along.y, along.x))) <= 1.2)
                    {
                        float dist = abs(dot(from, along));
                        if (!quartz)
                        {
                            float side = n < 0.0 && inwardSpikes ? -1.0 : 1.0;
                            paintSoftTip(s, n, L, closed, side, dot(from, along), col);
                        }
                        else if (dist <= _PaintPoint.z)
                        {
                            float tall = (n < 0.0 && _SpikeHeightIn > 0.0 ? _SpikeHeightIn : _SpikeHeight) * 1.25;
                            float tip = ((_Dir > 2.5 ? n : abs(n)) - _Core * 0.5) / max(tall, 1e-3);
                            float h = paintHeight(_PaintTime, dist);
                            float drip = 0.06 * sin(s * 23.0) + 0.03 * sin(s * 51.0);
                            if (h > 0.01 && tip > 1.0 - h + drip) col = _PaintColor.rgb;
                        }
                    }
                }

                float3 outColor = lerp(_Ink.rgb, col, inner);
                return fixed4(outColor * cover, cover);
            }
        ENDCG
        }
    }
}
