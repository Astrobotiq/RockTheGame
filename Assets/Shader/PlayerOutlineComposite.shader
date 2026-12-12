// PlayerOutlineRing'in shader'ı: maskenin DIŞINA iki halka basar, siluetin içine dokunmaz. Ekranı kaplayan üçgen
// sahnenin sıralamasında (sorting layer Player) çizilir; maske _PlayerOutlineMask, maske pass'inin materyale bağladığı dokudur.
// Halkalar maske (CRT) pikselinde ölçülür:
//   kâğıt   = siluetten kare uzaklıkla _PaperWidth piksel içinde (8 komşu),
//   mürekkep = o kâğıt halkasından yuvarlak _InkWidth piksel içinde (1+1'de: 5x5 eksi 4 köşe).
// Mockup'taki dilate zinciriyle aynı (docs/ui-research/player-outline, K2).
// _ShadowColor.a > 0 ise kâğıtlı silüetin _ShadowOffset kaydırılmış gölgesi halkaların altına basılır (hayalet).
Shader "Hidden/PlayerOutlineComposite"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, Zero One
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag

            TEXTURE2D(_PlayerOutlineMask);
            float4 _PlayerOutlineMaskSize;
            half4  _PaperColor;
            half4  _InkColor;
            int    _PaperWidth;
            int    _InkWidth;
            half4  _ShadowColor;
            float4 _ShadowOffset;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            // Mesh konumu ve kamera matrisi kullanılmaz: köşeler doğrudan ekranı kaplar.
            Varyings Vert(uint vertexID : SV_VertexID)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(vertexID);
                o.uv = GetFullScreenTriangleTexCoord(vertexID);
                return o;
            }

            bool Inside(int2 texel)
            {
                texel = clamp(texel, int2(0, 0), int2(_PlayerOutlineMaskSize.xy) - 1);
                return LOAD_TEXTURE2D(_PlayerOutlineMask, texel).r > 0.5;
            }

            // Kâğıtlı silüet kaydırılmış konumda bu pikseli örtüyor mu.
            bool InShadow(int2 center)
            {
                [loop] for (int y = -_PaperWidth; y <= _PaperWidth; y++)
                {
                    [loop] for (int x = -_PaperWidth; x <= _PaperWidth; x++)
                    {
                        if (Inside(center + int2(x, y))) return true;
                    }
                }
                return false;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // CRTFilter'ın piksel ızgarasıyla aynı: floor(uv * çözünürlük).
                int2 center = int2(floor(input.uv * _PlayerOutlineMaskSize.xy));
                if (Inside(center)) return half4(0, 0, 0, 0);

                int radius = _PaperWidth + _InkWidth;
                float inkLimit = _InkWidth * _InkWidth + _InkWidth * 0.5;
                bool ink = false;

                [loop] for (int y = -radius; y <= radius; y++)
                {
                    [loop] for (int x = -radius; x <= radius; x++)
                    {
                        if (!Inside(center + int2(x, y))) continue;

                        int2 offset = abs(int2(x, y));
                        if (max(offset.x, offset.y) <= _PaperWidth) return _PaperColor;

                        float2 beyond = max(offset - _PaperWidth, 0);
                        ink = ink || dot(beyond, beyond) <= inkLimit;
                    }
                }

                if (ink) return _InkColor;
                if (_ShadowColor.a > 0 && InShadow(center - int2(_ShadowOffset.xy))) return _ShadowColor;
                return half4(0, 0, 0, 0);
            }
            ENDHLSL
        }
    }
}
