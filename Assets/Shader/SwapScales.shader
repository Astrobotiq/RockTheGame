// Takas bloğunun pullu kumaşı (Efekt Stüdyosu "takas"). Quad bir çerçeveyi kaplar; _State'te hücre başına
// r = bulunduğu çerçeve (0 A, 1 B), g = bekliyor, b = çerçeve değiştirdiği an, a = pulun gecikmesi (sn). Yeni yerde pul kalkar, eskisinde döner.
Shader "RockTheGame/SwapScales"
{
    Properties
    {
        _Pitch ("Scale Pitch (world)", Float) = 0.25
        _Radius ("Scale Radius (world)", Float) = 0.135
        _Line ("Scale Line (world)", Float) = 0.022
        _FlipTime ("Flip Time (s)", Float) = 0.22
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _State;
            float4 _Grid; // sütun, satır, hücre kenarı
            float4 _ColorA, _ColorB;
            float _Frame, _Now, _Pitch, _Radius, _Line, _FlipTime;

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 local : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(vertex);
                o.local = vertex.xy;
                return o;
            }

            float4 frag(v2f IN) : SV_Target
            {
                float2 cell = floor(IN.local / _Grid.z);
                float4 state = tex2D(_State, (cell + 0.5) / _Grid.xy);
                bool here = abs(state.r - _Frame) < 0.5;
                bool changed = state.b > -50.0;

                // Zaman pul basina tek hucreden okunur (pul ortadan bolunmesin); doluluk hucre hucre kalir.
                // Pulun ilk sutunu, pikselin kendi satiri: yari suprulen pulda kose hucre suprulmemis olabilir.
                float2 first = float2(floor(floor(IN.local.x / _Pitch) * (_Pitch / _Grid.z) + 0.01), cell.y);
                float4 lead = tex2D(_State, (first + 0.5) / _Grid.xy);
                float2 timing = changed && lead.b > -50.0 && abs(lead.r - state.r) < 0.5 ? lead.ba : state.ba;
                float raw = changed ? _Now - timing.x - timing.y : 10.0 * _FlipTime;
                float q = max(raw, 0.0) / _FlipTime;

                float3 own = _Frame < 0.5 ? _ColorA.rgb : _ColorB.rgb;
                float3 other = _Frame < 0.5 ? _ColorB.rgb : _ColorA.rgb;
                float3 color = own;
                float height = 1.0, alpha = 1.0;
                bool underlay = false;

                if (here)
                {
                    if (raw < 0.0) discard; // gecikmede yeni yerinde henuz yok
                    if (q < 1.0)
                    {
                        if (q < 0.6) color = lerp(own, 1.0, 0.75);
                        height = sin(q * UNITY_PI * 0.5);
                    }
                    else
                    {
                        float u = (q - 1.0) / 1.2;
                        if (u > 0.0 && u < 1.0) height = 1.0 - 0.25 * sin(u * UNITY_PI);
                        underlay = state.g < 0.5;
                    }
                    if (state.g > 0.5) alpha = 0.4;
                }
                else
                {
                    if (q >= 1.0) discard;
                    height = abs(cos(q * UNITY_PI));
                    if (q >= 0.5)
                    {
                        color = other;
                        height *= 1.0 - q; // opak kalir, boyu kuculur
                    }
                }

                float2 d = IN.local - (floor(IN.local / _Pitch) + 0.5) * _Pitch;
                d.y *= _Radius / (_Radius * height + 0.012);
                float r = length(d);
                if (r > _Radius)
                {
                    if (!underlay) discard;
                    return float4(color, alpha);
                }

                if (r > _Radius - _Line) color = lerp(color, float3(0.08, 0.05, 0.11), 0.45);
                return float4(color, alpha);
            }
        ENDCG
        }
    }
}
