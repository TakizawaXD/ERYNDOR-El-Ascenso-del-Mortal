// Warm light glows drawn over the night tint as a SCREEN blend: result = dst + light * (1 - dst).
// Dark ground lights up as before, bright ground is barely touched and nothing burns to white where glows overlap
// (the old additive blend, dst + light, washed torches, braziers and the lantern out in caves and on pale stone).
Shader "Woods/SpriteAdditive"
{
    Properties { _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Lighting Off
        Blend OneMinusDstColor One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            fixed4 frag (v2f i) : SV_Target { fixed4 c = tex2D(_MainTex, i.uv) * i.color; return fixed4(c.rgb * c.a, c.a); }
            ENDCG
        }
    }
}
