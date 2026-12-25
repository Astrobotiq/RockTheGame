Shader "UI/CircularRotationRing"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _RampTex ("Ramp Texture (1D)", 2D) = "white" {}
        _Center ("Center (UV)", Vector) = (0.5, 0.5, 0, 0)
        _InnerRadius ("Inner Radius", Range(0, 1)) = 0.0
        _OuterRadius ("Outer Radius", Range(0, 1)) = 0.5
        _RingCount ("Ring Count", Float) = 10.0
        _OuterFadeStart ("Outer Fade Start (0-1)", Range(0, 1)) = 1.0
        _OuterFadePower ("Outer Fade Power", Range(0.1, 5)) = 1.0
        
        _Progress ("Progress (0-1)", Range(0, 1)) = 0.0
        _MinAlpha ("Minimum Alpha (Uncompleted)", Range(0, 1)) = 0.2
        _Clockwise ("Clockwise (1 = Yes, 0 = No)", Float) = 1.0

        _BurstSize ("Tam tur vuruşu: çizgi boyu çarpanı", Float) = 1
        _BurstTime ("Tam tur vuruşu süresi (sn)", Float) = 0.6
        _BurstCenterColor ("Vuruş orta çizgi", Color) = (0.9882, 0.6824, 0.0157, 1)
        _BurstColor ("Vuruş yan çizgiler", Color) = (1, 0.9725, 0.902, 1)
        _BurstInk ("Vuruş konturu", Color) = (0.1137, 0.102, 0.1412, 1)
        [HideInInspector] _Burst ("Burst age (script; < 0 = yok)", Float) = -1

        // UI Stencil Support
        _K ("Halo Link Stickiness (world; iki halka materyalinde aynı)", Float) = 0.6
        _Pad ("Halo Link Quad Pad", Float) = 1.3
        _TintMix ("Halo Link Tint Mix", Range(0, 1)) = 0.5

        _RoomClipRect ("Room Clip Rect (world minX,minY,maxX,maxY)", Vector) = (-100000,-100000,100000,100000)
        _RoomClipSoftness ("Room Clip Softness (world)", Float) = 0.25

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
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

        // UI Stencil Support
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "RoomClip.cginc"
            #include "HaloLink.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 worldPos : TEXCOORD1;
            };

            sampler2D _MainTex;
            sampler2D _RampTex;
            float4 _RampTex_ST;
            
            float2 _Center;
            float _InnerRadius;
            float _OuterRadius;
            float _RingCount;
            float _OuterFadeStart;
            float _OuterFadePower;

            float _Progress;
            float _MinAlpha;
            float _Clockwise;

            float _Burst, _BurstTime, _BurstSize;
            fixed4 _BurstCenterColor, _BurstColor, _BurstInk;

            // Tam turda dikişten (uv açısı 0 = halkanın başlangıcı) yelpaze gibi çıkan 5 çizgi.
            // Ölçüler 10 birim yarıçaplı halkaya göredir. rgb alfa ile çarpılmış döner.
            float4 Burst(float2 uv)
            {
                float4 acc = 0;
                if (_Burst < 0) return acc;

                float2 p = uv * 20.0;
                float aa = max(fwidth(length(p)), 1e-4);
                float b = saturate(_Burst / max(_BurstTime, 0.01));
                float outward = 1.0 - pow(1.0 - b, 3.0);
                float r0 = lerp(0.6, 8.5, outward);
                float r1 = max(r0, min(9.6, r0 + 3.2 * _BurstSize * (1.0 - b)));

                for (int i = -2; i <= 2; i++)
                {
                    float a = i * 0.6 * outward;
                    float2 along = float2(cos(a), sin(a));
                    float d = length(p - along * clamp(dot(p, along), r0, r1));
                    float width = (i == 0 ? 0.34 : 0.2) * (1.0 - 0.6 * b);
                    float ink = saturate(((width + 0.13) * 0.5 - d) / aa + 0.5);
                    float fill = saturate((width * 0.5 - d) / aa + 0.5);
                    float3 colour = lerp(_BurstInk.rgb, i == 0 ? _BurstCenterColor.rgb : _BurstColor.rgb,
                                         fill / max(ink, 1e-4));
                    acc = float4(colour * ink, ink) + acc * (1.0 - ink);
                }
                return acc;
            }

            // Vuruşu halka pikselinin üstüne koyar; halkanın çizmediği yerde de görünür.
            fixed4 Compose(fixed4 ring, float4 burst, v2f IN)
            {
                float alpha = burst.a + ring.a * (1.0 - burst.a);
                fixed4 color = fixed4((burst.rgb + ring.rgb * ring.a * (1.0 - burst.a)) / max(alpha, 1e-4), alpha);
                color *= IN.color;
                color.a *= RoomClipMask(IN.worldPos);
                return color;
            }

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color;
                float4 world = mul(unity_ObjectToWorld, IN.vertex);
                HaloPad(world.xy, OUT.texcoord, _Center);
                OUT.vertex = HaloLinked() ? mul(UNITY_MATRIX_VP, world) : UnityObjectToClipPos(IN.vertex);
                OUT.worldPos = world.xy;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // UV merkezine olan mesafeyi hesapla
                float2 uv = IN.texcoord - _Center;
                float dist = length(uv);

                float normalizedRadius;
                float3 linkTint = 0;
                float linkTintWeight = 0;
                float4 burst = Burst(uv);

                if (HaloLinked())
                {
                    // Komşularla birleşik alan: yarıçap dünya biriminde ve işaretli
                    normalizedRadius = HaloLinkedRadius(IN.worldPos, linkTint, linkTintWeight);
                    if (normalizedRadius > 1.0 || (_InnerRadius > 0.0 && normalizedRadius < 0.0))
                    {
                        return Compose(0, burst, IN);
                    }
                }
                else
                {
                    // Belirlenen halka yarıçap aralığının dışındaysa görünmez yap
                    if (dist < _InnerRadius || dist > _OuterRadius)
                    {
                        return Compose(0, burst, IN);
                    }

                    // Mesafeyi halka alanının içinde 0 ile 1 arasına normalize et
                    normalizedRadius = (dist - _InnerRadius) / (_OuterRadius - _InnerRadius);
                }

                // Keskin halka geçişleri sağlamak için mesafeyi adımlara (basamaklara) böl
                float index = floor(normalizedRadius * _RingCount);
                
                // Taşmaları önlemek için index değerini sınırla
                index = clamp(index, 0.0, _RingCount - 1.0);
                
                // Ramp dokusunun ilgili pikselinin tam ortasını (center) okumak için U koordinatını hesapla
                float sampleU = (index + 0.5) / _RingCount;

                // Ramp dokusunu örnekle
                fixed4 color = tex2D(_RampTex, float2(sampleU, 0.5));
                color.rgb = lerp(color.rgb, linkTint, linkTintWeight * _TintMix);

                // En dışa doğru şeffaflığı azalt (Fade out)
                float fade = 1.0;
                if (normalizedRadius > _OuterFadeStart)
                {
                    float t = (normalizedRadius - _OuterFadeStart) / (1.0 - _OuterFadeStart + 0.0001);
                    fade = pow(1.0 - saturate(t), _OuterFadePower);
                }
                color.a *= fade;

                // Angle-based progress and alpha calculation
                // Calculate the angular position in UV space (atan2 returns -pi to pi)
                float angle = atan2(uv.y, uv.x);
                
                // Flip the direction if clockwise
                if (_Clockwise > 0.5)
                {
                    angle = -angle;
                }
                
                // Convert from [-pi, pi] to [0, 2*pi]
                if (angle < 0.0)
                {
                    angle += 2.0 * 3.14159265;
                }
                
                // Normalize to [0, 1]
                float pixelProgress = angle / (2.0 * 3.14159265);
                
                // Determine alpha multiplier
                float progressAlpha = 1.0;
                if (pixelProgress > _Progress)
                {
                    // Uncompleted part: fade from _MinAlpha to 1.0 as _Progress approaches 1.0
                    progressAlpha = lerp(_MinAlpha, 1.0, _Progress);
                }
                
                color.a *= progressAlpha;

                if (_Burst >= 0) return Compose(color, burst, IN);

                // UI/Sprite rengi ve şeffaflığıyla (vertex color) çarp
                color *= IN.color;
                color.a *= RoomClipMask(IN.worldPos);

                return color;
            }
            ENDCG
        }
    }
}
