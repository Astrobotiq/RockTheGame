Shader "RockTheGame/StarSticker"
{
    // Yıldız toplanabiliri: holografik die-cut çıkartma (docs/ui-research/toplanabilir/yildiz.html Y4). Tek quad, doku yok,
    // her şey SDF ile birim cinsinden çizilir. Dıştan içe: mürekkep halka, kâğıt kenar, gümüşi folyo, basılı sarı yıldız,
    // holo parıltı. _SliceFrom/_SliceTo (derece, saat yönünün tersine) yıldızı bulmaca parçasına keser; kenar kesikleri de
    // sarar. Parçada yıldızın dilim dışında kalanı soluk kâğıt silüet + kesik mürekkep çizgidir (tam yıldızda yok).
    // _Shine/_ShinePhase/_ShineAngle StickerShine'dan gelir (hit-stop'ta donar, o yüzden _Time kullanılmaz).
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)

        _QuadSize ("Quad kenarı (birim)", Float) = 2
        _Radius ("Folyo dış yarıçapı (birim)", Float) = 0.667
        _Round ("Uç yuvarlaklığı (birim)", Float) = 0.05
        _PaperWidth ("Kâğıt kenar (birim)", Float) = 0.133
        _InkWidth ("Mürekkep halka (birim)", Float) = 0.067
        _SliceFrom ("Dilim başı (derece)", Float) = 0
        _SliceTo ("Dilim sonu (derece)", Float) = 360

        [Header(Parca silueti)]
        _SlicePaperWidth ("Parçada kâğıt kenar (birim)", Float) = 0.07
        _GhostAlpha ("Silüet dolgusu opaklığı", Range(0, 1)) = 0.55
        _GhostLine ("Silüet çizgisi (birim)", Float) = 0.08
        _GhostDash ("Kesik (birim)", Float) = 0.13
        _GhostGap ("Boşluk (birim)", Float) = 0.09
        _GhostFade ("Silüet solması (StickerShine)", Range(0, 1)) = 1

        _InkColor ("Mürekkep", Color) = (0.0784, 0.0471, 0.1098, 1)
        _PaperColor ("Kâğıt", Color) = (0.9451, 0.9020, 0.7804, 1)
        _Foil0 ("Folyo 1", Color) = (0.9137, 0.8980, 0.9529, 1)
        _Foil1 ("Folyo 2", Color) = (0.7882, 0.8275, 0.9333, 1)
        _Foil2 ("Folyo 3", Color) = (0.9176, 0.8510, 0.9451, 1)
        _Foil3 ("Folyo 4", Color) = (0.8275, 0.9255, 0.9020, 1)
        _StarColor ("Basılı yıldız", Color) = (0.9882, 0.6824, 0.0157, 0.92)
        _StarScale ("Basılı yıldız oranı", Range(0.2, 0.9)) = 0.56
        _PrintLine ("Basılı yıldız çizgisi (birim)", Float) = 0.03

        [Enum(Band,0,Glitter,1,Scan,2)] _ShineType ("Parıltı tipi", Float) = 0
        _Shine ("Parıltı yoğunluğu", Range(0, 1)) = 0.1
        _ShinePhase ("Parıltı fazı", Float) = 0
        _ShineAngle ("Parıltı açısı (radyan)", Float) = 0.9
        _Sweep ("Birleşme dalgası (-1 kapalı)", Range(-1, 1)) = -1
        _Flash ("Kenar beyazlaması", Range(0, 1)) = 0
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
            float4 _InkColor, _PaperColor, _Foil0, _Foil1, _Foil2, _Foil3, _StarColor;
            float _QuadSize, _Radius, _Round, _PaperWidth, _InkWidth, _SliceFrom, _SliceTo;
            float _StarScale, _PrintLine, _ShineType, _Shine, _ShinePhase, _ShineAngle, _Sweep, _Flash;
            float _SlicePaperWidth, _GhostAlpha, _GhostLine, _GhostDash, _GhostGap, _GhostFade;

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

            // Beş köşeli yıldız (Inigo Quilez), tepe yukarıda, iç yarıçap dışın yarısı.
            float sdStar(float2 p, float r)
            {
                const float2 k1 = float2(0.809016994, -0.587785252);
                const float2 k2 = float2(-0.809016994, -0.587785252);
                p.x = abs(p.x);
                p -= 2.0 * max(dot(k1, p), 0.0) * k1;
                p -= 2.0 * max(dot(k2, p), 0.0) * k2;
                p.x = abs(p.x);
                p.y -= r;
                float2 ba = 0.5 * float2(0.587785252, 0.809016994) - float2(0.0, 1.0);
                float h = clamp(dot(p, ba) / dot(ba, ba), 0.0, r);
                return length(p - ba * h) * sign(p.y * ba.x - p.x * ba.y);
            }

            // Silüet çizgisinin kesikleri: açıya göre değil kenar uzunluğuna göre (uçlarda seyrelmesin). Her kenara tam sayı
            // periyot sığar, böylece uçlarda ve iç köşelerde birer kesik ortalanır. r = uç yarıçapı; dönüş 0..1 kesik maskesi.
            float dashMask(float2 p, float r)
            {
                const float seg = 0.628318531; // 36°
                float a = atan2(p.x, p.y);     // 0 = tepe ucu
                float k = floor(a / seg);
                bool odd = abs(fmod(k, 2.0)) > 0.5; // tek kenar iç köşeden başlar
                float f = a - k * seg;
                if (odd) f = seg - f;
                float2 tip = float2(0.0, r);
                float2 ba = r * 0.5 * float2(0.587785252, 0.809016994) - tip;
                float len = length(ba);
                float h = saturate(dot(length(p) * float2(sin(f), cos(f)) - tip, ba) / dot(ba, ba));
                float s = (k + (odd ? 1.0 - h : h)) * len;
                float period = len / max(1.0, floor(len / (_GhostDash + _GhostGap) + 0.5));
                float x = frac(s / period);
                return fj_fill(min(x, 1.0 - x) * period - period * 0.5 * _GhostDash / (_GhostDash + _GhostGap));
            }

            // Merkezden açılan dilim: içeride negatif.
            float sdSlice(float2 p)
            {
                float sweep = _SliceTo - _SliceFrom;
                if (sweep >= 359.9) return -100.0;
                float mid = radians((_SliceFrom + _SliceTo) * 0.5);
                float h = radians(sweep * 0.5);
                float2 q = float2(abs(p.y * cos(mid) - p.x * sin(mid)), p.x * cos(mid) + p.y * sin(mid));
                float2 e = float2(sin(h), cos(h));
                float dist = length(q - e * max(dot(q, e), 0.0));
                return atan2(q.x, q.y) > h ? dist : -dist;
            }

            // İki şeklin kesişimi; dışarıdaki uzaklık yuvarlak, böylece kalınlaştırılan kenar sivri uçlarda taşmaz.
            float sdBoth(float a, float b)
            {
                return length(max(float2(a, b), 0.0)) + min(max(a, b), 0.0);
            }

            float3 hsl(float h, float s, float l)
            {
                float3 rgb = saturate(abs(frac(h / 360.0 + float3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0);
                return l + s * (rgb - 0.5) * (1.0 - abs(2.0 * l - 1.0));
            }

            float2 hash2(float2 c)
            {
                return frac(sin(float2(dot(c, float2(127.1, 311.7)), dot(c, float2(269.5, 183.3)))) * 43758.5453);
            }

            // t: bant boyunca -1..1. Pembe, sarı, beyaz, camgöbeği, mor; kenarlar saydam.
            float4 bandColor(float t, float a)
            {
                float g = saturate(t * 0.5 + 0.5);
                float4 c = float4(hsl(330, 1, 0.7), 0);
                c = lerp(c, float4(hsl(330, 1, 0.7), a * 0.8), saturate(g / 0.18));
                c = lerp(c, float4(hsl(50, 1, 0.65), a), saturate((g - 0.18) / 0.16));
                c = lerp(c, float4(1, 1, 1, a), saturate((g - 0.34) / 0.16));
                c = lerp(c, float4(hsl(180, 1, 0.62), a), saturate((g - 0.5) / 0.16));
                c = lerp(c, float4(hsl(270, 1, 0.7), a * 0.8), saturate((g - 0.66) / 0.16));
                c = lerp(c, float4(hsl(270, 1, 0.7), 0), saturate((g - 0.82) / 0.18));
                return c;
            }

            float3 shine(float3 col, float2 p)
            {
                float2 dir = float2(cos(_ShineAngle), sin(_ShineAngle));
                bool sweeping = _Sweep >= 0.0;
                float intensity = sweeping ? 1.0 : _Shine;
                float span = _Radius * 1.1;
                float along = dot(p, dir);

                if (_ShineType < 0.5)
                {
                    float phase = sweeping ? _Sweep : _ShinePhase;
                    float a = 0.12 + 0.88 * intensity;
                    float pos = (frac(phase) * 2.0 - 1.0) * span;
                    float4 b = bandColor((along - pos) / (span * 0.55), a);
                    col = lerp(col, b.rgb, b.a);
                    float pos2 = (frac(phase + 0.5) * 2.0 - 1.0) * span;
                    float4 b2 = bandColor((along - pos2) / (span * 0.55), 0.12 + 0.88 * intensity * 0.45);
                    col = lerp(col, b2.rgb, b2.a);
                }
                else if (_ShineType < 1.5)
                {
                    float cell = 0.17;
                    float2 id = floor(p / cell);
                    float2 rnd = hash2(id);
                    float2 centre = (id + 0.2 + 0.6 * rnd) * cell;
                    float phase = sweeping ? _Sweep * 2.0 : _ShinePhase;
                    float b = pow(max(0.0, sin(6.2831853 * (phase * 2.0 + frac(rnd.x * 7.3 + rnd.y * 3.1)))), 8.0)
                              * (0.2 + 0.9 * intensity);
                    float2 q = p - centre;
                    float dotMask = fj_fill(length(q) - 0.055);
                    float spark = fj_fill(sqrt(abs(q.x)) + sqrt(abs(q.y)) - sqrt(0.24 * b)) * step(0.45, b);
                    col = lerp(col, hsl(rnd.x * 360.0 + _ShinePhase * 360.0, 1, 0.75), saturate(dotMask * b));
                    col = lerp(col, float3(1, 1, 1), spark);
                }
                else
                {
                    float sp = 0.135;
                    float stripe = fj_fill(abs(frac(along / sp) - 0.5) * sp - sp * 0.25);
                    float phase = sweeping ? _Sweep * 2.0 : _ShinePhase;
                    float a = 0.18 + 0.6 * intensity * (0.5 + 0.5 * sin(along * 3.0 - phase * 6.2831853));
                    col = lerp(col, hsl(along * 160.0 + _ShinePhase * 360.0, 0.95, 0.62), stripe * a);
                }

                return col;
            }

            fixed4 frag (fj_v2f i) : SV_Target
            {
                float2 p = (i.uv.xy - 0.5) * _QuadSize;
                float slice = sdSlice(p);
                float star = sdStar(p, _Radius - _Round * 2.0) - _Round;
                float d = sdBoth(star, slice);
                bool piece = _SliceTo - _SliceFrom < 359.9;
                float paper = piece ? _SlicePaperWidth : _PaperWidth;

                float4 col = 0;
                if (piece)
                {
                    col = fj_over(col, _PaperColor.rgb, _GhostAlpha * _GhostFade * fj_fill(star));
                    col = fj_over(col, _InkColor.rgb, _GhostFade * fj_stroke(star, _GhostLine) * dashMask(p, _Radius - _Round));
                }
                col = fj_over(col, _InkColor.rgb, fj_fill(d - paper - _InkWidth));
                col = fj_over(col, lerp(_PaperColor.rgb, float3(1, 1, 1), _Flash), fj_fill(d - paper));

                // Folyo: sol üstten sağ alta eğik dört duraklı gradyan.
                float g = saturate((p.x - p.y) / (_Radius * 2.6) + 0.5) * 3.0;
                float3 inner = lerp(_Foil0.rgb, _Foil1.rgb, saturate(g));
                inner = lerp(inner, _Foil2.rgb, saturate(g - 1.0));
                inner = lerp(inner, _Foil3.rgb, saturate(g - 2.0));
                float intensity = _Sweep >= 0.0 ? 1.0 : _Shine;
                inner = lerp(inner, hsl(_ShinePhase * 360.0, 0.9, 0.7), 0.12 + 0.25 * intensity);

                float print = sdBoth(sdStar(p, _Radius * _StarScale - _Round) - _Round * 0.5, slice);
                inner = lerp(inner, _StarColor.rgb, _StarColor.a * fj_fill(print));
                inner = shine(inner, p);
                inner = lerp(inner, _InkColor.rgb, fj_stroke(print, _PrintLine) * step(slice, 0.0));
                col = fj_over(col, inner, fj_fill(d));

                return col * i.color.a * float4(i.color.rgb, 1);
            }
        ENDCG
        }
    }
}
