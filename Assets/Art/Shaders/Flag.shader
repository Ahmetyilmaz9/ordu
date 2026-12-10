// Bölük bayrağı ve direği. Bez rüzgârda dalgalanır (vertex'te; direğe yakın kenar sabit).
// Renk: dokunun beyaz yerleri takım rengini alır (_BaseColor ile _TeamColor arası, _TeamWeight kadar); beyaz olmayan
// yerler (millet amblemi) kendi renginde kalır. Doku yoksa bez düz takım rengi. Direk için _Wave = 0, _TeamWeight = 0.
Shader "Ordu/Flag"
{
    Properties
    {
        _BaseMap ("Amblem (beyaz zemin = takım rengi)", 2D) = "white" {}
        _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        _TeamColor ("Takım rengi", Color) = (1, 1, 1, 1)
        _TeamWeight ("Takım rengi oranı", Range(0, 1)) = 1
        _Wave ("Dalga genliği (m)", Float) = 0.18
        _FlagLength ("Bez uzunluğu (m)", Float) = 1.7
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _TeamColor;
            half _TeamWeight;
            float _Wave;
            float _FlagLength;
        CBUFFER_END

        // x = direkten uzaklık (0 = direk). Dalga direkten uzaklaştıkça büyür, faz bölüğün konumuna göre kayar.
        float3 Wave(float3 p, out float3 n)
        {
            float u = saturate(p.x / _FlagLength);
            float phase = dot(UNITY_MATRIX_M._m03_m23, float2(0.37, 0.61));
            float a = _Time.y * 5.0 - p.x * 3.5 + phase;
            float amp = _Wave * u;
            p.z += sin(a) * amp;
            p.y -= (1.0 - cos(a * 0.5)) * amp * 0.25;
            float dz = cos(a) * -3.5 * amp; // eğim → normal
            n = normalize(float3(-dz, 0, 1));
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                float3 n = v.normalOS;
                float3 p = v.positionOS;
                if (_Wave > 0) p = Wave(p, n);
                Varyings o;
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(n);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half team = smoothstep(0.80, 0.93, min(tex.r, min(tex.g, tex.b))); // beyaz zemin (Tudor gülünün kremi 0,78: dışarıda)
                half3 albedo = lerp(tex, tex * lerp(_BaseColor.rgb, _TeamColor.rgb, _TeamWeight), team);
                float3 n = normalize(i.normalWS) * (front ? 1 : -1);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half ndl = saturate(dot(n, light.direction)) * 0.75 + 0.25; // bez ışığı biraz geçirir
                half3 color = albedo * (light.color * ndl * light.shadowAttenuation + SampleSH(n));
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
