// "Tarama" arka planı: iki yönlü, hafif düzensiz çapraz çizgiler.
Shader "RockTheGame/Background/Hatch"
{
    Properties
    {
        _BaseColor ("Zemin", Color) = (0.322, 0.439, 0.651, 1)
        _LineColor ("Çizgi", Color) = (0.467, 0.784, 0.533, 1)
        _Strength ("Güç", Range(0,1)) = 0.25
        _Scale ("Ölçek", Float) = 1
        _Parallax ("Parallax", Range(0,1)) = 0.1
        _Seed ("Tohum", Float) = 0
        _Spacing ("Çizgi aralığı (birim)", Float) = 0.35
        _LineWidth ("Çizgi kalınlığı (aralığa oran)", Range(0,1)) = 0.45
        _Wobble ("Düzensizlik (aralığa oran)", Range(0,1)) = 0.35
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

            fixed4 _LineColor;
            float _Spacing;
            float _LineWidth;
            float _Wobble;

            // u: çizgilere dik koordinat (aralık biriminde), along: çizgi boyunca (dünya birimi).
            float Lines(float u, float along, float family)
            {
                float aa = fwidth(u); // d'den değil u'dan: d çizgi indeksiyle sıçrar
                float cover = 0;
                // Komşu çizgiler de bakılır: kalın ya da çok oynayan çizgi yarı aralıkta kesilmesin.
                for (int k = -1; k <= 1; k++)
                {
                    float i = floor(u + 0.5) + k;
                    float2 n = float2(i * 7.31 + family + _Seed, along * 0.9);
                    float offset = (ValueNoise(n) - 0.5) * _Wobble;
                    float width = _LineWidth * (0.6 + 0.8 * ValueNoise(n * float2(1, 2.7) + 19.3));
                    cover = max(cover, Coverage(abs(u - i - offset) - width * 0.5, aa));
                }
                return cover;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 p = BackgroundPos(IN.world);
                float a = (p.x + p.y) * 0.7071068;
                float b = (p.x - p.y) * 0.7071068;
                float spacing = max(_Spacing, 0.01);
                float cover = max(Lines(a / spacing, b, 0), Lines(b / spacing, a, 113));
                return fixed4(lerp(_BaseColor.rgb, _LineColor.rgb, cover * _Strength), 1);
            }
        ENDCG
        }
    }
}
