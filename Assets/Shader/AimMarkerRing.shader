// Assisted nişan hedef işareti, "Damga" (docs/otomatik-nisan-plani.md §4a): ink konturlu, kalın kesikli halka.
// Boyutlar dünya birimi; dörtgen _HalfSize'ın iki katı kenarlı olmalı. Dönüş _Angle ile dışarıdan verilir.
Shader "RockTheGame/AimMarkerRing"
{
    Properties
    {
        _Color ("Dash color", Color) = (0.137, 0.263, 0.784, 1)
        _Ink ("Outline color", Color) = (0.078, 0.047, 0.11, 1)
        _HalfSize ("Quad half size", Float) = 3
        _Radius ("Radius", Float) = 1.9
        _Width ("Dash width", Float) = 0.13
        _Outline ("Outline width", Float) = 0.05
        _Dashes ("Dash count", Float) = 16
        _Duty ("Dash duty", Range(0, 1)) = 0.65
        _Angle ("Rotation (rad)", Float) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _Ink;
                float _HalfSize, _Radius, _Width, _Outline, _Dashes, _Duty, _Angle, _Alpha;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 local : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.local = (input.uv - 0.5) * 2.0 * _HalfSize;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float r = length(input.local);
                float period = 6.28318530718 / max(_Dashes, 1.0);
                float a = atan2(input.local.y, input.local.x) + _Angle;
                // Kesiğin merkezinden açısal uzaklık, yay uzunluğuna çevrilir (kenar yumuşatma ve kontur için).
                float along = (abs(frac(a / period) - 0.5) - _Duty * 0.5) * period * r;
                float across = abs(r - _Radius) - _Width * 0.5;
                float d = max(across, along);
                float aa = max(fwidth(r), 1e-4);
                float fill = 1.0 - smoothstep(-aa * 0.5, aa * 0.5, d);
                float outline = 1.0 - smoothstep(-aa * 0.5, aa * 0.5, d - _Outline);
                half3 color = lerp(_Ink.rgb, _Color.rgb, fill);
                return half4(color, outline * _Alpha);
            }
            ENDHLSL
        }
    }
}
