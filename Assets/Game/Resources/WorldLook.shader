// The look of the world (v2.0): 0 bright parts, 1 blur, 2 final (season colours on the greens, glow, contrast, vignette, event tint)
Shader "WoodsGame/WorldLook"
{
    Properties { _MainTex ("", 2D) = "white" {} _BloomTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _BloomTex; float4 _MainTex_TexelSize; float4 _Season, _Dir, _Event; float _Glow;
    float luma(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }
    float4 bright(v2f_img i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb; float m = max(c.r, max(c.g, c.b));
        return float4(c * smoothstep(0.86, 1.0, m), 1);
    }
    float4 blur(v2f_img i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb * 0.36;
        c += (tex2D(_MainTex, i.uv + _Dir.xy).rgb + tex2D(_MainTex, i.uv - _Dir.xy).rgb) * 0.22;
        c += (tex2D(_MainTex, i.uv + _Dir.xy * 2.2).rgb + tex2D(_MainTex, i.uv - _Dir.xy * 2.2).rgb) * 0.10;
        return float4(c, 1);
    }
    float4 final(v2f_img i) : SV_Target
    {
        float2 uvB = i.uv;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) uvB.y = 1 - uvB.y;
        #endif
        float3 c = tex2D(_MainTex, i.uv).rgb;
        float l = luma(c);
        // the plants: pixels where green rules over red and blue
        float g = saturate((c.g - max(c.r * 0.96, c.b * 1.04)) * 9.0);
        float3 spring = c * float3(1.04, 1.07, 0.98);
        float3 summer = c * float3(1.09, 1.03, 0.86);
        float3 autumn = float3(c.g * 1.12, c.g * 0.66 + c.r * 0.08, c.b * 0.55);
        float3 winter = lerp(float3(l, l, l) * float3(1.12, 1.2, 1.32) + 0.10, c, 0.16);
        float3 green = spring * _Season.x + summer * _Season.y + autumn * _Season.z + winter * _Season.w;
        float any = saturate(dot(_Season, 1));
        green += c * (1 - any);
        c = lerp(c, green, g);
        c *= 1 + _Season.w * float3(-0.05, -0.01, 0.06) + _Season.z * float3(0.04, 0.0, -0.05) + _Season.y * float3(0.03, 0.02, -0.02);
        c += tex2D(_BloomTex, uvB).rgb * _Glow;
        c = lerp(c, c * c * (3 - 2 * c), 0.18);                                   // a touch of contrast
        float3 grey = luma(c); c = lerp(grey, c, 1.08);
        c = lerp(c, c * _Event.rgb, _Event.a);
        float2 d = i.uv - 0.5; c *= 1 - dot(d, d) * 0.34;
        return float4(saturate(c), 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment bright
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment blur
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment final
            ENDCG }
    }
    Fallback Off
}
