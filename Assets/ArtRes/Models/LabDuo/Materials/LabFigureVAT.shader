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
        _VATTiming ("Idle Timing", Vector) = (1,1,1,0)
        _VATMinPosition ("VAT Min Position", Vector) = (0, 0, 0, 0)
        _VATPositionRange ("VAT Position Range", Vector) = (1, 1, 1, 0)
        _VATFrame ("VAT Frame", Float) = 0
        _VATVertexCount ("VAT Vertex Count", Float) = 1
        _VATHitPositionTex ("Hit Positions", 2D) = "black" {}
        _VATHitNormalTex ("Hit Normals", 2D) = "gray" {}
        _VATDefeatPositionTex ("Defeat Positions", 2D) = "black" {}
        _VATDefeatNormalTex ("Defeat Normals", 2D) = "gray" {}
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
            sampler2D _VATHitPositionTex, _VATHitNormalTex;
            sampler2D _VATDefeatPositionTex, _VATDefeatNormalTex;
            // x: frames, y: samples per second, z: clip length, w: has normals
            float4 _VATTiming, _VATHitTiming, _VATDefeatTiming;
            float3 _VATHitMinPosition, _VATHitPositionRange;
            float3 _VATDefeatMinPosition, _VATDefeatPositionRange;
            float3 _VATMinPosition;
            float3 _VATPositionRange;
            float _VATFrame;
            float _VATVertexCount;
            float4 _VATPhaseParams; // x: batch offset, y: idle phase spread, z: use ECS

            UNITY_INSTANCING_BUFFER_START(EnemyProps)
                UNITY_DEFINE_INSTANCED_PROP(float4, _VATAnimation)
            UNITY_INSTANCING_BUFFER_END(EnemyProps)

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
                half2 feedback : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // One-shot clips include the exact end pose, even for a partial final interval.
            float OneShotFrame(float seconds, float4 timing)
            {
                float last = timing.x - 1.0;
                float previous = max(last - 1.0, 0.0);
                float samples = seconds * timing.y;
                float tail = max(timing.z * timing.y - previous, 1e-5);
                return samples < previous ? samples : min(last, previous + saturate((samples - previous) / tail));
            }

            void SampleVAT(inout Input v, float u, float frame, bool loop, float4 timing,
                           sampler2D positions, sampler2D normals, float3 minimum, float3 range)
            {
                float row = floor(frame);
                float next = row + 1.0;
                if (next >= timing.x) next = loop ? 0.0 : row;
                float4 uv0 = float4(u, (row + 0.5) / timing.x, 0, 0);
                float4 uv1 = float4(u, (next + 0.5) / timing.x, 0, 0);
                float blend = frac(frame);
                float3 pos = lerp(tex2Dlod(positions, uv0).rgb, tex2Dlod(positions, uv1).rgb, blend);
                v.vertex.xyz = pos * range + minimum;
                if (timing.w > 0.5)
                {
                    float3 n0 = tex2Dlod(normals, uv0).rgb * 2.0 - 1.0;
                    float3 n1 = tex2Dlod(normals, uv1).rgb * 2.0 - 1.0;
                    float3 n = lerp(n0, n1, blend);
                    v.normal = dot(n, n) > 1e-8 ? normalize(n) : n0;
                }
            }

            Interpolators vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Interpolators o;
                UNITY_INITIALIZE_OUTPUT(Interpolators, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float vatU = (v.vertexID + 0.5) / _VATVertexCount;
                float3 anim = 0;
                #if defined(UNITY_INSTANCING_ENABLED)
                if (_VATPhaseParams.z > 0.5)
                    anim = UNITY_ACCESS_INSTANCED_PROP(EnemyProps, _VATAnimation).xyz;
                #endif

                if (anim.x > 1.5)
                {
                    SampleVAT(v, vatU, OneShotFrame(anim.y, _VATDefeatTiming), false, _VATDefeatTiming,
                              _VATDefeatPositionTex, _VATDefeatNormalTex, _VATDefeatMinPosition, _VATDefeatPositionRange);
                }
                else if (anim.x > 0.5)
                {
                    SampleVAT(v, vatU, OneShotFrame(anim.y, _VATHitTiming), false, _VATHitTiming,
                              _VATHitPositionTex, _VATHitNormalTex, _VATHitMinPosition, _VATHitPositionRange);
                }
                else
                {
                    float frame = _VATPhaseParams.z > 0.5 ? anim.y * _VATTiming.y : _VATFrame;
                    #if defined(UNITY_INSTANCING_ENABLED)
                    // Only idle loops have a per-enemy phase offset.
                    uint id = _VATPhaseParams.z > 0.5 ? (uint)anim.z : (uint)_VATPhaseParams.x + unity_InstanceID;
                    uint hash = id * 0x9E3779B9u;
                    hash = (hash ^ (hash >> 16)) * 0x85EBCA6Bu;
                    float phase = (hash >> 8) * (1.0 / 16777216.0);
                    frame += phase * _VATPhaseParams.y * _VATTiming.x;
                    #endif
                    if (frame >= _VATTiming.x) frame -= _VATTiming.x;
                    SampleVAT(v, vatU, frame, true, _VATTiming, _VATPositionTex, _VATNormalTex,
                              _VATMinPosition, _VATPositionRange);
                }

                o.position = UnityObjectToClipPos(v.vertex);
                o.pos = v.vertex.xyz;
                o.feedback = half2(_Hit, _Dissolve);
                if (anim.x > .5)
                    o.feedback.x = 1 - smoothstep(.035, .15, anim.y);
                if (anim.x > 1.5)
                    o.feedback.y = smoothstep(.14, _VATDefeatTiming.z, anim.y);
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
                lit = lerp(lit, lit * .48h + half3(.055h, .59h, .94h), i.feedback.x);
                half dissolve = i.feedback.y;
                if (dissolve > 0)
                {
                    float2 cell = floor(i.pos.xy * 49.) + floor(i.pos.z * 49.) * 11.;
                    float threshold = frac(52.982 * frac(dot(cell, float2(.06711056, .00583715))));
                    clip(threshold - dissolve);
                    lit = lerp(lit, half3(1, .53, .094), saturate(dissolve * 2));
                    lit += half3(1, .56, .14) * (1 - smoothstep(.0, .11, threshold - dissolve));
                }
                return half4(lit, 1);
            }
            ENDCG
        }
    }
}
