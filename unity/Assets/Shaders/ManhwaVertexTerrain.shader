Shader "Eldoria/Manhwa Vertex Terrain"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _ShadowTint ("Shadow Tint", Color) = (0.58,0.63,0.68,1)
        _RampSoftness ("Light Ramp Softness", Range(0.01,0.5)) = 0.18
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowTint;
                half _RampSoftness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float4 shadowCoord : TEXCOORD1;
                half4 color : COLOR;
                float fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = positionInputs.positionCS;
                output.normalWS = normalInputs.normalWS;
                output.shadowCoord = GetShadowCoord(positionInputs);
                output.color = input.color * _BaseColor;
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                Light mainLight = GetMainLight(input.shadowCoord);
                half3 normalWS = normalize(input.normalWS);
                half ndotl = saturate(dot(normalWS, mainLight.direction));
                half ramp = smoothstep(0.12h - _RampSoftness, 0.72h + _RampSoftness, ndotl);
                half3 ambient = SampleSH(normalWS) * 0.72h;
                half3 stylizedDiffuse = lerp(_ShadowTint.rgb, mainLight.color, ramp);
                stylizedDiffuse *= mainLight.shadowAttenuation * (0.28h + ndotl * 0.72h);
                half3 color = input.color.rgb * (ambient + stylizedDiffuse * 0.82h);
                color = MixFog(color, input.fogFactor);
                return half4(color, input.color.a);
            }
            ENDHLSL
        }
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _BaseColor;
            fixed4 _ShadowTint;
            half _RampSoftness;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                fixed3 normal : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert(appdata input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.color = input.color * _BaseColor;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                fixed3 normal = normalize(input.normal);
                fixed ndotl = saturate(dot(normal, normalize(_WorldSpaceLightPos0.xyz)));
                fixed ramp = smoothstep(0.12 - _RampSoftness, 0.72 + _RampSoftness, ndotl);
                fixed3 ambient = ShadeSH9(half4(normal, 1.0)) * 0.72;
                fixed3 diffuse = lerp(_ShadowTint.rgb, _LightColor0.rgb, ramp);
                fixed3 color = input.color.rgb * (ambient + diffuse * (0.28 + ndotl * 0.72) * 0.82);
                return fixed4(color, input.color.a);
            }
            ENDCG
        }
    }
    FallBack Off
}
