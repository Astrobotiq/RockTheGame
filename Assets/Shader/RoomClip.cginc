// Node görselini kendi odasının dünya dikdörtgeninde kırpar (docs/dunya-etkilesimi-plani.md, K1).
// Dikdörtgeni RoomClippedRenderer MaterialPropertyBlock ile yazar; yazılmazsa varsayılan dev dikdörtgen hiçbir şeyi kırpmaz.
#ifndef ROOM_CLIP_INCLUDED
#define ROOM_CLIP_INCLUDED

float4 _RoomClipRect;      // dünya: minX, minY, maxX, maxY
float _RoomClipSoftness;   // kenardan içeri sönme genişliği (dünya birimi)
// Ek alanlı oda: alanlar + dikiş köprüleri. Sayı 0 ise yalnız _RoomClipRect kullanılır.
float4 _RoomClipRects[8];
float _RoomClipRectCount;

float RoomClipRectMask(float2 worldPos, float4 rect)
{
    float2 inside = min(worldPos - rect.xy, rect.zw - worldPos);
    return saturate(min(inside.x, inside.y) / max(_RoomClipSoftness, 1e-4));
}

float RoomClipMask(float2 worldPos)
{
    int count = (int)_RoomClipRectCount;
    if (count <= 0) return RoomClipRectMask(worldPos, _RoomClipRect);

    float mask = 0.0;
    for (int i = 0; i < 8; i++)
        if (i < count) mask = max(mask, RoomClipRectMask(worldPos, _RoomClipRects[i]));
    return mask;
}

#endif
