// "Şekiller" arka planı: el çizimi gibi titrek şekiller, kare serpintileri, dama kümeleri.
// Hepsi hücre + tohum hash'inden; elle yerleştirme yok.
Shader "RockTheGame/Background/Shapes"
{
    Properties
    {
        _BaseColor ("Zemin", Color) = (0.949, 0.937, 0.910, 1)
        _Strength ("Güç", Range(0,1)) = 0.35
        _Scale ("Ölçek", Float) = 1
        _Parallax ("Parallax: büyük şekiller (en uzak)", Range(0,1)) = 0.75
        _ParallaxChecker ("Parallax: dama kümeleri", Range(0,1)) = 0.55
        _ParallaxSmall ("Parallax: küçük kareler (en yakın)", Range(0,1)) = 0.35
        _Seed ("Tohum", Float) = 0
        _Density ("Yoğunluk", Range(0,1)) = 0.6
        _Wobble ("Titreklik (birim)", Float) = 0.06
        _Red ("Kırmızı", Color) = (0.898, 0.365, 0.251, 1)
        _Pink ("Pembe", Color) = (0.961, 0.478, 0.557, 1)
        _Teal ("Turkuaz", Color) = (0.122, 0.718, 0.698, 1)
        _Yellow ("Sarı", Color) = (0.992, 0.851, 0.541, 1)
        _Purple ("Mor", Color) = (0.678, 0.416, 0.612, 1)
        _Black ("Siyah", Color) = (0.039, 0.039, 0.039, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Opaque" }
        Cull Off
        ZWrite Off

        Pass
        {
        CGPROGRAM
            #pragma vertex vertBackground
            #pragma fragment frag
            #pragma target 3.0
            #include "LevelBackground.cginc"

            #define BIG_CELL 6.0
            #define SMALL_CELL 1.5
            #define CHECKER_CELL 13.0
            #define CHECKER_SQUARE 0.6
            #define OUTLINE_HALF 0.05
            #define PAIR_CHANCE 0.35

            float _Density;
            // BackdropKick (global): sutun basina (gecis zamani, oyuncunun desen yuksekligi). Yoksa sekiller kipirdamaz.
            sampler2D _BackdropKickTex;
            float _BackdropKickOn;
            #define KICK_COLUMNS 512.0
            #define KICK_WIDTH 0.5
            #define KICK_LIFE 1.1
            float _ParallaxChecker, _ParallaxSmall;
            float _Wobble;
            fixed4 _Red, _Pink, _Teal, _Yellow, _Purple, _Black;

            float3 Palette(float index)
            {
                if (index < 0.5) return _Red.rgb;
                if (index < 1.5) return _Pink.rgb;
                if (index < 2.5) return _Teal.rgb;
                if (index < 3.5) return _Yellow.rgb;
                if (index < 4.5) return _Purple.rgb;
                return _Black.rgb;
            }

            float Rand(float2 cell, float salt)
            {
                return Hash21(cell + float2(salt * 17.17, salt * 5.93) + _Seed * 3.71);
            }

            float2 Rotate(float2 p, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            // Katman başına desen uzayı: 1'e yaklaştıkça kamerayla gider, yani uzakta görünür.
            float2 LayerPos(float2 world, float parallax)
            {
                return (world - _WorldSpaceCameraPos.xy * parallax) / max(_Scale, 0.01);
            }

            float EdgeNoise(float2 p)
            {
                return (ValueNoise(p * 4.0) - 0.5) * _Wobble;
            }

            float Box(float2 p, float2 halfSize)
            {
                float2 d = abs(p) - halfSize;
                return length(max(d, 0)) + min(max(d.x, d.y), 0);
            }

            // r: kenar uzunluğunun yarısı.
            float Triangle(float2 p, float r)
            {
                const float k = 1.7320508;
                p.x = abs(p.x) - r;
                p.y = p.y + r / k;
                if (p.x + k * p.y > 0) p = float2(p.x - k * p.y, -k * p.x - p.y) * 0.5;
                p.x -= clamp(p.x, -2.0 * r, 0.0);
                return -length(p) * sign(p.y);
            }

            // Efekt studyosu D16 "Ruzgarla kipirdayan sekiller": sonen sinus, dikeyde uzaklastikca zayiflar.
            float Kick(float2 center)
            {
                if (_BackdropKickOn < 0.5) return 0;
                float u = (floor(center.x / KICK_WIDTH) + 0.5) / KICK_COLUMNS;
                float2 hit = tex2Dlod(_BackdropKickTex, float4(u, 0.5, 0, 0)).rg;
                float h = _Time.y - hit.x;
                if (h < 0 || h >= KICK_LIFE) return 0;
                return exp(-h * 3.0) * sin(h * 11.0) * exp(-abs(center.y - hit.y) * 0.35);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 p = BackgroundPos(IN.world);
                float aa = max(fwidth(p.x), fwidth(p.y)); // döngülerin dışında tek sefer
                float wobble = EdgeNoise(p);

                float3 fill = 0, line_ = 0, mix_ = 0, dots = 0;
                float fillA = 0, lineA = 0, mixA = 0, dotsA = 0;

                // --- büyük şekiller ---
                float inside = 0, insideColor = 0;
                float2 bigBase = floor(p / BIG_CELL);
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 cell = bigBase + float2(x, y);
                    if (Rand(cell, 1) >= _Density) continue;

                    float2 jitter = float2(Rand(cell, 2), Rand(cell, 3)) - 0.5;
                    float2 home = (cell + 0.5 + jitter * 0.7) * BIG_CELL;
                    float homeSize = lerp(2.0, 5.0, Rand(cell, 4));
                    // Bazı hücrelerde ilk şeklin üstüne binen küçük bir eş: kesişim rengi şansa kalmasın.
                    int count = Rand(cell, 10) < PAIR_CHANCE ? 2 : 1;

                    for (int j = 0; j < count; j++)
                    {
                        float salt = j * 40.0;
                        float angle = Rand(cell, 31) * 6.2831853;
                        float2 center = home + float2(cos(angle), sin(angle)) * (homeSize * 0.45 * j);
                        float size = homeSize * (j == 0 ? 1.0 : 0.7);
                        float kick = Kick(center);
                        center += kick * float2(0.8, 0.15);
                        float2 q = Rotate(p - center, Rand(cell, salt + 5) * 6.2831853 + kick * 0.8);
                        float type = floor(Rand(cell, salt + 6) * 4.0);

                        float d;
                        if (type < 0.5) d = length(q) - size * 0.5;
                        else if (type < 1.5) d = Box(q, size * 0.38);
                        else if (type < 2.5) d = Box(q, size * float2(0.5, 0.32));
                        else d = Triangle(q, size * 0.45);
                        d += wobble;

                        float index = floor(Rand(cell, salt + 7) * 6.0);
                        float filled = step(Rand(cell, salt + 8), 0.25);
                        float body = Coverage(d, aa);

                        float overlap = body * inside;
                        if (overlap > mixA)
                        {
                            float third = floor(Rand(cell, salt + 9) * 6.0);
                            for (int k = 0; k < 2; k++)
                                if (third == index || third == insideColor) third = fmod(third + 1.0, 6.0);
                            mix_ = Palette(third);
                            mixA = overlap;
                        }
                        if (body > 0) insideColor = index;
                        inside = max(inside, body);

                        float cover = filled > 0.5 ? body : Coverage(abs(d) - OUTLINE_HALF, aa);
                        if (filled > 0.5)
                        {
                            fill = lerp(fill, Palette(index), saturate(cover / max(cover + fillA * (1 - cover), 1e-4)));
                            fillA = cover + fillA * (1 - cover);
                        }
                        else
                        {
                            line_ = lerp(line_, Palette(index), saturate(cover / max(cover + lineA * (1 - cover), 1e-4)));
                            lineA = cover + lineA * (1 - cover);
                        }
                    }
                }

                // --- küçük kare serpintileri (yalnız gürültünün yüksek olduğu kümelerde) ---
                p = LayerPos(IN.world, _ParallaxSmall);
                wobble = EdgeNoise(p);
                float2 smallBase = floor(p / SMALL_CELL);
                for (int sy = -1; sy <= 1; sy++)
                for (int sx = -1; sx <= 1; sx++)
                {
                    float2 cell = smallBase + float2(sx, sy);
                    if (ValueNoise(cell * (SMALL_CELL / 6.0) + _Seed + 41.7) <= 0.68) continue;
                    if (Rand(cell, 11) >= 0.5) continue;

                    float2 jitter = float2(Rand(cell, 12), Rand(cell, 13)) - 0.5;
                    float2 center = (cell + 0.5) * SMALL_CELL + jitter; // büyük sapma: kareler sıra sıra dizilmesin
                    float half_ = lerp(0.35, 0.6, Rand(cell, 14)) * 0.5;
                    float2 q = Rotate(p - center, (Rand(cell, 15) - 0.5) * 0.35);
                    float cover = Coverage(Box(q, half_) + wobble * 0.5, aa);
                    if (cover > dotsA)
                    {
                        dots = Palette(floor(Rand(cell, 16) * 6.0));
                        dotsA = cover;
                    }
                }

                // --- elmas biçimli dama kümeleri (küme kendi hücresinden taşmaz) ---
                p = LayerPos(IN.world, _ParallaxChecker);
                wobble = EdgeNoise(p);
                float2 checkerCell = floor(p / CHECKER_CELL);
                if (Rand(checkerCell, 21) < _Density * 0.4)
                {
                    float2 jitter = float2(Rand(checkerCell, 22), Rand(checkerCell, 23)) - 0.5;
                    float2 center = (checkerCell + 0.5 + jitter * 0.5) * CHECKER_CELL;
                    float radius = Rand(checkerCell, 24) < 0.5 ? 2.0 : 3.0;
                    float2 q = (p - center) / CHECKER_SQUARE;
                    float2 nearest = floor(q + 0.5);
                    for (int cy = -1; cy <= 1; cy++)
                    for (int cx = -1; cx <= 1; cx++)
                    {
                        float2 k = nearest + float2(cx, cy);
                        if (abs(k.x) + abs(k.y) > radius || fmod(abs(k.x + k.y), 2.0) > 0.5) continue;
                        float cover = Coverage(Box(q - k, 0.5) * CHECKER_SQUARE + wobble * 0.5, aa);
                        if (cover > dotsA)
                        {
                            float2 id = checkerCell * 31.0 + k;
                            dots = Rand(id, 25) < 0.12 ? Palette(floor(Rand(id, 26) * 5.0)) : _Black.rgb;
                            dotsA = cover;
                        }
                    }
                }

                // Sıra: dolu şekil → kesişim rengi → kontur → kareler. Güç en sonda tek sefer uygulanır.
                float3 col = lerp(_BaseColor.rgb, fill, fillA);
                col = lerp(col, mix_, mixA);
                col = lerp(col, line_, lineA);
                col = lerp(col, dots, dotsA);
                return fixed4(lerp(_BaseColor.rgb, col, _Strength), 1);
            }
        ENDCG
        }
    }
}
