// Ash, frost and blood gather on the upper edges of the buildings of Hell (_HellCover).
Shader "Woods/HellRoof"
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
                // what has fallen lies on every edge that looks up: the first opaque pixels under the sky
                if (c.a > 0.5)
                {
                    float2 up = float2(0, _MainTex_TexelSize.y); float a1 = SampleSpriteTexture(i.texcoord + up * 2.0).a, a2 = SampleSpriteTexture(i.texcoord + up * 5.0).a; float r = hash(float2(px.x, 3.0));
                    float ash = _HellCover.x, ice = _HellCover.y; float3 k = ice > ash ? float3(0.8, 0.92, 1.0) : float3(0.7, 0.66, 0.67); float q = max(ash, ice);
                    if (q > 0.12 && ((a1 < 0.1 && r < q * 1.6) || (q > 0.45 && a2 < 0.1 && r < q))) rgb = lerp(rgb, k * (a1 < 0.1 ? 1.0 : 0.84), 0.85);
                    if (_HellCover.z > 0.15 && a2 < 0.1 && r < _HellCover.z) rgb = lerp(rgb, float3(0.5, 0.05, 0.1), 0.5);
                }
                c.rgb = saturate(rgb) * c.a; return c;
            }
            ENDCG
        }
    }
}
