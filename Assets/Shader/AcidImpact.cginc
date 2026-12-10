// Asit temas tepkisi: PixelArtAcid ve FlowingPixelAcid ortak kullanır.
// _AcidImpact = (x px, y px, yaş sn, güç). Yaşı AcidReaction (CPU) her kare yazar; shader _Time kullanmaz,
// çünkü URP'de _Time sahne yüklemede sıfırlanmaz. Yuva canlı değilse bütün fonksiyonlar tam 0 döndürür,
// böylece darbe yokken çıktı eskisiyle piksel piksel aynı kalır.
// Properties bloğu include edilemediği için property'ler her shader'da ayrıca tanımlanır.
#ifndef ACID_IMPACT_INCLUDED
#define ACID_IMPACT_INCLUDED

float4 _AcidImpact;
float _ImpactFPS;
float _ImpactDuration;
float _CraterDepth;
float _CraterWidth;
float _CraterRecover;
fixed4 _FlashColor;
float _FlashRadius;
float _FlashTime;
float _RippleAmp;
float _RippleSpeed;
float _RippleWavelength;
float _RippleDecay;
float _RippleFalloff;
float _BoilRadius;
float _BoilThreshold;

inline bool AcidLive()
{
    return _AcidImpact.w > 0.0 && _AcidImpact.z >= 0.0 && _AcidImpact.z < _ImpactDuration;
}

// Yaş, darbenin kendi kare hızına (_ImpactFPS) kesilir.
inline float AcidAge()
{
    return floor(_AcidImpact.z * _ImpactFPS) / max(_ImpactFPS, 1.0);
}

// Yüzey ofseti (px): temas sütununda çöken ve toparlanan çukur. Negatif.
float AcidCrater(float px)
{
    if (!AcidLive()) return 0.0;
    float t = AcidAge();
    float dx = abs(px + 0.5 - _AcidImpact.x);
    float w = max(_CraterWidth, 1e-3);
    return -_CraterDepth * exp(-(dx * dx) / (w * w)) * exp(-_CraterRecover * t) * _AcidImpact.w;
}

// Yüzey ofseti (px): temas noktasından iki yana yayılan, zamanla ve uzaklıkla sönen dalga treni.
// Ön cephe _RippleSpeed ile ilerler; cephenin önü düz, arkası dalgalı. Oyuncu yeniden doğduğunda
// (≈1.3 sn) hâlâ görünür: "biraz önce burada öldüm" izi.
float AcidRipple(float px)
{
    if (!AcidLive()) return 0.0;
    float t = AcidAge();
    float lambda = max(_RippleWavelength, 1.0);
    float dx = abs(px + 0.5 - _AcidImpact.x);
    float ahead = dx - _RippleSpeed * t;                       // > 0: cephe henüz gelmedi
    float front = saturate(1.0 - ahead / lambda);              // cephede bir dalga boyu yumuşak giriş
    float env = exp(-_RippleDecay * t) * exp(-dx / max(_RippleFalloff, 1.0)) * front;
    float fade = saturate(1.0 - t / _ImpactDuration);          // süre sonunda tam 0'a iner
    return _RippleAmp * env * fade * sin(6.2831853 * ahead / lambda) * _AcidImpact.w;
}

// Yakından geçen hareketli tehlikeye doğru yüzey kabarması (px, pozitif). AcidReaction yazar:
// (x px, güç 0..1, yükseklik px, genişlik px). Yazılmadıkça tam 0.
float4 _AcidAttract;

float AcidAttractBulge(float px)
{
    if (_AcidAttract.y <= 0.0) return 0.0;
    float dx = abs(px + 0.5 - _AcidAttract.x);
    float w = max(_AcidAttract.w, 1e-3);
    return _AcidAttract.y * _AcidAttract.z * exp(-(dx * dx) / (w * w));
}

// 0..1: temas çevresinde kabarcık yoğunluğu artışı (kaynama), süre boyunca söner.
float AcidBoil(float2 p)
{
    if (!AcidLive()) return 0.0;
    float d = length(p + 0.5 - _AcidImpact.xy);
    return saturate(1.0 - d / max(_BoilRadius, 1.0)) * saturate(1.0 - AcidAge() / _ImpactDuration) * _AcidImpact.w;
}

// Batan cisimler (ClockAcidSink, docs/saat-asit-batis-plani.md). AcidReaction her yuvayı sahibinin isteğiyle yazar:
// _AcidSink[i] = (x px, yarı genişlik px, güç 0..1, kubbe px). _AcidSinkParams = (çukur px, dudak px, köpük px, kaynama yarıçapı px).
// Boş yuvanın gücü 0: yazılmadıkça bütün fonksiyonlar tam 0 döndürür.
#define ACID_MAX_SINKS 8
float4 _AcidSink[ACID_MAX_SINKS];
float4 _AcidSinkParams;

// Yüzey ofseti (px): cismin genişliğinde çukur, kenarlarında menisküs dudağı (3 px), ortada kubbe (glup).
float AcidSinkOffset(float px)
{
    float offset = 0.0;
    [unroll] for (int i = 0; i < ACID_MAX_SINKS; i++)
    {
        float4 s = _AcidSink[i];
        if (s.z <= 0.0 && s.w <= 0.0) continue;
        float dx = abs(px + 0.5 - s.x);
        if (dx < s.y) offset -= _AcidSinkParams.x * s.z;
        else if (dx < s.y + 3.0) offset += _AcidSinkParams.y * s.z;
        offset += s.w * exp(-(dx * dx) / 100.0);
    }
    return offset;
}

// Cismin çevresinde köpüğe eklenen kalınlık (px).
float AcidSinkFoam(float px)
{
    float foam = 0.0;
    [unroll] for (int i = 0; i < ACID_MAX_SINKS; i++)
    {
        float4 s = _AcidSink[i];
        if (s.z <= 0.0) continue;
        if (abs(px + 0.5 - s.x) < s.y + 3.0) foam = max(foam, _AcidSinkParams.z * s.z);
    }
    return foam;
}

// 0..1: cismin çevresinde, yüzeyin hemen altında yoğun kaynama. depthPx = yüzeyden aşağı uzaklık.
float AcidSinkBoil(float px, float depthPx)
{
    float boil = 0.0;
    float r = max(_AcidSinkParams.w, 1.0);
    [unroll] for (int i = 0; i < ACID_MAX_SINKS; i++)
    {
        float4 s = _AcidSink[i];
        if (s.z <= 0.0) continue;
        float d = max(abs(px + 0.5 - s.x) - s.y, 0.0) + max(depthPx, 0.0);
        boil = max(boil, saturate(1.0 - d / r) * s.z);
    }
    return boil;
}

// 1 = parlama yarıçapı içinde ve parlama süresi dolmamış.
float AcidFlash(float2 p)
{
    if (!AcidLive() || AcidAge() > _FlashTime) return 0.0;
    return step(length(p + 0.5 - _AcidImpact.xy), _FlashRadius);
}

#endif
