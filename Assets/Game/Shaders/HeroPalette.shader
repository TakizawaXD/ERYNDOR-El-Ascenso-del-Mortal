// Hero customisation (2026-11-30): swaps exact palette colours of a sprite for others, pixel by pixel.
// _Src / _Dst hold up to 48 colour pairs (set per renderer with a MaterialPropertyBlock, or on the preview's material);
// every other pixel (skin, hair, eyes, weapon, outline) is left exactly as drawn. Point-filtered, uncompressed sprites
// keep their exact colours, so the match is exact. Otherwise behaves like Sprites/Default (vertex colour, alpha).
Shader "WoodsGame/HeroPalette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _Src[48];
            float4 _Dst[48];
            float _Count;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);   // full precision: in fixed, mobile GPUs lose the exact colour
                int n = (int)_Count;
                for (int k = 0; k < 48; k++)
                {
                    if (k >= n) break;
                    float3 d = c.rgb - _Src[k].rgb;
                    if (dot(d, d) < 0.00012) { c.rgb = _Dst[k].rgb; break; }   // ~1/255 per channel: tolerant of GPU rounding
                }
                c *= i.color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
