// Asit havuzu ile hareketli tehlike arasındaki piksel köprü (docs/systems/hazards.md "Çekim ve köprü").
// Şekil dünya uzayında, havuzun piksel ızgarasında (floor): altta geniş, boyunda ince, üstte yine geniş.
// Kontur yok; kenarda 1 piksel havuzun köpük rengi. Değerleri AcidBridge MaterialPropertyBlock ile yazar.
Shader "Sprites/Custom/AcidBridge"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _AcidColor ("Acid Color", Color) = (0.12, 0.73, 0.16, 1)
        _FoamColor ("Foam Color", Color) = (0.78, 1.0, 0.44, 1)
        [HideInInspector] _BridgeEnds ("Ends (bottom xy, top xy)", Vector) = (0, 0, 0, 1)
        [HideInInspector] _BridgeShape ("Half widths (bottom, neck, top), PPU", Vector) = (0.5, 0.25, 0.3, 16)
        [HideInInspector] _GridOrigin ("Pixel Grid Origin", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="False"
            "DisableBatching"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 worldPos : TEXCOORD0;
            };

            fixed4 _AcidColor, _FoamColor;
            float4 _BridgeEnds, _BridgeShape, _GridOrigin;

            v2f vert (appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xy;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float ppu = max(_BridgeShape.w, 1.0);
                float pixel = 1.0 / ppu;
                float2 p = (floor((i.worldPos - _GridOrigin.xy) * ppu) + 0.5) * pixel + _GridOrigin.xy;

                float2 bottom = _BridgeEnds.xy, top = _BridgeEnds.zw;
                if (p.y > top.y) discard;

                float t = saturate((p.y - bottom.y) / max(top.y - bottom.y, 1e-3));
                float k = (2.0 * t - 1.0) * (2.0 * t - 1.0);
                float halfWidth = lerp(_BridgeShape.y, t < 0.5 ? _BridgeShape.x : _BridgeShape.z, k);
                halfWidth = max(halfWidth, 0.5 * pixel);   // ince boyun kesintisiz kalsın

                float dx = abs(p.x - lerp(bottom.x, top.x, t));
                if (dx > halfWidth) discard;

                float3 col = (dx > halfWidth - pixel) ? _FoamColor.rgb : _AcidColor.rgb;
                float a = i.color.a;
                return fixed4(col * i.color.rgb * a, a);
            }
        ENDCG
        }
    }
}
