Shader "Skybox/Cielo Nocturno"
{
    Properties
    {
        [HDR] _Cenit ("Color arriba", Color) = (0.002, 0.004, 0.014, 1)
        [HDR] _Horizonte ("Color horizonte", Color) = (0.010, 0.017, 0.042, 1)
        [HDR] _Luna ("Color luna", Color) = (1.6, 1.6, 1.45, 1)
        _TamanoLuna ("Radio luna (grados)", Range(0.2, 5)) = 1.6
        _Estrellas ("Brillo estrellas", Range(0, 5)) = 1.8
        _Densidad ("Cantidad de estrellas", Range(0, 0.3)) = 0.08
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Cenit, _Horizonte, _Luna;
                float _TamanoLuna, _Estrellas, _Densidad;
            CBUFFER_END

            struct Attributes { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.dir = v.pos.xyz;
                return o;
            }

            float3 Hash(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half3 col = lerp(_Horizonte.rgb, _Cenit.rgb, sqrt(saturate(d.y)));

                // Una estrella posible por celda; la celda se proyecta a la esfera
                float3 cell = floor(d * 70);
                float3 h = Hash(cell + 100);
                float3 starDir = normalize(cell + 0.25 + 0.5 * h);
                float star = smoothstep(0.0008 + 0.0009 * h.x, 0.0003, length(d - starDir)) * step(Hash(cell + 217).x, _Densidad);
                col += star * _Estrellas * (0.1 + h.z * h.z) * smoothstep(0.0, 0.25, d.y);

                // La luna sale siempre donde apunta la Directional Light
                float ang = degrees(acos(clamp(dot(d, normalize(_MainLightPosition.xyz)), -1, 1)));
                col = lerp(col, _Luna.rgb, smoothstep(_TamanoLuna, _TamanoLuna * 0.93, ang));
                col += _Luna.rgb * 0.06 * exp(-ang * 0.25);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
