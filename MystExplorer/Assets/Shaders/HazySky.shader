// Warm haze at the horizon, soft drifting clouds above, and a glow around the sun.
Shader "Explorer/Hazy Sky"
{
    Properties
    {
        _Horizon ("Horizon (same as fog)", Color) = (.7,.6,.53,1)
        _Zenith ("Zenith", Color) = (.5,.5,.52,1)
        _Cloud ("Cloud light", Color) = (.85,.76,.68,1)
        _Glow ("Sun glow", Color) = (1,.8,.55,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Noise.cginc"
            float4 _Horizon, _Zenith, _Cloud, _Glow;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float3 c = lerp(_Horizon.rgb, _Zenith.rgb, smoothstep(.05, .7, up));
                float2 p = d.xz / (up + .18) * 1.3 + _Time.y * .004;
                float cloud = smoothstep(.38, .75, fbm(p + fbm(p * .7) * .8));
                c = lerp(c, _Cloud.rgb, cloud * .7 * smoothstep(.04, .3, up));
                float s = saturate(dot(d, _WorldSpaceLightPos0.xyz));
                c += _Glow.rgb * (pow(s, 6) * .12 + pow(s, 60) * .3);
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
