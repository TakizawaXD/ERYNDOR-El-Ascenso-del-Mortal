// Living water for the painted ground (2026-12-05). The ground chunks and town tilemaps use this instead of the default
// sprite shader. Where the terrain says "water" (global _WaterMask: one texel per map cell, set by WaterFx from
// WorldInfo.terrainRows) and the painted pixel really is blue, the water moves: a slow swell, crests of light that
// travel across it, glints that blink on and off and foam that laps against the shore. Everything is computed per art
// pixel (16 per unit) and stepped in time, so it stays pixel art. Without a mask (_WaterOn = 0) it is a plain sprite.
Shader "Woods/WaterGround"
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

            sampler2D _WaterMask;
            float4 _WaterMaskSize;      // cells (w, h)
            float _WaterOn;

            struct v2w
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2w vert (appdata_t IN)
            {
                v2w o;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 p = UnityFlipSprite(IN.vertex, _Flip);
                o.vertex = UnityObjectToClipPos(p);
                o.texcoord = IN.texcoord;
                o.color = IN.color * _Color * _RendererColor;
                o.world = mul(unity_ObjectToWorld, p).xy;
                return o;
            }

            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            fixed4 frag (v2w i) : SV_Target
            {
                fixed4 c = SampleSpriteTexture(i.texcoord) * i.color;
                float3 rgb = c.rgb;
                if (_WaterOn > 0.5 && c.a > 0.5)
                {
                    float2 px = floor(i.world * 16.0);                              // the art pixel
                    float m = tex2D(_WaterMask, (px + 0.5) / 16.0 / _WaterMaskSize.xy).a;
                    float blue = rgb.b - max(rgb.r, rgb.g * 0.85);                  // painted water is blue; banks, docks, boats are not
                    if (m > 0.5 && blue > 0.02)
                    {
                        float t = floor(_Time.y * 6.0) / 6.0;                       // stepped time: moves in pixel-art frames
                        // slow swell
                        rgb *= 0.93 + 0.07 * sin(px.x * 0.045 + px.y * 0.06 + t * 0.8);
                        // crests and troughs travelling across
                        float w = sin(px.x * 0.21 + px.y * 0.07 + t * 2.0)
                                + 0.8 * sin(px.y * 0.33 - px.x * 0.05 - t * 1.4)
                                + 0.6 * sin((px.x + px.y) * 0.11 + t * 0.9);
                        if (w > 1.8) rgb = lerp(rgb, rgb * 1.3 + float3(0.06, 0.1, 0.12), 0.8);
                        else if (w < -1.9) rgb *= 0.86;
                        // glints that blink on and off
                        float h = hash(floor(px / 5.0));
                        float ph = frac(_Time.y * 0.3 + h * 7.0);
                        if (h > 0.88 && ph < 0.1 && hash(px) > 0.65) rgb = lerp(rgb, float3(0.88, 0.96, 1.0), 0.75);
                        // foam lapping the shore: the smooth mask drops below 1 near land
                        if (m < 0.85)
                        {
                            float f = sin(m * 20.0 - t * 2.6 + hash(floor(px / 3.0)) * 1.2);
                            if (f > 0.5) rgb = lerp(rgb, float3(0.82, 0.92, 0.96), 0.45);
                        }
                    }
                }
                c.rgb = rgb * c.a;
                return c;
            }
            ENDCG
        }
    }
}
