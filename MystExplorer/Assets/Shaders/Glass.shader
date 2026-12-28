// Window pane: a faint tint, soft slanted streaks, and more reflection at grazing angles.
Shader "Explorer/Glass"
{
    Properties
    {
        _Tint ("Tint (alpha: strength)", Color) = (.30,.36,.36,.10)
        _Shine ("Reflection", Color) = (.62,.68,.68,1)
        _Streaks ("Streak strength", Range(0,1)) = .10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Noise.cginc"
            float4 _Tint, _Shine; float _Streaks;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.world = mul(unity_ObjectToWorld, v.vertex).xyz; o.normal = UnityObjectToWorldNormal(v.normal); return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                float grazing = pow(1 - abs(dot(normalize(i.normal), view)), 4);
                // The reflection slides over the pane as the viewer moves.
                float across = i.world.x + i.world.z + i.world.y * .8 + (_WorldSpaceCameraPos.x + _WorldSpaceCameraPos.z) * .35;
                float streak = smoothstep(.45, .75, fbm(float2(across * 2.2, 3))) * _Streaks;
                float shine = saturate(streak + grazing * .5);
                return float4(lerp(_Tint.rgb, _Shine.rgb, shine / (shine + _Tint.a)), saturate(_Tint.a + shine));
            }
            ENDCG
        }
    }
}
