// Cut-out leaves and grass, lit on both sides, whose shadows follow the leaves (glTFast's own shader casts the whole card).
Shader "Explorer/Foliage"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        [Normal] _BumpMap ("Normal map", 2D) = "bump" {}
        _Cutoff ("Cutoff", Range(0,1)) = .5
        _Glossiness ("Smoothness", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard alphatest:_Cutoff addshadow
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color; half _Glossiness;
        struct Input { float2 uv_MainTex; float4 color : COLOR; float facing : VFACE; };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, i.uv_MainTex) * _Color;
            o.Albedo = c.rgb * i.color.rgb; o.Alpha = c.a;
            o.Normal = UnpackNormal(tex2D(_BumpMap, i.uv_MainTex)); o.Normal.z *= i.facing > 0 ? 1 : -1;
            o.Smoothness = _Glossiness;
        }
        ENDCG
    }
}
