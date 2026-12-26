Shader "VelocityX/Road"
{
    Properties
    {
        _BaseColor ("Asphalt Color", Color) = (0.14, 0.145, 0.155, 1)
        _Wetness ("Wetness", Range(0,1)) = 0
        _Smoothness ("Smoothness", Range(0,1)) = 0.35
        _DetailScale ("Detail Tiling", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float4 color      : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
            };
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half  _Wetness;
                half  _Smoothness;
                float _DetailScale;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                OUT.fogFactor = ComputeFogFactor(p.positionCS.z);
                return OUT;
            }

            half grain(float2 p)
            {
                return frac(sin(dot(floor(p), float2(12.9898, 78.233))) * 43758.5453);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(GetCameraPositionWS() - IN.positionWS);
                Light light = GetMainLight();
                float ndl = saturate(dot(N, light.direction));

                half g = grain(IN.uv * 320.0 * _DetailScale);
                half3 albedo = _BaseColor.rgb * IN.color.rgb * (0.88 + g * 0.22);
                albedo *= lerp(1.0, 0.62, _Wetness);

                half smoothness = saturate(_Smoothness + _Wetness * 0.55);
                half3 H = normalize(light.direction + V);
                half spec = pow(saturate(dot(N, H)), exp2(lerp(4.0, 10.0, smoothness))) * (0.08 + _Wetness * 0.55);

                half3 col = albedo * (light.color * ndl + SampleSH(N) + 0.12) + light.color * spec;
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
