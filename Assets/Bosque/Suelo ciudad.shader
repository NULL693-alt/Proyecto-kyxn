// Suelo de la ciudad: pavimento (cemento o adoquines) que se va cubriendo de bosque hacia el borde.
Shader "Frecuencia Kynx/Suelo ciudad"
{
    Properties
    {
        [MainTexture] _Cemento ("Cemento", 2D) = "gray" {}
        [Normal] _CementoNormal ("Normal del cemento", 2D) = "bump" {}
        _Bosque ("Suelo del bosque", 2D) = "gray" {}
        [MainColor] _Color ("Color del cemento", Color) = (0.55, 0.54, 0.52, 1)
        _Tierra ("Color de la tierra", Color) = (0.3, 0.25, 0.18, 1)
        _MetrosCemento ("Metros por repeticion del cemento", Float) = 5
        _MetrosBosque ("Metros por repeticion del bosque", Float) = 9
        _MedioTamano ("Mitad del suelo en metros (XY) y metros por UV (ZW)", Vector) = (35, 31, 2.2, 2)
        _Ancho ("Metros que invade el bosque", Float) = 2.6
        _Hundir ("Metros que baja el borde", Float) = 0.08
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Cemento_ST;
            half4 _Color;
            half4 _Tierra;
            float4 _MedioTamano;
            float _MetrosCemento;
            float _MetrosBosque;
            float _Ancho;
            float _Hundir;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float borde : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

        Varyings Vert(Attributes i)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(i);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float2 d = _MedioTamano.xy - abs(i.uv) * _MedioTamano.zw;
            o.borde = min(d.x, d.y);
            o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
            // El borde se mete bajo el bosque para que no quede un escalon.
            o.positionWS.y -= _Hundir * saturate(1 - o.borde);
            o.normalWS = TransformObjectToWorldNormal(i.normalOS);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            TEXTURE2D(_Cemento); SAMPLER(sampler_Cemento);
            TEXTURE2D(_CementoNormal); SAMPLER(sampler_CementoNormal);
            TEXTURE2D(_Bosque); SAMPLER(sampler_Bosque);

            float Azar(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

            float Ruido(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Azar(c), Azar(c + float2(1, 0)), f.x), lerp(Azar(c + float2(0, 1)), Azar(c + 1), f.x), f.y);
            }

            float Manchas(float2 p) { return Ruido(p * 0.35) * 0.5 + Ruido(p * 0.9 + 17) * 0.3 + Ruido(p * 2.7 + 41) * 0.2; }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.positionWS.xz + 200; // positivo: el azar usa frac
                float2 uvCemento = i.positionWS.xz / _MetrosCemento;
                half3 bosque = SAMPLE_TEXTURE2D(_Bosque, sampler_Bosque, i.positionWS.xz / _MetrosBosque).rgb;
                half3 cemento = SAMPLE_TEXTURE2D(_Cemento, sampler_Cemento, uvCemento).rgb;
                half3 n = UnpackNormal(SAMPLE_TEXTURE2D(_CementoNormal, sampler_CementoNormal, uvCemento));

                // Cuanto mas cerca del borde, mas manchas de bosque; las zonas oscuras del cemento se cubren antes.
                float m = Manchas(p);
                float detalle = 0.5 - Luminance(cemento);
                float cubre = m * 1.35 - i.borde / _Ancho + detalle * 0.5 + saturate(1 - i.borde) * 1.5;
                half hierba = smoothstep(0.02, 0.2, cubre);
                half tierra = smoothstep(-0.45, 0.1, cubre);
                // Suciedad suelta por toda la ciudad para que el cemento no sea uniforme.
                half sucio = 0.75 + 0.5 * Ruido(p * 0.13 + 7) * Ruido(p * 1.1);

                SurfaceData s = (SurfaceData)0;
                half3 suelo = cemento * _Color.rgb * sucio;
                suelo = lerp(suelo, suelo * _Tierra.rgb * 2, tierra * 0.8);
                s.albedo = lerp(suelo, bosque, hierba);
                s.normalTS = half3(0, 0, 1);
                s.occlusion = 1;
                s.smoothness = 0;
                s.alpha = 1;

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = normalize(i.normalWS + float3(n.x, 0, n.y) * (1 - hierba));
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.bakedGI = SampleSH(d.normalWS);
                d.shadowMask = 1;
                d.fogCoord = InitializeInputDataFog(float4(i.positionWS, 1), 0);

                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = MixFog(c.rgb, d.fogCoord);
                return c;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half Frag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                float2 o = saturate(PackNormalOctQuadEncode(n) * 0.5 + 0.5);
                return half4(PackFloat2To888(o), 0);
                #else
                return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
