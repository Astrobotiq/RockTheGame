// Riso nokta fonksiyonu: kenarı 1 piksel yumuşatılmış analitik daire (RisoDot ve ArmHalftone ortak kullanır).
#ifndef RISO_CIRCLE_INCLUDED
#define RISO_CIRCLE_INCLUDED

float Circle(float2 p, float2 center, float radius)
{
    float d = length(p - center) - radius;
    float aa = max(fwidth(d), 1e-4);
    return 1.0 - smoothstep(-aa, aa, d);
}

#endif
