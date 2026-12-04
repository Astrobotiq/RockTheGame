// Yercekimi node'u (G = D + F renkleri). Sartname: docs/ui-research/yercekimi-v4/g-f-arti-d.html, drawNodeFD (ucgen cikinti, daire delik, disk bolge cerceve rengi).
// Disk + yercekimi tarafinda ucgen cikinti; oyuncu gectikce kenara yakin 8 delik acilir; tur bitince disk "tik" yarim tur atar, delikler 0.22 sn acik kalip kapanir.
// UV = node merkezinden dunya birimi. HTML'de y asagi: hesaplar p = (uv.x, -uv.y) uzayinda yapilir; _NotchBase bu uzayda (bilesen -StartAngle yazar).
Shader "RockTheGame/Gravity/Node"
{
    Properties
    {
        [HideInInspector] _Direction ("Yon (+1 asagi, -1 yukari)", Float) = 1
        [HideInInspector] _PrevDirection ("Onceki yon", Float) = 1
        [HideInInspector] _FlipTime ("Cevrilme zamani (_Time.y saati)", Float) = -1000
        [HideInInspector] _Progress ("Tur ilerlemesi 0..1", Float) = 0
        [HideInInspector] _NotchBase ("Baslangic acisi (HTML uzayi, rad)", Float) = 0
        [HideInInspector] _TurnSign ("Tur yonu (+1 saat yonu, -1 ters)", Float) = 1
        [HideInInspector] _HealTime ("Tur tamamlanip cevrilme zamani (_Time.y saati)", Float) = -1000
        _DownFill ("Asagi dolgu (delik)", Color) = (0.8627, 0.9020, 0.9490, 1)
        _UpFill ("Yukari dolgu (delik)", Color) = (0.9647, 0.8627, 0.8275, 1)
        _DownEdge ("Asagi cerceve (disk)", Color) = (0.1882, 0.2039, 0.4275, 1)
        _UpEdge ("Yukari cerceve (disk)", Color) = (0.5412, 0.1647, 0.1333, 1)
        _Ink ("Murekkep", Color) = (0.0784, 0.0471, 0.1098, 1)
        [Toggle] _DiscUseInk ("Disk murekkep rengi", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata_t { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };

            float _Direction, _PrevDirection, _FlipTime, _Progress, _NotchBase, _TurnSign, _HealTime, _DiscUseInk;
            fixed4 _DownFill, _UpFill, _DownEdge, _UpEdge, _Ink;

            static const float PI = 3.14159265;
            static const float R = 1.4;            // 21 px
            static const float CLICK_TIME = 0.22;
            static const float HEAL_HOLD = 0.22, HEAL_FADE = 0.3;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.uv;
                return OUT;
            }

            float easeOutBack(float t)
            {
                float c1 = 1.9, c3 = c1 + 1.0;
                float u = t - 1.0;
                return 1.0 + c3 * u * u * u + c1 * u * u;
            }

            float cover(float sd, float aa) { return saturate(0.5 - sd / aa); }

            // Ucgen SDF'i (iq).
            float sdTriangle(float2 p, float2 a, float2 b, float2 c)
            {
                float2 e0 = b - a, e1 = c - b, e2 = a - c;
                float2 v0 = p - a, v1 = p - b, v2 = p - c;
                float2 pq0 = v0 - e0 * saturate(dot(v0, e0) / dot(e0, e0));
                float2 pq1 = v1 - e1 * saturate(dot(v1, e1) / dot(e1, e1));
                float2 pq2 = v2 - e2 * saturate(dot(v2, e2) / dot(e2, e2));
                float s = sign(e0.x * e2.y - e0.y * e2.x);
                float2 d = min(min(float2(dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                                   float2(dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                               float2(dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
                return -sqrt(d.x) * sign(d.y);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float aa = max(fwidth(IN.uv.y), 1e-4);
                float since = _Time.y - _FlipTime;
                float tc = max(since, 0.0);
                bool flipped = _PrevDirection != _Direction;

                // "Punch": tik aninda hafif sicrama.
                float punch = tc < 0.35 ? 1.0 + 0.14 * exp(-tc * 10.0) * cos(tc * 26.0) : 1.0;
                float2 p = float2(IN.uv.x, -IN.uv.y) / punch;
                float aaS = aa / punch;

                // Cikinti yonu: +1 = asagi (html'de +y). Tik: tur yonunde yarim tur, easeOutBack.
                float dirRot = _Direction > 0 ? PI * 0.5 : -PI * 0.5;
                float prevRot = _PrevDirection > 0 ? PI * 0.5 : -PI * 0.5;
                float rot = dirRot;
                if (flipped && tc < CLICK_TIME)
                    rot = prevRot + _TurnSign * PI * easeOutBack(saturate(tc / CLICK_TIME));

                // Disk rengi: bolgenin cerceve rengi (0.15 sn'de gecis) ya da murekkep.
                float3 edgeA = _PrevDirection > 0 ? _DownEdge.rgb : _UpEdge.rgb;
                float3 edgeB = _Direction > 0 ? _DownEdge.rgb : _UpEdge.rgb;
                float k = saturate(since / 0.15);
                float3 disc = lerp(edgeA, edgeB, 1.0 - pow(1.0 - k, 3.0));
                disc = _DiscUseInk > 0.5 ? _Ink.rgb : disc;
                float3 hole = _Direction > 0 ? _DownFill.rgb : _UpFill.rgb;

                float diskCov = cover(length(p) - R, aaS);

                // Cikinti: yerel eksende ucgen (r-4,-8) (r+9,0) (r-4,8) px, disk ile doner.
                float cs = cos(rot), sn = sin(rot);
                float2 q = float2(p.x * cs + p.y * sn, -p.x * sn + p.y * cs);
                float2 ta = float2(R - 4.0 / 15.0, -8.0 / 15.0), tb = float2(R + 9.0 / 15.0, 0.0), tcn = float2(R - 4.0 / 15.0, 8.0 / 15.0);
                float tab = cover(sdTriangle(q, ta, tb, tcn), aaS);

                float alpha = max(diskCov, tab);
                float3 col = disc;

                // Delikler: oyuncunun gectigi yerde acilir; tur tamamlaninca 0.22 sn acik kalip kapanir.
                float th = _Time.y - _HealTime;
                float heal = th < 0.0 ? 0.0 : (th < HEAL_HOLD ? 1.0 : saturate(1.0 - (th - HEAL_HOLD) / HEAL_FADE));
                float baseA = _NotchBase;
                float hr = R - 5.5 / 15.0;
                float holeMask = 0;
                [unroll] for (int i = 0; i < 8; i++)
                {
                    float o = saturate((_Progress * 8.0 - i - 0.7) / 0.3);
                    o = max(o, heal);
                    if (o <= 0) continue;
                    float na = baseA + _TurnSign * (i + 1) / 8.0 * 2.0 * PI;
                    float2 c = float2(cos(na), sin(na)) * hr;
                    holeMask = max(holeMask, cover(length(p - c) - 0.2 * o, aaS));
                }
                col = lerp(col, hole, holeMask * diskCov);

                return fixed4(col, alpha);
            }
        ENDCG
        }
    }
}
