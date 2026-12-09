// VAT asker shader'ı: vertex konumu/normali pişmiş dokudan okunur (SV_VertexID = sütun, _Anim = satır).
// Instancing: her asker kendi _Anim'ini taşır (satır, sonraki satır, ara oran). Takım rengi bölük başına.
// Takım rengi sadece maskenin beyaz olduğu yerlere (kumaş) uygulanır: orada dokunun parlaklığı korunur,
// rengi takım rengine döner. Maske yoksa (siyah) model kendi renginde kalır. Maskeler: <doku>_TeamMask.png.
Shader "Ordu/VAT"
{
    Properties
    {
        _BaseMap ("Doku", 2D) = "white" {}
        _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        _PosTex ("VAT konum", 2D) = "black" {}
        _NrmTex ("VAT normal", 2D) = "black" {}
        _TeamColor ("Takım rengi", Color) = (1, 1, 1, 1)
        _TeamMask ("Takım maskesi (beyaz = takım rengi)", 2D) = "black" {}
        _TeamTint ("Takım rengi gücü", Range(0, 1)) = 1
        _VatFold ("VAT katlama genişliği (0 = katlanmamış)", Float) = 0
        _VatRows ("VAT kare başına satır", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_TeamMask); SAMPLER(sampler_TeamMask);
        TEXTURE2D(_PosTex);
        TEXTURE2D(_NrmTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _TeamColor;
            half _TeamTint;
            float _VatFold;
            float _VatRows;
        CBUFFER_END

        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Anim)
        UNITY_INSTANCING_BUFFER_END(Props)

        void VatSample(uint vid, out float3 pos, out float3 nrm)
        {
            float4 a = UNITY_ACCESS_INSTANCED_PROP(Props, _Anim);
            // Doku genişliği sınırını (16.384) aşan modeller: her kare _VatRows satıra katlanır.
            uint col = vid, sub = 0, rows = 1;
            if (_VatFold > 0) { uint w = (uint)_VatFold; col = vid % w; sub = vid / w; rows = (uint)_VatRows; }
            uint r0 = (uint)a.x * rows + sub, r1 = (uint)a.y * rows + sub;
            float3 p0 = LOAD_TEXTURE2D_LOD(_PosTex, uint2(col, r0), 0).xyz;
            float3 p1 = LOAD_TEXTURE2D_LOD(_PosTex, uint2(col, r1), 0).xyz;
            float3 n0 = LOAD_TEXTURE2D_LOD(_NrmTex, uint2(col, r0), 0).xyz;
            float3 n1 = LOAD_TEXTURE2D_LOD(_NrmTex, uint2(col, r1), 0).xyz;
            pos = lerp(p0, p1, a.z);
            nrm = normalize(lerp(n0, n1, a.z) + 1e-5);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float2 uv : TEXCOORD0;
                uint vid : SV_VertexID;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 pos, nrm;
                VatSample(v.vid, pos, nrm);
                Varyings o;
                o.positionWS = TransformObjectToWorld(pos);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(nrm);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half mask = SAMPLE_TEXTURE2D(_TeamMask, sampler_TeamMask, i.uv).r * _TeamTint;
                half lum = dot(albedo, half3(0.3, 0.59, 0.11));
                albedo = lerp(albedo, saturate(lum * 2.2 * _TeamColor.rgb), mask);
                float3 n = normalize(i.normalWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half ndl = saturate(dot(n, light.direction));
                half3 color = albedo * (light.color * ndl * light.shadowAttenuation + SampleSH(n));
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                uint vid : SV_VertexID;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 pos, nrm;
                VatSample(v.vid, pos, nrm);
                float3 posWS = TransformObjectToWorld(pos);
                float3 nWS = TransformObjectToWorldNormal(nrm);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
