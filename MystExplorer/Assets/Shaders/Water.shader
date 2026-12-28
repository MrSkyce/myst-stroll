// Rippled sea: sky-tinted at grazing angles, clearer and foamy where it is shallow.
Shader "Explorer/Water"
{
    Properties
    {
        _Deep ("Deep", Color) = (.10,.12,.12,1)
        _Shallow ("Shallow", Color) = (.25,.26,.22,1)
        _Sky ("Sky reflection", Color) = (.66,.58,.52,1)
        _Foam ("Foam", Color) = (.85,.80,.74,1)
        _Clarity ("Clear depth (m)", Float) = 0.9
        _FoamDepth ("Foam depth (m)", Float) = .14
        _Waves ("Wave strength", Float) = .55
        _Hole ("No water below the island (x0 z0 x1 z1)", Vector) = (-3,-15.5,16,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "Noise.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _Deep, _Shallow, _Sky, _Foam, _LightColor0, _Hole;
            float _Clarity, _FoamDepth, _Waves;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 screen : TEXCOORD1; UNITY_FOG_COORDS(2) };

            v2f vert(appdata_base v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.screen = ComputeScreenPos(o.pos); o.screen.z = -UnityObjectToViewPos(v.vertex).z;
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            float height(float2 p)
            {
                float t = _Time.y;
                return fbm(p * .16 + float2(t * .10, t * .06)) * 1.6 + fbm(p * .7 - float2(t * .22, -t * .15)) * .35;
            }
            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.world.xz; float e = .12;
                if (all(p > _Hole.xy) && all(p < _Hole.zw)) discard; // caves lie lower than the sea there
                float3 view = _WorldSpaceCameraPos - i.world; float dist = length(view); view /= dist;
                float h = height(p), calm = _Waves / (1 + dist * .012);
                float3 n = normalize(float3((h - height(p + float2(e, 0))) / e * calm, 1, (h - height(p + float2(0, e))) / e * calm));
                float scene = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen)));
                // Leaf cards write their full quad to the depth texture: anything in front of the water is not the sea bed.
                float depth = scene < i.screen.z - .02 ? 100 : max(0, scene - i.screen.z) * max(view.y, .08);
                float clear = exp(-depth / _Clarity);
                float fres = .03 + .97 * pow(1 - saturate(dot(n, view)), 5);
                float3 sun = _WorldSpaceLightPos0.xyz;
                float3 c = lerp(lerp(_Deep.rgb, _Shallow.rgb, clear), _Sky.rgb, saturate(fres));
                c *= .75 + .35 * saturate(dot(n, sun));
                c += _LightColor0.rgb * pow(saturate(dot(n, normalize(sun + view))), 220) * .7;
                float edge = 1 - saturate(depth / _FoamDepth);
                // A thin, broken lace: a solid band would look like white paint on ropes and rocks.
                float lace = smoothstep(.38, .72, fbm(p * 5 + _Time.y * .15) + sin(_Time.y * .8 + h * 6) * .05);
                float foam = edge * edge * lace * .55;
                c = lerp(c, _Foam.rgb, foam);
                float4 o = float4(c, saturate(max(1 - clear * .75, max(foam, fres))));
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
    }
}
