// Peri kavanozu shader'larının ortak parçaları (docs/peri-kavanoz-gorsel-plani.md).
// Hepsi sprite / particle / line quad'ı üstünde UV'den yerel birim koordinata geçip SDF çizer: doku yok, kenarlar fwidth ile
// antialiased (piksel art değil).
#ifndef FAIRY_JAR_COMMON_INCLUDED
#define FAIRY_JAR_COMMON_INCLUDED

#include "UnityCG.cginc"

struct fj_appdata
{
    float4 vertex   : POSITION;
    float4 color    : COLOR;
    float4 texcoord : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct fj_v2f
{
    float4 vertex : SV_POSITION;
    fixed4 color  : COLOR;
    float4 uv     : TEXCOORD0;
    UNITY_VERTEX_OUTPUT_STEREO
};

// d < 0 içeride. Kenar bir ekran pikseli genişliğinde yumuşar.
inline float fj_fill(float d)
{
    float w = max(fwidth(d), 1e-5);
    return saturate(0.5 - d / w);
}

// d = 0 çizgisinin etrafında w kalınlığında kontur.
inline float fj_stroke(float d, float w)
{
    return fj_fill(abs(d) - w * 0.5);
}

inline float2 fj_rot(float2 p, float a)
{
    float s = sin(a), c = cos(a);
    return float2(c * p.x - s * p.y, s * p.x + c * p.y);
}

// Köşe yarıçapları r = (sağ üst, sağ alt, sol üst, sol alt). b yarım boy.
inline float fj_roundBox(float2 p, float2 b, float4 r)
{
    r.xy = (p.x > 0.0) ? r.xy : r.zw;
    r.x  = (p.y > 0.0) ? r.x  : r.y;
    float2 q = abs(p) - b + r.x;
    return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r.x;
}

inline float fj_box(float2 p, float2 b)
{
    float2 q = abs(p) - b;
    return min(max(q.x, q.y), 0.0) + length(max(q, 0.0));
}

inline float fj_ellipse(float2 p, float2 r)
{
    // Yaklaşık: içeride/kenarda doğru, AA için yeterli.
    float k = length(p / r);
    return (k - 1.0) * min(r.x, r.y);
}

// Dört köşeli yıldız: uçlar r1, iç köşeler (45°) r2, düz kenarlar.
inline float fj_star4(float2 p, float r1, float r2)
{
    p = abs(p);
    if (p.y > p.x) p = p.yx;
    float2 a = float2(r1, 0.0);
    float2 b = float2(r2, r2) * 0.70710678;
    float2 e = b - a, w = p - a;
    float h = saturate(dot(w, e) / dot(e, e));
    float dist = length(w - e * h);
    float side = e.x * w.y - e.y * w.x; // > 0: kenarın iç tarafı
    return side > 0.0 ? -dist : dist;
}

// Dışbükey dörtgen (saat yönünün tersine köşeler): kenar doğrularına uzaklıkların en büyüğü, sivri (miter) köşe verir.
inline float fj_quad(float2 p, float2 v0, float2 v1, float2 v2, float2 v3)
{
    float2 v[4] = { v0, v1, v2, v3 };
    float d = -1e5;
    [unroll] for (int i = 0; i < 4; i++)
    {
        float2 a = v[i], b = v[(i + 1) % 4];
        float2 e = normalize(b - a);
        float2 n = float2(e.y, -e.x); // CCW çokgende dış normal
        d = max(d, dot(p - a, n));
    }
    return d;
}

// Önceden çarpılmış "over".
inline float4 fj_over(float4 dst, float3 rgb, float a)
{
    return float4(rgb * a + dst.rgb * (1.0 - a), a + dst.a * (1.0 - a));
}

#endif
