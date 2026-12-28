// The air that trembles in the hot regions of Hell: a pane before the camera that shifts what is behind it, whole art pixels at a time.
Shader "Woods/HellHaze"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+200" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off ZTest Always Blend Off
        GrabPass { "_HellGrab" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _HellGrab; float _HellHaze;
            struct v2f { float4 pos : SV_POSITION; float4 grab : TEXCOORD0; float2 world : TEXCOORD1; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.grab = ComputeGrabScreenPos(o.pos); o.world = mul(unity_ObjectToWorld, v.vertex).xy; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.grab.xy / i.grab.w; float2 w = i.world; float y = floor(w.y * 16.0) / 16.0; float a = sin(y * 3.1 + _Time.y * 3.4) + 0.6 * sin(y * 7.3 - _Time.y * 4.6 + w.x * 0.4);
                float unit = abs(ddx(uv.x)) / max(1e-6, abs(ddx(w.x))); uv.x += floor(a * _HellHaze * 1.7 + 0.5) / 16.0 * unit; return fixed4(tex2D(_HellGrab, saturate(uv)).rgb, 1);
            }
            ENDCG
        }
    }
}
