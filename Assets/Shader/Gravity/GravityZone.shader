// Yercekimi bolgesi (G = F + D). Sartname: docs/ui-research/yercekimi-v4/g-f-arti-d.html, drawZone (modeF = false dali).
// Bolge quad'i: UV = sol-alt koseden dunya birimi (Unity'de y yukari; HTML'de y asagi, bu yuzden ucgenler aynalanmistir).
// _Direction +1 = asagi (dunyada -y). Dalga hizi 60 birim/sn, ucgen kayma hizi 0.4 birim/sn, hucre 4x4 birim.
// Her nokta kendi yerel cevrilme zamanini yasar: lt = (_Time.y - _FlipTime) - mesafe / _WaveSpeed.
// Mesafe: _WaveOriginMode 0 = noktadan (node), 1 = cizgiden (_WaveOrigin.xy uzerinde, _WaveDir bolge icine bakan normal).
Shader "RockTheGame/Gravity/Zone"
{
    Properties
    {
        [HideInInspector] _Direction ("Yon (+1 asagi, -1 yukari)", Float) = 1
        [HideInInspector] _PrevDirection ("Onceki yon", Float) = 1
        [HideInInspector] _FlipTime ("Cevrilme zamani (_Time.y saati)", Float) = -1000
        [HideInInspector] _CrossPoint ("Sinir gecis noktasi (bolge UV)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _CrossTime ("Sinir gecis zamani (_Time.y saati)", Float) = -1000
        [HideInInspector] _ZoneSize ("Bolge boyutu (xy, birim)", Vector) = (24, 18, 0, 0)
        [HideInInspector] _BoundaryEdges ("Sinir kenarlari (sol, sag, alt, ust)", Vector) = (1, 1, 0, 0)
        [HideInInspector] _WaveOrigin ("Dalga merkezi (bolge UV)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _WaveOriginMode ("Dalga modu (0 nokta, 1 cizgi)", Float) = 0
        [HideInInspector] _WaveDir ("Cizgi dalgasi normali (xy)", Vector) = (1, 0, 0, 0)
        [HideInInspector] _Clear0 ("Temiz alan 0 (xy merkez, z yaricap)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Clear1 ("Temiz alan 1", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Clear2 ("Temiz alan 2", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Clear3 ("Temiz alan 3", Vector) = (0, 0, 0, 0)
        _DownFill ("Asagi dolgu", Color) = (0.8627, 0.9020, 0.9490, 1)
        _DownTri ("Asagi ucgen", Color) = (0.3490, 0.4902, 0.8078, 1)
        _DownEdge ("Asagi cerceve", Color) = (0.1882, 0.2039, 0.4275, 1)
        _UpFill ("Yukari dolgu", Color) = (0.9647, 0.8627, 0.8275, 1)
        _UpTri ("Yukari ucgen", Color) = (0.9098, 0.3412, 0.2902, 1)
        _UpEdge ("Yukari cerceve", Color) = (0.5412, 0.1647, 0.1333, 1)
        _TriStrength ("Ucgen gucu", Range(0.1, 0.6)) = 0.35
        _FillAlpha ("Dolgu saydamligi", Range(0, 1)) = 1
        _TriSpeed ("Ucgen kayma hizi (birim/sn)", Float) = 0.4
        _WaveSpeed ("Dalga hizi (birim/sn)", Float) = 60
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata_t { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };

            float _Direction, _PrevDirection, _FlipTime, _WaveOriginMode, _CrossTime;
            float4 _CrossPoint;
            float4 _ZoneSize, _BoundaryEdges, _WaveOrigin, _WaveDir, _Clear0, _Clear1, _Clear2, _Clear3;
            fixed4 _DownFill, _DownTri, _DownEdge, _UpFill, _UpTri, _UpEdge;
            float _TriStrength, _FillAlpha, _TriSpeed, _WaveSpeed;

            static const float CELL = 4.0;
            static const float EDGE_W = 0.35;
            static const float FLIP_DUR = 0.3;
            static const float CROSS_LIFE = 2.5;
            static const float INK_HOLD = 0.25, INK_FADE = 0.3, INK_MAX = 0.6;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.uv;
                return OUT;
            }

            float easeOutBack(float t)
            {
                float c1 = 1.9, c3 = c1 + 1.0;
                float u = saturate(t) - 1.0;
                return 1.0 + c3 * u * u * u + c1 * u * u;
            }

            // HTML inkAt(): 0.04 sn'de 0.6'ya cik, 0.25 sn'ye kadar tut, 0.3 sn'de son.
            float inkAt(float t)
            {
                if (t < 0.0) return 0.0;
                if (t < INK_HOLD) return INK_MAX * min(1.0, t / 0.04);
                if (t < INK_HOLD + INK_FADE) return INK_MAX * (1.0 - (t - INK_HOLD) / INK_FADE);
                return 0.0;
            }

            // Dalga merkezine (nokta) ya da cizgiye (cizgi) uzaklik.
            float waveDist(float2 p)
            {
                return _WaveOriginMode > 0.5 ? abs(dot(p - _WaveOrigin.xy, _WaveDir.xy)) : length(p - _WaveOrigin.xy);
            }

            // Ucgen SDF'i (HTML triS(): tepe (0, 0.55s), taban y=-0.45s, yarim genislik 0.6s; canvas y-asagi uzayinda).
            float TriSdf(float2 pc, float s)
            {
                float dBase = -0.45 * s - pc.y;
                float2 q = pc - float2(0, 0.55 * s);
                float dR = dot(q, float2(1.0, 0.6) * 0.8575);   // 1/sqrt(1.36)
                float dL = dot(q, float2(-1.0, 0.6) * 0.8575);
                return max(dBase, max(dR, dL));
            }

            // Yumusak bant: d (birim) pozitifse icinde.
            float Cov(float d, float fw) { return saturate(0.5 + d / fw); }

            float clearMul(float4 c, float2 p)
            {
                return c.z <= 0.0 ? 1.0 : saturate((length(p - c.xy) - c.z) / 1.0);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.uv;
                float t = _Time.y;
                float since = t - _FlipTime;
                bool prevDown = _PrevDirection > 0, newDown = _Direction > 0;
                bool flipped = _PrevDirection != _Direction;
                float3 fillA = prevDown ? _DownFill.rgb : _UpFill.rgb, fillB = newDown ? _DownFill.rgb : _UpFill.rgb;
                float3 triA = prevDown ? _DownTri.rgb : _UpTri.rgb, triB = newDown ? _DownTri.rgb : _UpTri.rgb;
                float3 edgeA = prevDown ? _DownEdge.rgb : _UpEdge.rgb, edgeB = newDown ? _DownEdge.rgb : _UpEdge.rgb;
                float fw = max(max(fwidth(uv.x), fwidth(uv.y)), 0.0001);
                float spd = max(_WaveSpeed, 0.01);

                // Dolgu: dalga gecene kadar onceki yonun, sonra yeni yonun rengi (keskin cephe).
                float dPix = waveDist(uv);
                float ltPix = since - dPix / spd;
                float3 col = ltPix < 0.0 ? fillA : fillB;
                float alpha = _FillAlpha;

                // Dalga cephesi: yeni cerceve rengi, sonerek (HTML cizgi 3 px = 0.2 birim).
                if (flipped && since >= 0.0 && since < 0.8)
                {
                    float front = Cov(0.1 - abs(dPix - since * _WaveSpeed), fw) * 0.5 * (1.0 - since / 0.8);
                    col = lerp(col, edgeB, front);
                    alpha = max(alpha, front);
                }

                // Kayma fazi: yercekimi yonunde, cevrilmede surekli (HTML'deki sicrama yok).
                float phase = _TriSpeed * (flipped && since >= 0.0 ? (_PrevDirection * _FlipTime + _Direction * since) : _Direction * t);
                float2 q = float2(uv.x, uv.y + phase);
                float row = floor(q.y / CELL);

                // Sinirdan gecis dalgasi (D11, efekt studyosu "Kosan ucgenler"): ucgenler cekim yonunde kosar.
                // Yalniz dalga yasarken komsu satirlar da cizilir (ucgen hucresinden tasar).
                float cross = t - _CrossTime;
                float reach = (cross >= 0.0 && cross < CROSS_LIFE) ? 1.0 : 0.0;
                [loop] for (float k = -reach; k <= reach; k += 1.0)
                {
                    float cy = row + k;
                    float odd = fmod(abs(cy), 2.0);
                    float cx = floor((q.x - odd * CELL * 0.5) / CELL);
                    float hsh = frac(abs(sin(cx * 12.9898 + cy * 78.233) * 43758.5453));
                    float s = 1.4 + hsh * 1.4;
                    float2 center = float2(cx * CELL + odd * CELL * 0.5 + CELL * 0.5, cy * CELL + CELL * 0.5);
                    float2 shown = float2(center.x, center.y - phase);

                    // Her ucgen kendi yerel cevrilme zamaninda: duzlesip ters yonde asarak acilir, murekkep nabzi atar.
                    float lt = since - waveDist(shown) / spd;
                    float sy = _PrevDirection;
                    float3 tc = triA;
                    if (lt >= FLIP_DUR) { sy = _Direction; tc = triB; }
                    else if (lt >= 0.0) { sy = _PrevDirection + (_Direction - _PrevDirection) * easeOutBack(lt / FLIP_DUR); tc = triB; }
                    float a = _TriStrength;
                    a *= clearMul(_Clear0, shown) * clearMul(_Clear1, shown) * clearMul(_Clear2, shown) * clearMul(_Clear3, shown);
                    float ink = inkAt(lt);
                    if (ink > 0.0)
                    {
                        tc = lerp(tc, edgeB, ink);
                        a = a + (0.9 - a) * (ink / INK_MAX);
                    }
                    float w = 0.0;
                    if (reach > 0.0)
                    {
                        float d = length(shown - _CrossPoint.xy);
                        float b = (cross - d * 0.05) / 0.75;
                        if (b > 0.0 && b < 1.0) w = exp(-d / 5.0) * sin(b * 3.14159265);
                        a = min(1.0, a + 0.55 * w * min(1.0, a / max(_TriStrength, 0.001)));
                        if (w > 0.25) tc = edgeB;
                    }
                    if (abs(sy) >= 0.02 && a > 0.001)
                    {
                        // Unity (y yukari) -> canvas (y asagi); sy canvas'ta dikey olcek: yerel y, sy'ye bolunur.
                        float2 p = q - center;
                        p.y += _Direction * 2.2 * w;
                        p /= 1.0 + 0.25 * w;
                        float2 pc = float2(p.x, -p.y / sy);
                        float cov = Cov(-TriSdf(pc, s) * (0.5 + 0.5 * min(abs(sy), 1.0)) * (1.0 + 0.25 * w), fw);
                        col = lerp(col, tc, cov * a);
                    }
                }

                // Cerceve bandi + ince acik ic cizgi (HTML yalniz solu cizer; sag aynalanmistir).
                float3 bandC = ltPix < 0.0 ? edgeA : edgeB;
                float dl = uv.x, dr = _ZoneSize.x - uv.x, db = uv.y, dt = _ZoneSize.y - uv.y;
                float band = max(max(_BoundaryEdges.x * Cov(EDGE_W - dl, fw), _BoundaryEdges.y * Cov(EDGE_W - dr, fw)),
                                 max(_BoundaryEdges.z * Cov(EDGE_W - db, fw), _BoundaryEdges.w * Cov(EDGE_W - dt, fw)));
                float lineW = 0.1;
                float lineC = EDGE_W + lineW * 0.5;
                float lineM = max(max(_BoundaryEdges.x * Cov(lineW * 0.5 - abs(dl - lineC), fw), _BoundaryEdges.y * Cov(lineW * 0.5 - abs(dr - lineC), fw)),
                                  max(_BoundaryEdges.z * Cov(lineW * 0.5 - abs(db - lineC), fw), _BoundaryEdges.w * Cov(lineW * 0.5 - abs(dt - lineC), fw)));
                lineM *= (1.0 - band);
                col = lerp(col, float3(1, 1, 1), lineM * 0.6);
                col = lerp(col, bandC, band);
                alpha = max(alpha, max(band, lineM * 0.6));

                return fixed4(col, alpha);
            }
        ENDCG
        }
    }
}
