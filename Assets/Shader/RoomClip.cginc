// Node görselini kendi odasının dünya dikdörtgeninde kırpar (docs/dunya-etkilesimi-plani.md, K1).
// Dikdörtgeni RoomClippedRenderer MaterialPropertyBlock ile yazar; yazılmazsa varsayılan dev dikdörtgen hiçbir şeyi kırpmaz.
#ifndef ROOM_CLIP_INCLUDED
#define ROOM_CLIP_INCLUDED

float4 _RoomClipRect;      // dünya: minX, minY, maxX, maxY
float _RoomClipSoftness;   // kenardan içeri sönme genişliği (dünya birimi)

float RoomClipMask(float2 worldPos)
{
    float2 inside = min(worldPos - _RoomClipRect.xy, _RoomClipRect.zw - worldPos);
    return saturate(min(inside.x, inside.y) / max(_RoomClipSoftness, 1e-4));
}

#endif
