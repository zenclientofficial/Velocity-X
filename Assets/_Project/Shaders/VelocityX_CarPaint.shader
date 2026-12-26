Shader "VelocityX/CarPaint"
{
    Properties
    {
        _BaseColor ("Paint Color", Color) = (0.78, 0.07, 0.12, 1)
        _AccentColor ("Livery Accent", Color) = (1, 1, 1, 1)
        _Metallic ("Metallic", Range(0,1)) = 0.62
        _Smoothness ("Clearcoat Smoothness", Range(0,1)) = 0.85
        _LiveryStyle ("Livery Style (0-3)", Float) = 0
        _DamageTint ("Damage Tint", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _AccentColor;
                half  _Metallic;
                half  _Smoothness;
                half  _LiveryStyle;
                half  _DamageTint;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetCameraPositionWS() - IN.positionWS);
                Light light = GetMainLight();
                float3 L = normalize(light.direction);
                float3 H = normalize(L + V);

                half3 base = _BaseColor.rgb;
                // Procedural racing livery stripes (zero texture bandwidth).
                if (_LiveryStyle > 0.5)
                {
                    float stripe = abs(IN.uv.x - 0.5);
                    float band = _LiveryStyle < 1.5 ? step(stripe, 0.055)
                               : (_LiveryStyle < 2.5 ? step(abs(stripe - 0.28), 0.03) : step(stripe, 0.09));
                    base = lerp(base, _AccentColor.rgb, band * 0.85);
                }
                // Metallic paint flake micro-sparkle.
                half flake = hash21(floor(IN.uv * 420.0));
                base += flake * 0.035 * _Metallic;
                base = lerp(base, base * 0.45, _DamageTint);

                half ndl = saturate(dot(N, L));
                half ndh = saturate(dot(N, H));
                half specPow = exp2(lerp(3.0, 11.0, _Smoothness));
                half3 spec = light.color * pow(ndh, specPow) * lerp(0.18, 1.2, _Metallic) * _Smoothness;
                half fresnel = pow(1.0 - saturate(dot(N, V)), 5.0);
                half3 clearcoat = light.color * pow(ndh, 96.0) * 0.7 + fresnel * 0.22 * _Smoothness;

                half3 diffuse = base * (light.color * ndl * 0.85 + SampleSH(N) + 0.08);
                half3 color = diffuse + spec + clearcoat;
                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            float vert(Attributes IN) : SV_POSITION { return TransformObjectToHClip(IN.positionOS.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
