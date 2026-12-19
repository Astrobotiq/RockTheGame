// GhostScreenPass: sahne (_BlitTexture) ile yalnız ekranı içeren dokuyu karşılaştırır. Aynıysa ekranın önü boş (1).
Shader "Hidden/GhostScreenMask"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Blend Off
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag

            TEXTURE2D(_GhostScreenColor);

            half4 Frag(Varyings input) : SV_Target
            {
                // Maske CRT ızgarasında: piksel merkezi, CRTFilter'ın sahneyi örneklediği noktanın aynısı.
                half3 scene  = SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, input.texcoord).rgb;
                half4 screen = SAMPLE_TEXTURE2D(_GhostScreenColor, sampler_LinearClamp, input.texcoord);
                half3 diff   = abs(scene - screen.rgb);
                half  open   = screen.a > 0.5 && max(diff.r, max(diff.g, diff.b)) < 0.02;
                return half4(open, 0, 0, 1);
            }
            ENDHLSL
        }
    }
}
