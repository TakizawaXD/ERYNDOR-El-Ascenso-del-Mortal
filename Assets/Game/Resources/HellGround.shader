// The ground of Hell: its cracks breathe and the weather lies on it (_HellCover, set by HellDimension.Weather).
Shader "Woods/HellGround"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnitySprites.cginc"
            float4 _MainTex_TexelSize;
            float4 _HellCover;          // ash, frost, blood, glow of the cracks
            float _HellSwell, _HellWind;

            struct v2w { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 texcoord : TEXCOORD0; float2 world : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            v2w vert (appdata_t IN)
            {
                v2w o; UNITY_SETUP_INSTANCE_ID(IN); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 p = UnityFlipSprite(IN.vertex, _Flip); o.vertex = UnityObjectToClipPos(p); o.texcoord = IN.texcoord; o.color = IN.color * _Color * _RendererColor; o.world = mul(unity_ObjectToWorld, p).xy; return o;
            }
            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise (float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), f.x), f.y); }

            fixed4 frag (v2w i) : SV_Target
            {
                fixed4 c = SampleSpriteTexture(i.texcoord) * i.color; float3 rgb = c.rgb;
                float2 px = floor(i.world * 16.0); float t = floor(_Time.y * 8.0) / 8.0;
                // the cracks painted in the ground (hot pixels) breathe; ash, frost and blood lie in patches that grow from the noise
                float hot = c.r - max(c.g * 0.9, c.b); float n = vnoise(px * 0.045) * 0.62 + vnoise(px * 0.16) * 0.28 + hash(px) * 0.1;
                if (c.r > 0.62 && hot > 0.16) { float beat = 0.5 + 0.5 * sin(_Time.y * 1.9 + vnoise(px * 0.02) * 12.0); rgb *= 0.82 + (0.3 + 0.45 * _HellCover.w) * beat; }
                else
                {
                    float lum = dot(rgb, float3(0.3, 0.55, 0.15)); float a = _HellCover.x * 1.15 - (1.0 - n), f = _HellCover.y * 1.1 - n, b = _HellCover.z * 0.62 - (1.0 - vnoise(px * 0.07 + 31.0));
                    if (b > 0.0) rgb = lerp(rgb, float3(0.42, 0.04, 0.09) * (0.7 + lum), b > 0.05 ? 0.62 : 0.35);
                    if (a > 0.0) rgb = lerp(rgb, float3(0.56, 0.52, 0.54) * (0.62 + lum * 0.9) + (hash(px * 1.7) > 0.93 ? 0.09 : 0.0), a > 0.16 ? 0.82 : a > 0.07 ? 0.6 : 0.34);
                    if (f > 0.0) { rgb = lerp(rgb, float3(0.68, 0.84, 0.96) * (0.66 + lum * 0.8), f > 0.12 ? 0.7 : 0.4); float g = hash(floor(px / 2.0)); if (g > 0.985 && frac(_Time.y * 0.4 + g * 40.0) < 0.12) rgb = 1.0; }
                    float w = _HellCover.w; if (w > 0.02) { float v = abs(vnoise(px * 0.05 + 7.0) - 0.5) + abs(vnoise(px * 0.21 + 3.0) - 0.5) * 0.14; if (v < 0.02 * w) rgb = lerp(rgb, float3(1.0, 0.42, 0.12), (0.55 + 0.35 * sin(_Time.y * 2.2 + px.x * 0.05)) * w); }
                }
                c.rgb = saturate(rgb) * c.a; return c;
            }
            ENDCG
        }
    }
}
