Shader "Sprites/Custom/PixelArtAcid"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,0)
        [PerRendererData] _AlphaSplitEnabled ("Alpha Split Enabled", Float) = 0

        [Header(Acid Colors)]
        _AcidColor ("Acid Color", Color) = (0.12, 0.73, 0.16, 1)
        _BubbleColor ("Bubble Color", Color) = (0.35, 0.88, 0.28, 1)
        _FoamColor ("Foam Color", Color) = (0.78, 1.0, 0.44, 1)
        
        [Header(Wave Settings)]
        _AcidLevel ("Acid Level (0-1)", Range(0, 1)) = 0.85
        _FoamThickness ("Foam Thickness (Pixels)", Float) = 1.0
        _PixelScale ("Pixel Scale (XY Grid)", Vector) = (32, 32, 0, 0)
        _WaveSpeed ("Wave Speed (Time Multiplier)", Float) = 3.0
        _WaveFrequency ("Wave Wavelength (Pixels)", Float) = 32.0
        _WaveAmplitude ("Wave Amplitude (Pixels)", Float) = 2.0
        _FPS ("Animation FPS", Float) = 6.0
        
        [Header(Bubble Settings)]
        _BubbleDensity ("Bubble Spacing (Pixels)", Float) = 8.0
        _BubbleSpeed ("Bubble Speed (Pixels/Sec)", Float) = 15.0
        _BubbleThreshold ("Bubble Density Control (0-1)", Range(0, 1)) = 0.85

        [Header(Popping Bubbles)]
        _PopRadius ("Pop Bubble Radius (Pixels)", Float) = 9.0
        _PopPeriod ("Pop Period (s)", Float) = 2.2
        _PopTime ("Pop Duration (s)", Float) = 0.9
        _PopSlot ("One Bubble Per (Pixels)", Float) = 72.0

        [Header(Impact Reaction)]
        [HideInInspector] _AcidImpact ("Impact (x px, y px, age, strength)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _AcidAttract ("Attract (x px, strength, height px, width px)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _AcidSinkParams ("Sink look (dip px, lip px, foam px, boil radius px)", Vector) = (0, 0, 0, 0)
        _ImpactFPS ("Impact FPS", Float) = 12.0
        _ImpactDuration ("Impact Duration (s)", Float) = 0.6
        _CraterDepth ("Crater Depth (Pixels)", Float) = 3.0
        _CraterWidth ("Crater Width (Pixels)", Float) = 4.0
        _CraterRecover ("Crater Recover (1/s)", Float) = 12.0
        _FlashColor ("Flash Color", Color) = (0.957, 1.0, 0.878, 1)
        _FlashRadius ("Flash Radius (Pixels)", Float) = 6.0
        _FlashTime ("Flash Time (s)", Float) = 0.1
        _RippleAmp ("Ripple Amplitude (Pixels)", Float) = 3.0
        _RippleSpeed ("Ripple Speed (Pixels/Sec)", Float) = 24.0
        _RippleWavelength ("Ripple Wavelength (Pixels)", Float) = 14.0
        _RippleDecay ("Ripple Decay (1/s)", Float) = 0.8
        _RippleFalloff ("Ripple Falloff (Pixels)", Float) = 120.0
        _BoilRadius ("Boil Radius (Pixels)", Float) = 40.0
        _BoilThreshold ("Boil Bubble Threshold", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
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
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnityCG.cginc"
            #include "AcidImpact.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _AlphaTex;
            
            fixed4 _Color;
            fixed4 _AcidColor;
            fixed4 _BubbleColor;
            fixed4 _FoamColor;
            
            float _AcidLevel;
            float _FoamThickness;
            float4 _PixelScale;
            float _WaveSpeed;
            float _WaveFrequency;
            float _WaveAmplitude;
            float _FPS;
            
            float _BubbleDensity;
            float _BubbleSpeed;
            float _BubbleThreshold;

            float _PopRadius;
            float _PopPeriod;
            float _PopTime;
            float _PopSlot;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                // Kabarcıklar yüzeyin üstüne taşar: quad'ın üst kenarı yukarı uzar (16 piksel/birim; batch'te ölçek 1).
                float scaleY = length(float3(unity_ObjectToWorld._m01, unity_ObjectToWorld._m11, unity_ObjectToWorld._m21));
                float grow = IN.texcoord.y > 0.5 ? _PopRadius * 1.9 + 6.0 : 0.0;
                float4 position = IN.vertex;
                position.y += grow / (16.0 * max(scaleY, 1e-4));
                OUT.vertex = UnityObjectToClipPos(position);
                OUT.texcoord = IN.texcoord;
                OUT.texcoord.y += grow / max(_PixelScale.y, 1.0);
                OUT.color = IN.color * _Color;
                #ifdef PIXELSNAP_ON
                OUT.vertex = UnityPixelSnap (OUT.vertex);
                #endif

                return OUT;
            }

            // Simple pseudo-random hash function for bubble generation
            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            fixed4 SampleSpriteTexture (float2 uv)
            {
                fixed4 color = tex2D (_MainTex, uv);
#if ETC1_EXTERNAL_ALPHA
                fixed4 alpha = tex2D (_AlphaTex, uv);
                color.a = alpha.r;
#endif //ETC1_EXTERNAL_ALPHA
                return color;
            }

            bool inPixels(float2 p, float2 corner, float2 size)
            {
                float2 q = p - floor(corner + 0.5);
                return all(q >= 0.0) && all(q < size);
            }

            // Şişip patlayan kabarcık (Efekt Stüdyosu "asit"): dilim başına bir tane, yüzeyde yarım kubbe, sonra damlalar.
            // Dönen değer: a > 0 ise piksel kabarcığın.
            float4 popBubble(float2 px, float width, float level, float waveStep, float waveTime)
            {
                float slot = max(min(_PopSlot, width), 24.0);
                float id = floor(px.x / slot);
                float t = floor(_Time.y * 12.0) / 12.0 + hash(float2(id, 3.0)) * _PopPeriod;
                float cycle = floor(t / _PopPeriod);
                float q = (t - cycle * _PopPeriod) / _PopTime;
                if (q <= 0.0 || q > 1.0) return 0.0;

                float c = floor(id * slot + 10.0 + hash(float2(id, cycle)) * (slot - 20.0));
                float radius = _PopRadius * (hash(float2(cycle, id)) > 0.5 ? 1.0 : 0.67);
                float h = floor(level + sin(c * waveStep + waveTime) * _WaveAmplitude) - 1.0;
                float2 p = floor(px);
                float dx = p.x - c;

                if (q < 0.7)
                {
                    float k = radius * sqrt(q / 0.7);
                    if (abs(dx) > floor(k + 0.5)) return 0.0;
                    float top = floor(sqrt(max(k * k - dx * dx, 0.0)) + 0.5);
                    if (inPixels(p, float2(c - k * 0.45, h + k * 0.5), 2.0)) return float4(0.96, 1.0, 0.88, 1.0);
                    if (p.y >= h + top - 1.0 && p.y < h + top + 1.0) return float4(_FoamColor.rgb, 1.0);
                    if (p.y >= h && p.y < h + top) return float4(_AcidColor.rgb, 1.0);
                    return 0.0;
                }

                float u = (q - 0.7) / 0.3;
                for (int i = -2; i <= 2; i++)
                {
                    if (i == 0) continue;
                    float2 drop = float2(c + i * (radius * 0.5 + 5.0 * u),
                                         h + radius * 0.8 + (3.0 - abs(i)) * 5.0 * u - 16.0 * u * u);
                    if (inPixels(p, drop, 2.0)) return float4(_FoamColor.rgb, 1.0);
                }
                if (inPixels(p, float2(c - radius - 4.0 * u, h), float2(3.0, 2.0))
                    || inPixels(p, float2(c + radius + 4.0 * u, h), float2(3.0, 2.0)))
                    return float4(_FoamColor.rgb, 1.0);
                return 0.0;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // 1. Get the dynamic pixel scale (minimum 1 to prevent division by zero)
                float2 pixelScale = max(_PixelScale.xy, float2(1.0, 1.0));

                // 2. Snap the UV coordinates to the pixel grid
                float2 snappedUV = floor(IN.texcoord * pixelScale) / pixelScale;

                // Convert snapped UV to raw pixel coordinates (0 to width/height in pixels)
                float2 pixelCoords = snappedUV * pixelScale;

                // 3. Pixel Art Time Snapping (FPS)
                float snappedTime = floor(_Time.y * _FPS) / _FPS;

                // 4. Calculate wavy surface height mathematically in pixel coordinates
                // We divide by _WaveFrequency (wavelength in pixels) and scale by 2pi
                float waveFrequencyRad = (2.0 * 3.14159265) / max(_WaveFrequency, 1.0);
                float wave = sin(pixelCoords.x * waveFrequencyRad + snappedTime * _WaveSpeed) * _WaveAmplitude;
                
                // Base height of the acid level in pixel units
                float baseAcidHeight = _AcidLevel * pixelScale.y;
                // Temas tepkisi: çukur + yayılan dalga. Tepe payı dalga tepesini quad içinde tutar (çukur kırpılmaz).
                float headroom = max(pixelScale.y * (1.0 - _AcidLevel) - _WaveAmplitude - 1.0, 0.0);
                float impactOffset = AcidCrater(pixelCoords.x) + AcidRipple(pixelCoords.x) + AcidAttractBulge(pixelCoords.x)
                                   + AcidSinkOffset(pixelCoords.x);
                float surfaceHeight = baseAcidHeight + wave + min(impactOffset, headroom);

                // 5. Sample the sprite texture
                fixed4 spriteCol = SampleSpriteTexture(snappedUV);

                // Discard pixels that are transparent in the original sprite OR above the wave height.
                float4 pop = popBubble(IN.texcoord * pixelScale, pixelScale.x, baseAcidHeight, waveFrequencyRad,
                                       snappedTime * _WaveSpeed);
                if (spriteCol.a < 0.05 || (pixelCoords.y > surfaceHeight && pop.a <= 0.0))
                {
                    discard;
                }

                // Default color is the acid body
                fixed4 finalColor = _AcidColor;

                // 6. Foam (Surface line in pixel coordinates)
                float foamLimit = surfaceHeight - _FoamThickness - AcidSinkFoam(pixelCoords.x);
                
                float flash = AcidFlash(pixelCoords);

                if (pixelCoords.y > foamLimit)
                {
                    finalColor = lerp(_FoamColor, _FlashColor, flash);
                }
                else
                {
                    // 7. Bubbles (calculated in pixel coordinates)
                    // Offset Y coordinate over time by bubble speed in pixels per second
                    float2 bubbleCoords = pixelCoords;
                    bubbleCoords.y -= snappedTime * _BubbleSpeed;
                    
                    // Divide by _BubbleDensity (which defines bubble grid cell size in pixels)
                    float2 bubbleGridUV = bubbleCoords / max(_BubbleDensity, 1.0);
                    
                    float2 bubbleCell = floor(bubbleGridUV);
                    float h = hash(bubbleCell);
                    
                    // Temas çevresinde kaynama: eşik düşer, daha çok kabarcık
                    float boil = max(AcidBoil(pixelCoords), AcidSinkBoil(pixelCoords.x, surfaceHeight - pixelCoords.y));
                    if (h > lerp(_BubbleThreshold, _BoilThreshold, boil))
                    {
                        // Draw a pixelated circle inside the bubble grid cell
                        float2 cellFrac = frac(bubbleGridUV);
                        float distToCenter = length(cellFrac - float2(0.5, 0.5));
                        
                        if (distToCenter < 0.3)
                        {
                            finalColor = _BubbleColor;
                        }
                    }

                    // Temas parlaması yüzeyin hemen altına da taşar
                    finalColor = lerp(finalColor, _FlashColor, flash * 0.6);
                }

                if (pop.a > 0.0) finalColor = fixed4(pop.rgb, 1.0);

                // Combine with Sprite Renderer's Vertex Tint / Color
                finalColor.rgb *= IN.color.rgb;
                // Premultiply alpha (Standard for Unity Sprites)
                finalColor.rgb *= spriteCol.a;
                finalColor.a = spriteCol.a * IN.color.a;

                return finalColor;
            }
        ENDCG
        }
    }
}
