// The sea of fire: currents, swell, veins and crests over the painted lava, per art pixel (2026-12-25).
Shader "Woods/HellLava"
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
                // broad currents that drift, a swell that grows with the volcano, pulsing hot veins and crests of light
                float2 q = px * 0.028 + float2(t * 0.16, t * 0.09); float n = vnoise(q + vnoise(q * 1.7 - t * 0.12) * 1.6), n2 = vnoise(px * 0.075 - float2(t * 0.35, t * 0.2));
                float swell = sin(px.x * 0.05 + px.y * 0.085 - t * 1.3 + n * 4.0) * (0.35 + _HellSwell);
                rgb *= 0.86 + 0.2 * n + 0.14 * swell;
                float vein = abs(n - 0.5) * 2.0 + n2 * 0.18; float beat = 0.75 + 0.25 * sin(_Time.y * 1.6 + n2 * 6.0);
                if (vein < 0.09) rgb = lerp(rgb, float3(1.0, 0.78, 0.32), 0.65 * beat); else if (vein < 0.17) rgb = lerp(rgb, float3(1.0, 0.45, 0.1), 0.5 * beat);
                if (n > 0.74) rgb = lerp(rgb, float3(0.32, 0.08, 0.1), 0.38);                                  // rafts of crust
                float crest = frac((px.y * 0.6 + px.x * 0.22 + n * 26.0 - t * 9.0) / 46.0);
                if (crest < 0.035 && n2 > 0.36) rgb = lerp(rgb, float3(1.0, 0.9, 0.55), 0.35 + 0.45 * _HellSwell);
                float h = hash(floor(px / 4.0) + floor(_Time.y * 0.7)); if (h > 0.9965) rgb = float3(1.0, 0.95, 0.7);
                c.rgb = saturate(rgb) * c.a; return c;
            }
            ENDCG
        }
    }
}
