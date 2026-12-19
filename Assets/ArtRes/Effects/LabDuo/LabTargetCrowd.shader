Shader "Battle/Lab Target Crowd"
{
    Properties
    {
        _Reaction ("Phase, Recoil, Hit, Dissolve", Vector) = (0,0,0,0)
        [MainTexture] _MainTex ("Turntable", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Edge", Range(0.2,0.8)) = 0.43
    }

    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap nolodfade
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _Color;
            half _Cutoff;
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Reaction)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Input
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float2 unit : TEXCOORD1; // Atlas base row, height in Unity units
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half2 fx : TEXCOORD1;
                float2 local : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                UNITY_INITIALIZE_OUTPUT(Varyings, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up = UNITY_MATRIX_V[1].xyz;
                float3 view = UNITY_MATRIX_V[2].xyz;
                float3 axis = mul((float3x3)unity_ObjectToWorld, float3(0,1,0));
                float h = length(axis) * v.unit.y;
                axis = normalize(axis);

                // Pick one of 16 headings without losing the heading at vertical camera angles.
                float3 localRight = mul((float3x3)unity_WorldToObject, right);
                float yaw = atan2(localRight.z, localRight.x);
                float col = floor(frac(yaw * 0.159154943 + 0.03125) * 16.0);
                // Pitch bands are centred on 0, 24, 48 and 72 degrees.
                float tilt = dot(view, axis);
                float row = dot(step(float3(0.207912,0.587785,0.866025),tilt),float3(1,1,1));
                float rise = dot(step(float3(0.5,1.5,2.5),row),float3(0.086455,0.244415,0.360114));
                float3 centre = mul(unity_ObjectToWorld,float4(0, v.unit.y * 0.5, 0, 1)).xyz;
                // Align the sampled feet with the projected root even between bands.
                centre += up * (0.5 * h * (1.0 - rise - dot(up,axis)));
                float3 p = centre + h * ((v.uv.x - 0.5) * 0.76 * right + (v.uv.y - 0.5) * 1.12 * up);
                // Top corners follow the torso. Keep a fixed foot pivot even for tilted views.
                float4 state = UNITY_ACCESS_INSTANCED_PROP(Props, _Reaction);
                float breath = sin(_Time.y * 2.617994 + state.x);
                float3 back = normalize(mul((float3x3)unity_ObjectToWorld,float3(0,0,1)));
                float w = v.uv.y - .50 + .50 * (1 - rise) / 1.12;
                float3 reaction = back * (.30 * state.y - .03 * breath) + axis * (.035 * breath - .05 * state.y);
                p += w * reaction * h * .61;
                o.fx = saturate(state.zw);
                o.local = v.uv;
                o.position = UnityWorldToClipPos(p);
                o.uv = (float2(col, v.unit.x + row) + v.uv) * float2(0.0625, 0.125);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);
                clip(c.a - _Cutoff);
                half3 rgb = lerp(c.rgb * _Color.rgb, .51h * c.rgb + half3(.063h,.59h,.96h), i.fx.x);
                if (i.fx.y > 0)
                {
                    float2 cell = floor(i.local * 55.);
                    float threshold = frac(52.982 * frac(dot(cell, float2(.06711056,.00583715))));
                    clip(threshold - i.fx.y);
                    rgb += half3(1,.47,.098) * saturate(i.fx.y * 3);
                }
                return half4(rgb, 1);
            }
            ENDCG
        }
    }
}
