Shader "Battle/Lab Figure VAT"
{
    Properties
    {
        _Hit ("Hit flash", Range(0,1)) = 0
        _Dissolve ("Dissolve", Range(0,1)) = 0
        [MainTexture] _MainTex ("Palette", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)

        _VATPositionTex ("VAT Position", 2D) = "black" {}
        _VATNormalTex ("VAT Object Normals", 2D) = "gray" {}
        [ToggleUI] _VATUseNormals ("Use VAT Normals", Float) = 0
        _VATMinPosition ("VAT Min Position", Vector) = (0, 0, 0, 0)
        _VATPositionRange ("VAT Position Range", Vector) = (1, 1, 1, 0)
        _VATFrame ("VAT Frame", Float) = 0
        _VATFrameCount ("VAT Frame Count", Float) = 1
        _VATVertexCount ("VAT Vertex Count", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _Color;
            half _Hit, _Dissolve;

            sampler2D _VATPositionTex;
            sampler2D _VATNormalTex;
            float _VATUseNormals;
            float3 _VATMinPosition;
            float3 _VATPositionRange;
            float _VATFrame;
            float _VATFrameCount;
            float _VATVertexCount;
            float4 _VATPhaseParams; // x: batch start index, y: phase spread in cycles

            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                half2 surface : TEXCOORD1;
                half4 ambient : COLOR;
                uint vertexID : SV_VertexID;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Interpolators
            {
                float4 position : SV_POSITION;
                centroid float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 view : TEXCOORD2;
                half3 surface : TEXCOORD3;
                float3 pos : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Interpolators vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Interpolators o;
                UNITY_INITIALIZE_OUTPUT(Interpolators, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float vatU = (v.vertexID + 0.5) / _VATVertexCount;
                float frame = _VATFrame;
                #if defined(UNITY_INSTANCING_ENABLED)
                // Stable per-instance phase, independent of vertex and world position.
                uint id = (uint)_VATPhaseParams.x + unity_InstanceID;
                uint hash = id * 0x9E3779B9u;
                hash = (hash ^ (hash >> 16)) * 0x85EBCA6Bu;
                float phase = (hash >> 8) * (1.0 / 16777216.0);
                frame += phase * _VATPhaseParams.y * _VATFrameCount;
                if (frame >= _VATFrameCount) frame -= _VATFrameCount;
                #endif

                float frame0 = floor(frame);
                float frame1 = frame0 + 1.0;
                if (frame1 >= _VATFrameCount)
                {
                    frame1 = 0.0;
                }

                float blend = frac(frame);
                float vatV0 = (frame0 + 0.5) / _VATFrameCount;
                float vatV1 = (frame1 + 0.5) / _VATFrameCount;

                float4 uv0 = float4(vatU, vatV0, 0, 0);
                float4 uv1 = float4(vatU, vatV1, 0, 0);
                float3 encodedPosition0 = tex2Dlod(_VATPositionTex, uv0).rgb;
                float3 encodedPosition1 = tex2Dlod(_VATPositionTex, uv1).rgb;

                float3 encodedPosition = lerp(
                    encodedPosition0,
                    encodedPosition1,
                    blend
                );
                v.vertex.xyz = encodedPosition * _VATPositionRange + _VATMinPosition;

                if (_VATUseNormals > 0.5)
                {
                    // Use the same vertex, frame pair and loop boundary as position.
                    float3 n0 = tex2Dlod(_VATNormalTex, uv0).rgb * 2.0 - 1.0;
                    float3 n1 = tex2Dlod(_VATNormalTex, uv1).rgb * 2.0 - 1.0;
                    float3 n = lerp(n0, n1, blend);
                    v.normal = dot(n, n) > 1e-8 ? normalize(n) : n0;
                }

                o.position = UnityObjectToClipPos(v.vertex);
                o.pos = v.vertex.xyz;
                o.uv = v.uv;
                o.view = lerp(normalize(WorldSpaceViewDir(v.vertex)), UNITY_MATRIX_V[2].xyz, unity_OrthoParams.w);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.surface = half3(v.surface, v.ambient.r);
                return o;
            }

            half4 frag(Interpolators i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 v = normalize(i.view);
                half3 light = normalize(half3(-0.45, 0.78, -0.54));
                half gloss = i.surface.x;
                float2 dx = ddx(i.uv);
                float2 dy = ddy(i.uv);
                float f = min(1.0, 0.0026 * rsqrt(max(1e-12, max(dot(dx, dx), dot(dy, dy)))));
                half3 base = tex2Dgrad(_MainTex, i.uv, dx * f, dy * f).rgb * _Color.rgb;
                half nl = dot(n, light);
                half wrap = smoothstep(-0.63h, 0.92h, nl);
                half ao = i.surface.z;
                half3 diff = lerp(half3(0.59, 0.565, 0.61), half3(0.995, 0.975, 0.968), wrap);
                half spec = pow(saturate(dot(n, normalize(light + v))), 18 + gloss * 38);
                half edge = 1.0h - saturate(dot(v, n));
                half fresnel = edge * edge * (0.28h + 0.72h * saturate(n.y + 0.25h));
                half3 rim = half3(0.88, 0.945, 1.0) * (0.019h + 0.075h * gloss) * fresnel;
                half3 lit = (base * diff + rim + spec * (0.006h + gloss * gloss * 0.34h)) * ao;
                lit += base * i.surface.y * 0.74h;
                lit = lerp(lit, lit * .48h + half3(.055h, .59h, .94h), _Hit);
                if (_Dissolve > 0)
                {
                    float2 cell = floor(i.pos.xy * 49.) + floor(i.pos.z * 49.) * 11.;
                    float threshold = frac(52.982 * frac(dot(cell, float2(.06711056, .00583715))));
                    clip(threshold - _Dissolve);
                    lit = lerp(lit, half3(1, .53, .094), saturate(_Dissolve * 2));
                    lit += half3(1, .56, .14) * (1 - smoothstep(.0, .11, threshold - _Dissolve));
                }
                return half4(lit, 1);
            }
            ENDCG
        }
    }
}
