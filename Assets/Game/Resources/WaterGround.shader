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
            float4 _WaterMaskOrigin;    // world y of the lowest row of the mask (the south lies below zero)
            float4 _SeaState;           // swell 0..1, wind x, foam 0..1, storm 0..1 (set by SeaLife)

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
                    float4 mk = tex2D(_WaterMask, ((px + 0.5) / 16.0 - _WaterMaskOrigin.xy) / _WaterMaskSize.xy); float m = mk.a, deep = mk.r;   // deep: 0 at the shore, 1 eight cells out; mk.g: open sea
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
                        // the open sea: darker with depth, long swells that march to the coast, white caps with the wind
                        if (mk.g > 0.5)
                        {
                            float sw = _SeaState.x, st = _SeaState.w; rgb = lerp(rgb * float3(1.06, 1.12, 1.08), rgb * float3(0.7, 0.78, 0.9), deep); rgb = lerp(rgb, rgb * float3(0.72, 0.8, 0.86), st * 0.6);
                            float wob = sin(px.x * 0.031 + t * 0.35) * 9.0 + sin(px.x * 0.011 - t * 0.2) * 17.0 + sin(px.y * 0.043 - t * 0.3) * 11.0 + sin((px.x - px.y) * 0.09 + t * 0.5) * 4.0 + floor(hash(floor(px / float2(7.0, 3.0))) * 3.0); float big = frac((deep * 128.0 * (deep < 0.98 ? 1.0 : 0.0) + (deep < 0.98 ? 0.0 : px.y * 0.8 + px.x * 0.35) + wob + t * (7.0 + 9.0 * sw)) / (74.0 - 22.0 * sw));
                            float len = hash(floor(float2(px.x / 23.0 + wob * 0.05, px.y / 90.0))); float thick = (0.02 + 0.045 * sw) * (deep < 0.98 ? 1.3 : 1.0);
                            if (big < thick && len > 0.3 - 0.2 * sw) rgb = lerp(rgb, float3(0.86, 0.95, 1.0), 0.4 + 0.45 * sw); else if (big < thick * 2.6 && len > 0.3 - 0.2 * sw) rgb = lerp(rgb, rgb * 1.22 + 0.03, 0.7); else if (big > 1.0 - thick * 3.0) rgb *= 0.86;
                            float cur = sin((px.x * 0.5 + px.y) * 0.045 + sin(px.x * 0.02 + t * 0.1) * 5.0 - t * 0.5); if (cur > 0.93) rgb = lerp(rgb, rgb * 1.16, 0.6);      // currents
                            float cap = hash(floor(px / float2(5.0, 2.0)) + floor(t * 1.5)); if (cap > 0.997 - 0.02 * sw * sw) rgb = lerp(rgb, 1.0, 0.7);
                        }
                        // foam lapping the shore: the smooth mask drops below 1 near land; with swell it climbs further
                        if (m < 0.85 || (mk.g > 0.5 && deep < 0.16 + 0.12 * _SeaState.x))
                        {
                            float edge = m < 0.85 ? m * 20.0 : 17.0 + deep * 40.0; float f = sin(edge - t * 2.6 + hash(floor(px / 3.0)) * 1.2);
                            if (f > 0.5 - 0.35 * _SeaState.z) rgb = lerp(rgb, float3(0.86, 0.95, 0.98), 0.45 + 0.3 * _SeaState.z);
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
