// The title picture, alive (2026-12-26): the picture itself is pushed about where two maps say so. _MoveA: r cape, g the eclipse's
// fire, b waterfall. _MoveB: r clouds of the sky, g mist, b branches, banner and grass. Everything is counted in pixels of the picture.
Shader "Eryndor/TitleLife"
{
    Properties { [PerRendererData] _MainTex ("Picture", 2D) = "white" {} _MoveA ("Move A", 2D) = "black" {} _MoveB ("Move B", 2D) = "black" {} _T ("Time", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _MoveA, _MoveB; float _T;
            static const float2 S = float2(1672, 941);
            struct A { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            V vert (A v) { V o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            float grid (float v) { return floor(v / 3 + 0.5) * 3; }              // moves by whole pixels of the drawing
            fixed3 pic (float2 p) { return tex2Dlod(_MainTex, float4(p.x / S.x, 1 - p.y / S.y, 0, 0)).rgb; }
            fixed4 frag (V i) : SV_Target
            {
                float2 p = float2(i.uv.x, 1 - i.uv.y) * S, q = p;
                float3 a = tex2D(_MoveA, i.uv).rgb, b = tex2D(_MoveB, i.uv).rgb;
                float t = _T, s = clamp(864 - p.x, 0, 200);
                q.x -= grid(a.r * 3.5 * sin(t * 3 - s * 0.045));
                q.y -= grid(a.r * 8 * sin(t * 3.6 - s * 0.05 + 0.6));
                float2 d = p - float2(1316, 272); float r = length(d) + 0.001, th = atan2(d.y, d.x);
                q -= d / r * a.g * (8 * sin(th * 7 + t * 1.7) + 6 * sin(th * 12 - t * 2.6) + 5 * sin(th * 23 + t * 3.7));
                q.x -= b.b * 3.2 * sin(t * 1.5 + p.x * 0.021 + p.y * 0.013);
                // what flows: two copies of the same travel, half a turn apart, each one hidden while it jumps back
                float2 f = float2(b.r * 22 - b.g * 26, a.b * 46);
                float k = a.b > 0.02 ? 1.1 : 0.07, p0 = frac(t * k), p1 = frac(t * k + 0.5), w = abs(p0 * 2 - 1);
                return fixed4(lerp(pic(q - f * (p0 - 0.5)), pic(q - f * (p1 - 0.5)), w) * i.color.rgb, i.color.a);
            }
            ENDCG
        }
    }
}
