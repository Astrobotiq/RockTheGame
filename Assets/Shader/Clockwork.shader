// Çarklı güneş makinesi: Da Vinci mürekkep çizimi. Tek shader, parça türü _Shape ile seçilir.
// Bütün ölçüler maket pikseli (docs/ui-research/carkli-gunes.html). ClockworkQuad quad'ı _Size kadar ölçekler.
// Işık sol üstte sabit: tarama gölgesi ve pergel izleri nesneyle dönmez.
Shader "RockTheGame/Clockwork"
{
    Properties
    {
        _Ink ("Mürekkep", Color) = (0.165, 0.090, 0.039, 1)
        _Fill ("Dolgu", Color) = (0.890, 0.761, 0.514, 1)
        _Light ("Açık ton (göbek)", Color) = (0.933, 0.863, 0.682, 1)
        _Inner ("Güneş içi", Color) = (1.0, 0.835, 0.290, 1)
        _Calm ("Sakinlik (arka plana karışma)", Range(0, 1)) = 0
        _Haze ("Sakinleşince yaklaşılan ton", Color) = (0.941, 0.894, 0.769, 1)
        [HideInInspector] _Ambient ("Gökyüzü tonu", Color) = (1, 1, 1, 1)
        [HideInInspector] _Shape ("Parça", Float) = 0
        [HideInInspector] _Size ("Boyut (px)", Vector) = (400, 400, 0, 0)
        [HideInInspector] _Teeth ("Diş", Float) = 24
        [HideInInspector] _Spokes ("Kol", Float) = 6
        [HideInInspector] _ClipY ("Ufuk (dünya y)", Float) = -100000
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            #define PI 3.14159265
            #define TAU 6.28318531
            #define MODULE 13.0

            fixed4 _Ink, _Fill, _Light, _Inner, _Haze, _Ambient;
            float _Shape, _Teeth, _Spokes, _ClipY, _Calm;
            float4 _Size;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 p : TEXCOORD0;      // nesneyle dönen koordinat (px)
                float2 axis : TEXCOORD1;   // nesnenin x ekseni, dünyada
                float worldY : TEXCOORD2;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = (v.texcoord.xy - 0.5) * _Size.xy;
                o.axis = normalize(mul((float3x3)unity_ObjectToWorld, float3(1, 0, 0)).xy);
                o.worldY = mul(unity_ObjectToWorld, v.vertex).y;
                return o;
            }

            static float aa; // bir ekran pikselinin px karşılığı

            float Cover(float d) { return saturate(0.5 - d / aa); }
            void Over(inout float4 c, float3 color, float a) { c = float4(color * a, a) + c * (1 - a); }
            float Mod(float x, float y) { return x - y * floor(x / y); }
            float Hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
            float Segment(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                return length(pa - ba * saturate(dot(pa, ba) / dot(ba, ba)));
            }
            float Box(float2 p, float2 h)
            {
                float2 d = abs(p) - h;
                return length(max(d, 0)) + min(max(d.x, d.y), 0);
            }
            float Lines(float s, float gap, float width)
            {
                return Cover(abs(Mod(s + gap * 0.5, gap) - gap * 0.5) - width * 0.5);
            }
            float Dash(float s, float on, float off) { return step(Mod(s, on + off), on); }

            // Solak taraması: sol üstten sağ alta; en koyu yerde çapraz ikinci kat.
            void Shade(inout float4 c, float2 q, float R, float mask)
            {
                float first = Cover(R * 0.95 - length(q - float2(-0.3, 0.3) * R));
                float second = Cover(R * 1.2 - length(q - float2(-0.42, 0.42) * R));
                Over(c, _Ink.rgb, Lines((q.x + q.y) * 0.7071, 4.95, 1.6) * first * mask);
                Over(c, _Ink.rgb, Lines((q.x - q.y) * 0.7071, 4.95, 1.4) * second * mask);
            }

            float GearDistance(float2 p)
            {
                float r = MODULE * _Teeth * 0.5, tip = r + MODULE * 0.85, root = r - MODULE;
                float pitch = TAU / _Teeth;
                float len = length(p);
                float a = atan2(p.y, p.x);
                float k = floor(a / pitch + 0.5);
                float u = abs(a / pitch - k);
                float radius = lerp(tip, root, saturate((u - 0.17) / 0.17));
                radius += (Hash(Mod(k, _Teeth) + _Teeth) - 0.5) * 2.4; // el titrekliği
                float slope = (u > 0.17 && u < 0.34) ? (tip - root) / (0.17 * pitch * r) : 0;
                float d = (len - radius) / sqrt(1 + slope * slope);

                if (_Spokes > 0.5)
                {
                    float sector = TAU / _Spokes;
                    float am = Mod(a, sector);
                    float hole = max(max(r * 0.3 - len, len - (root - r * 0.16)),
                                     max((0.17 - am) * len, (am - (sector - 0.17)) * len));
                    d = max(d, -hole);
                }
                return d;
            }

            float4 Gear(float2 p, float2 q, float2 axis)
            {
                float r = MODULE * _Teeth * 0.5, tip = r + MODULE * 0.85, root = r - MODULE;
                float4 c = 0;

                float2 s = q - float2(7, -9);
                s = float2(axis.x * s.x + axis.y * s.y, -axis.y * s.x + axis.x * s.y);
                float detail = 1 - _Calm; // gölge, tarama ve pergel izi sakinleşince geri çekilir
                Over(c, _Ink.rgb, Cover(GearDistance(s)) * 0.35 * detail);

                float d = GearDistance(p);
                float body = Cover(d);
                Over(c, _Fill.rgb, body);
                Shade(c, q, tip, body * detail);

                float len = length(p);
                float a = atan2(p.y, p.x);

                // iç halka, kol çizgileri, ahşap pimler
                Over(c, _Ink.rgb, Cover(abs(len - (root - r * 0.07)) - 1.0) * body);
                float count = _Spokes > 0.5 ? _Spokes : 6;
                float sector = TAU / count;
                float am = a - sector * floor(a / sector + 0.5);
                float2 f = float2(cos(am), sin(am)) * len;
                float width = _Spokes > 0.5 ? 0.8 : 1.2;
                Over(c, _Ink.rgb, Cover(Segment(f, float2(r * 0.26, 0), float2(root - r * 0.12, 0)) - width) * body);
                Over(c, _Ink.rgb, Cover(length(f - float2(root - r * 0.075, 0)) - 3.6) * body);

                // göbek, kare mil, kama
                float hub = max(14, r * 0.2);
                Over(c, _Light.rgb, Cover(len - hub));
                Over(c, _Ink.rgb, Cover(abs(len - hub) - 1.75));
                Over(c, _Ink.rgb, Cover(abs(len - hub * 0.72) - 0.7));
                Over(c, _Ink.rgb, Cover(Box(p, hub * 0.38)));
                Over(c, _Ink.rgb, Cover(Segment(p, float2(-0.38, 0.38) * hub, float2(-0.72, 0.72) * hub) - 1.5));

                // dış çizgi: kalın hat + ince eskiz hattı
                Over(c, _Ink.rgb, Cover(abs(d) - 2.0));
                Over(c, _Ink.rgb, Cover(abs(GearDistance(p - float2(1.8, 1.2))) - 0.6));

                // pergel izleri
                float ql = length(q);
                Over(c, _Ink.rgb, Cover(abs(ql - r) - 0.55) * Dash(atan2(q.y, q.x) * r, 9, 7) * detail);
                float cross = min(Segment(abs(q), float2(tip - 6, 0), float2(tip + 14, 0)),
                                  Segment(q, float2(0, tip - 6), float2(0, tip + 14)));
                Over(c, _Ink.rgb, Cover(cross - 0.7) * detail);
                return c;
            }

            float4 SunDisc(float2 p)
            {
                float len = length(p), a = atan2(p.y, p.x);
                float4 c = 0;
                float body = Cover(len - 64);
                Over(c, _Fill.rgb, body);
                Over(c, _Inner.rgb, Cover(len - 46));
                Shade(c, p, 64, body);
                Over(c, _Ink.rgb, Cover(abs(len - 64) - 2.25));
                Over(c, _Ink.rgb, Cover(abs(len - 55) - 0.7));
                Over(c, _Ink.rgb, Cover(abs(len - 46) - 1.25));
                Over(c, _Ink.rgb, Cover(abs(len - 24) - 0.6) * Dash(a * 24, 6, 5));
                float sector = TAU / 36;
                float am = a - sector * floor(a / sector + 0.5);
                float2 f = float2(cos(am), sin(am)) * len;
                Over(c, _Ink.rgb, Cover(Segment(f, float2(55, 0), float2(64, 0)) - 0.7));
                Over(c, _Ink.rgb, Cover(len - 7));
                float cross = min(Segment(p, float2(-34, 0), float2(34, 0)), Segment(p, float2(0, -34), float2(0, 34)));
                Over(c, _Ink.rgb, Cover(cross - 0.7));
                return c;
            }

            // 12 ışınlık katman. flame = dalgalı uzun alev, değilse sivri kısa ışın.
            float4 SunRays(float2 p, bool flame)
            {
                float sector = TAU / 12;
                float a = atan2(p.y, p.x);
                float am = a - sector * floor(a / sector + 0.5);
                float2 f = float2(cos(am), sin(am)) * length(p);
                float start = flame ? 58 : 60, end = flame ? 120 : 96;
                float t = saturate((f.x - start) / (end - start));
                float center = flame ? sin(t * 4.4) * 10 * t : 0;
                float halfWidth = (flame ? 15 : 12) * (1 - t);
                float d = max(abs(f.y - center) - halfWidth, max(start - f.x, f.x - end));

                float4 c = 0;
                Over(c, _Fill.rgb, Cover(d));
                if (!flame)
                    Over(c, _Ink.rgb, Cover(Segment(f, float2(60, 0), float2(90, 0)) - 0.7));
                Over(c, _Ink.rgb, Cover(abs(d) - 1.5));
                return c;
            }

            // Güneşin kolu: ip sargılı ahşap kiriş. p.x kiriş boyunca.
            float4 Beam(float2 p)
            {
                float length_ = _Size.x - 8;
                float x = p.x + length_ * 0.5; // göbekten uzaklık
                float half_ = _Size.y * 0.5 - 5;
                float d = Box(p, float2(length_ * 0.5, half_));
                float4 c = 0;
                float body = Cover(d);
                Over(c, _Fill.rgb, body);
                float detail = 1 - _Calm;
                float grain = min(Segment(float2(x, p.y), float2(20, 2), float2(length_ - 80, 3)),
                                  Segment(float2(x, p.y), float2(40, -2), float2(length_ - 100, -3)));
                Over(c, _Ink.rgb, Cover(grain - 0.6) * body * detail);
                Over(c, _Ink.rgb, Cover(abs(d) - 1.75));
                float wraps[2] = { 140, 250 };
                for (int w = 0; w < 2; w++)
                    for (int i = 0; i < 4; i++)
                    {
                        float x0 = wraps[w] + i * 6;
                        Over(c, _Ink.rgb, Cover(Segment(float2(x, p.y), float2(x0, half_ + 2), float2(x0 + 8, -half_ - 2)) - 1.5) * detail);
                    }
                return c;
            }

            // Makine gövdesi: üstte çivili kalas bandı, altta taralı ahşap. Üst kenar quad'ın 4 px altında.
            float4 Body(float2 p)
            {
                float y = _Size.y * 0.5 - 4 - p.y; // üst kenardan aşağı
                float x = Mod(p.x + _Size.x * 0.5, 160);
                float4 c = 0;
                float body = Cover(-y);
                Over(c, _Fill.rgb, body);
                Over(c, _Ink.rgb, Lines((p.x + p.y) * 0.7071, 7.8, 1.8) * Cover(46 - y) * (1 - _Calm));
                Over(c, _Ink.rgb, Cover(abs(y) - 4));
                Over(c, _Ink.rgb, Cover(abs(y - 46) - 2));
                float2 b = float2(x, y);
                float seam = min(x, 160 - x);
                Over(c, _Ink.rgb, Cover(seam - 1.5) * Cover(y - 46) * body);
                Over(c, _Ink.rgb, Cover(min(length(b - float2(22, 23)), length(b - float2(138, 23))) - 6));
                float grain = min(Segment(b, float2(40, 15), float2(118, 17)), Segment(b, float2(52, 31), float2(104, 30)));
                Over(c, _Ink.rgb, Cover(grain - 0.7));
                return c;
            }

            // Parşömen tabakası: titrek kenar, mürekkep çerçeve, lekeler.
            float4 Parchment(float2 p)
            {
                float2 h = _Size.xy * 0.5 - 8;
                float wobble = sin(p.x * 0.047) * 1.6 + sin(p.y * 0.061) * 1.4 + sin((p.x + p.y) * 0.19) * 0.8;
                float d = Box(p, h) + wobble;
                float4 c = 0;
                Over(c, _Fill.rgb, Cover(d));
                float2 cell = floor(p / 32);
                float seed = dot(cell, float2(1, 57));
                float2 dotPos = (cell + float2(Hash(seed), Hash(seed + 19))) * 32;
                Over(c, _Ink.rgb, Cover(length(p - dotPos) - 0.5 - Hash(seed + 41)) * 0.25 * Cover(d + 4));
                Over(c, _Ink.rgb, Cover(abs(d) - 2));
                return c;
            }

            float4 Draw(float2 p, float2 q, float2 axis)
            {
                if (_Shape < 0.5) return Gear(p, q, axis);
                if (_Shape < 1.5) return SunDisc(p);
                if (_Shape < 2.5) return SunRays(p, true);
                if (_Shape < 3.5) return SunRays(p, false);
                if (_Shape < 4.5) return Beam(p);
                if (_Shape < 5.5) return Body(p);
                return Parchment(p);
            }

            float4 frag(v2f i) : SV_Target
            {
                if (i.worldY < _ClipY) discard;
                float2 p = i.p;
                float2 q = float2(i.axis.x * p.x - i.axis.y * p.y, i.axis.y * p.x + i.axis.x * p.y);
                aa = max(length(fwidth(p)) * 0.7071, 0.001);

                float4 c = Draw(p, q, i.axis);
                // Saydamlaştırmaz: parça opak kalır, yalnız rengi arka plan tonuna yaklaşır.
                c.rgb = lerp(c.rgb, _Haze.rgb * c.a, _Calm);
                c.rgb *= _Ambient.rgb; // gökyüzü karardıkça makine de kararır; güneşte beyaz kalır
                return c;
            }
        ENDCG
        }
    }
}
