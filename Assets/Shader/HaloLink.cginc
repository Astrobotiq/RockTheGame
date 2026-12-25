// Yan yana iki node halkasının su damlası gibi birleşmesi (docs/dunya-etkilesimi-plani.md, Bölüm B).
// Komşular NodeHaloLink'ten MaterialPropertyBlock ile gelir. _Self.z = 0 (bağlı değil) iken shader eski
// UV yolunu birebir izler: görüntü değişmez.
#ifndef HALO_LINK_INCLUDED
#define HALO_LINK_INCLUDED

float4 _Self;        // xy dünya merkezi, z dış yarıçap (dünya; 0 = bağlı değil), w kimlik
float4 _SelfTint;    // rgb kendi rengi, a halka genişliği (dünya)
float4 _Nbr[4];      // _Self ile aynı düzen (z = 0 boş yuva)
float4 _NbrTint[4];  // _SelfTint ile aynı düzen
float _K;            // yapışkanlık (dünya birimi); iki halka materyalinde aynı olmalı
float _Pad;          // bağlıyken quad büyütmesi (boyun iki dairenin dışında oluşur)
float _TintMix;      // boyunda renk karışımı

bool HaloLinked() { return _Self.z > 0; }

// Bağlıyken quad'ı ve UV'yi kendi merkezi etrafında büyütür. Dünya uzayında yapılır, sprite'ın
// vertex'leri önceden dünyaya çevrilmiş olsa da doğru kalır.
void HaloPad(inout float2 worldPos, inout float2 uv, float2 uvCentre)
{
    if (!HaloLinked()) return;
    float pad = max(_Pad, 1.0);
    worldPos = _Self.xy + (worldPos - _Self.xy) * pad;
    uv = uvCentre + (uv - uvCentre) * pad;
}

// Quilez polinom smooth-min; h = a'nın payı.
float HaloSmin(float a, float b, float k, out float h)
{
    h = saturate(0.5 + 0.5 * (b - a) / k);
    return lerp(b, a, h) - k * h * (1.0 - h);
}

// Halka dalgasının ağırlığı: komşuyla dikişte 0 (iki yan da dinlenme halkasını çizer), fade kadar uzakta 1.
float HaloSeamWeight(float2 p, float fade)
{
    float dSelf = length(p - _Self.xy) - _Self.z;
    float weight = 1.0;
    [unroll] for (int i = 0; i < 4; i++)
    {
        if (_Nbr[i].z <= 0) continue;
        weight = min(weight, saturate((length(p - _Nbr[i].xy) - _Nbr[i].z - dSelf) / fade));
    }
    return weight;
}

// Birleşik alanın normalize yarıçapı (1 = dış kenar). Piksel bir komşuya daha yakınsa onu komşu çizer
// (Voronoi sahipliği), böylece örtüşen bölge iki kez boyanmaz. Eşitlikte küçük kimlik kazanır.
float HaloLinkedRadius(float2 p, out float3 tint, out float tintWeight)
{
    float dSelf = length(p - _Self.xy) - _Self.z;
    float d = dSelf;
    float width = _SelfTint.a;
    float neighbourShare = 0;
    tint = _SelfTint.rgb;

    [unroll] for (int i = 0; i < 4; i++)
    {
        if (_Nbr[i].z <= 0) continue;
        float dn = length(p - _Nbr[i].xy) - _Nbr[i].z;
        if (dn < dSelf || (dn == dSelf && _Nbr[i].w < _Self.w)) discard;

        float h;
        d = HaloSmin(d, dn, max(_K, 1e-4), h);
        // Halka genişliği ve renk de aynı payla karışır: farklı boydaki iki node'da dikişte atlama olmaz.
        width = lerp(_NbrTint[i].a, width, h);
        tint = lerp(_NbrTint[i].rgb, tint, h);
        neighbourShare = lerp(1.0, neighbourShare, h);
    }

    // Payı iki katına çıkarınca dikişte iki quad da aynı karışıma ulaşır (0.5 → 1).
    tintWeight = saturate(2.0 * neighbourShare);
    return 1.0 + d / max(width, 1e-4);
}

#endif
