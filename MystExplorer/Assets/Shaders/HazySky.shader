// Warm haze at the horizon, soft drifting clouds above, and a glow around the sun.
Shader "Explorer/Hazy Sky"
{
    Properties
    {
        _Horizon ("Horizon (same as fog)", Color) = (.7,.6,.53,1)
        _Zenith ("Zenith", Color) = (.5,.5,.52,1)
        _Cloud ("Cloud light", Color) = (.85,.76,.68,1)
        _Glow ("Sun glow", Color) = (1,.8,.55,1)
        _Stars ("Stars and moon", Range(0,1)) = 0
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
            float4 _Horizon, _Zenith, _Cloud, _Glow; float _Stars;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            // One star at most per cell of a grid laid on the faces of a cube.
            float stars(float3 d)
            {
                float3 a = abs(d); float m = max(a.x, max(a.y, a.z));
                float2 q = (m == a.x ? d.yz : m == a.y ? d.xz + 7 : d.xy + 13) / m * 70, cell = floor(q);
                float3 r = frac(sin(float3(dot(cell, float2(127.1, 311.7)), dot(cell, float2(269.5, 183.3)), dot(cell, float2(419.2, 371.9)))) * 43758.5453);
                float size = .05 + .09 * r.z * r.z;
                return step(.86, frac(r.x * 7.3 + r.y * 3.1)) * smoothstep(size, 0, length(frac(q) - .2 - .6 * r.xy)) * (.4 + .6 * r.z);
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float3 c = lerp(_Horizon.rgb, _Zenith.rgb, smoothstep(.05, .7, up));
                float2 p = d.xz / (up + .18) * 1.3 + _Time.y * .004;
                float cloud = smoothstep(.38, .75, fbm(p + fbm(p * .7) * .8));
                float s = saturate(dot(d, _WorldSpaceLightPos0.xyz));
                if (_Stars > 0) c += _Stars * (stars(d) * smoothstep(.05, .4, up) + float3(.75, .8, .9) * smoothstep(.99955, .9997, s) * step(.02, d.y));
                c = lerp(c, _Cloud.rgb, cloud * .7 * smoothstep(.04, .3, up));
                c += _Glow.rgb * (pow(s, 6) * .12 + pow(s, 60) * .3);
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
