// Points of light on the planetarium's dome, each brightening and fading at its own pace.
Shader "Explorer/Stars"
{
    Properties
    {
        _Show ("Shown", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Show;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 corner : TEXCOORD0; float2 pace : TEXCOORD1; }; // pace: where it starts, and seconds
            struct v2f { float4 pos : SV_POSITION; float2 corner : TEXCOORD0; float3 color : COLOR; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.corner = v.corner;
                float life = frac(_Time.y / v.pace.y + v.pace.x);
                o.color = v.color.rgb * lerp(.04, 1, pow(sin(life * UNITY_PI), .7)) * _Show;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float d = dot(i.corner, i.corner);
                float light = exp(-d * 14) + .22 * exp(-d * 3.5) * saturate(1 - d);
                return float4(i.color * light, 1);
            }
            ENDCG
        }
    }
}
