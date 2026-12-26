// Four tiled layers mixed by vertex colour (RGBA) and a per-layer height map.
Shader "Explorer/Terrain Blend"
{
    Properties
    {
        _Layer1 ("Layer 1 (R)", 2D) = "white" {}
        _Layer2 ("Layer 2 (G)", 2D) = "white" {}
        _Layer3 ("Layer 3 (B)", 2D) = "white" {}
        _Layer4 ("Layer 4 (A)", 2D) = "white" {}
        [Normal] _Normal1 ("Normal 1", 2D) = "bump" {}
        [Normal] _Normal2 ("Normal 2", 2D) = "bump" {}
        [Normal] _Normal3 ("Normal 3", 2D) = "bump" {}
        [Normal] _Normal4 ("Normal 4", 2D) = "bump" {}
        _Heights ("Layer heights (RGBA)", 2D) = "grey" {}
        _Tiling ("Tiling per layer", Vector) = (1,1,1,1)
        _HeightWeight ("Height weight", Float) = 2
        _PaintWeight ("Paint weight", Float) = 2
        _Sharpness ("Blend sharpness", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.5
        sampler2D _Layer1, _Layer2, _Layer3, _Layer4, _Normal1, _Normal2, _Normal3, _Normal4, _Heights;
        float4 _Tiling;
        float _HeightWeight, _PaintWeight, _Sharpness;
        struct Input { float2 coord; float4 paint : COLOR; };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.coord = v.texcoord.xy;
        }

        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float2 a = i.coord * _Tiling.x, b = i.coord * _Tiling.y, c = i.coord * _Tiling.z, d = i.coord * _Tiling.w;
            float4 h = float4(tex2D(_Heights, a).r, tex2D(_Heights, b).g, tex2D(_Heights, c).b, tex2D(_Heights, d).a);
            float4 w = pow(max(i.paint * (h * _HeightWeight + _PaintWeight), 1e-4), _Sharpness);
            w /= dot(w, 1);
            o.Albedo = tex2D(_Layer1, a).rgb * w.x + tex2D(_Layer2, b).rgb * w.y + tex2D(_Layer3, c).rgb * w.z + tex2D(_Layer4, d).rgb * w.w;
            o.Normal = normalize(UnpackNormal(tex2D(_Normal1, a)) * w.x + UnpackNormal(tex2D(_Normal2, b)) * w.y + UnpackNormal(tex2D(_Normal3, c)) * w.z + UnpackNormal(tex2D(_Normal4, d)) * w.w);
            o.Smoothness = 0.1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
