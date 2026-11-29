// Seviye arka planlarının ortak kısmı (docs/systems/background.md).
// Quad kameranın çocuğudur; desen dünya konumundan hesaplanır, zaman kullanılmaz.
#ifndef LEVEL_BACKGROUND_INCLUDED
#define LEVEL_BACKGROUND_INCLUDED

#include "UnityCG.cginc"

fixed4 _BaseColor;
float _Strength;
float _Scale;
float _Parallax;
float _Seed;

struct v2f
{
    float4 pos : SV_POSITION;
    float2 world : TEXCOORD0;
};

v2f vertBackground(appdata_base v)
{
    v2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.world = mul(unity_ObjectToWorld, v.vertex).xy;
    return o;
}

// Desen uzayı: parallax 0 = dünyaya sabit, 1 = ekrana yapışık.
float2 BackgroundPos(float2 world)
{
    return (world - _WorldSpaceCameraPos.xy * _Parallax) / max(_Scale, 0.01);
}

// sin'siz hash: büyük ve negatif koordinatlarda bozulmaz.
float Hash21(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float ValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = Hash21(i);
    float b = Hash21(i + float2(1, 0));
    float c = Hash21(i + float2(0, 1));
    float d = Hash21(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

// sdf < 0 iç. aa: bir pikselin sdf birimindeki boyu.
float Coverage(float sdf, float aa)
{
    return saturate(0.5 - sdf / max(aa, 1e-5));
}

#endif
