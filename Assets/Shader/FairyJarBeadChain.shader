Shader "RockTheGame/FairyJarBeadChain"
{
    // Z2 boncuk zincir (FJV2), FairyJarChain'in LineRenderer'ı üstünde. İnce mürekkep ip + eşit aralıklı kırmızı → sarı → mavi
    // boncuklar, her birinde ince mürekkep kontur. LineRenderer textureMode = Tile olmalı: uv.x hat boyunca birim uzunluğu
    // (_UnitsPerU ile), uv.y hattın enine 0..1. Boncuk hattın kendi uzayında çizilir; düz parçalarda daire kalır, döndürülmez.
    // Hat genişliği (LineRenderer width) boncuğun dış çapı kadar olmalı (_LineWidth ile aynı).
    Properties
    {
        _MainTex ("Unused", 2D) = "white" {}
        _InkColor ("Ink", Color) = (0.0784, 0.0471, 0.1098, 1)
        _Bead0 ("Bead 1 (red)", Color) = (0.9882, 0.1176, 0, 1)
        _Bead1 ("Bead 2 (yellow)", Color) = (0.9882, 0.6824, 0.0157, 1)
        _Bead2 ("Bead 3 (blue)", Color) = (0.349, 0.4902, 0.8078, 1)
        _UnitsPerU ("World Units per uv.x", Float) = 1
        _LineWidth ("Line Width (birim, LineRenderer ile aynı)", Float) = 0.2
        _BeadRadius ("Bead Radius (birim)", Float) = 0.076
        _BeadSpacing ("Bead Spacing (birim)", Float) = 0.198
        _BeadStroke ("Bead Outline (birim)", Float) = 0.036
        _RopeWidth ("Rope Width (birim)", Float) = 0.032
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "FairyJarCommon.cginc"

            float4 _InkColor, _Bead0, _Bead1, _Bead2;
            float _UnitsPerU, _LineWidth, _BeadRadius, _BeadSpacing, _BeadStroke, _RopeWidth;

            fj_v2f vert (fj_appdata v)
            {
                fj_v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color;
                return o;
            }

            fixed4 frag (fj_v2f i) : SV_Target
            {
                float s = i.uv.x * _UnitsPerU;
                float across = (i.uv.y - 0.5) * _LineWidth;

                // V köşesindeki yuvarlak birleşim (numCornerVertices > 0) yelpazesinde uv.x sabittir: boncuk orada yayılır.
                // Yelpaze küçük bir mürekkep düğüm olarak çizilir.
                if (fwidth(i.uv.x) < 1e-6) return fixed4(_InkColor.rgb, 1) * _InkColor.a * i.color.a;

                float4 col = 0;
                col = fj_over(col, _InkColor.rgb, _InkColor.a * fj_fill(abs(across) - _RopeWidth * 0.5));

                float idx = floor(s / _BeadSpacing);
                float2 q = float2(s - (idx + 0.5) * _BeadSpacing, across);
                float d = length(q) - _BeadRadius;
                float k = fmod(idx, 3.0);
                float3 bead = k < 0.5 ? _Bead0.rgb : (k < 1.5 ? _Bead1.rgb : _Bead2.rgb);
                col = fj_over(col, bead, fj_fill(d));
                col = fj_over(col, _InkColor.rgb, _InkColor.a * fj_stroke(d, _BeadStroke));
                return col * i.color.a;
            }
        ENDCG
        }
    }
}
