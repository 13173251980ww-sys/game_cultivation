Shader "Battle/Lab Figure"
{
    Properties
    {
        [MainTexture] _MainTex ("Palette", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _Color;

            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                half2 surface : TEXCOORD1;
                half4 ambient : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Interpolators
            {
                float4 position : SV_POSITION;
                centroid float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 view : TEXCOORD2;
                half3 surface : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Interpolators vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Interpolators o;
                UNITY_INITIALIZE_OUTPUT(Interpolators, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(v.vertex);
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
                // UV islands include small swatches. Keep the footprint inside their gutters.
                float2 dx = ddx(i.uv);
                float2 dy = ddy(i.uv);
                float f = min(1.0, 0.0026 * rsqrt(max(1e-12, max(dot(dx, dx), dot(dy, dy)))));
                half3 base = tex2Dgrad(_MainTex, i.uv, dx * f, dy * f).rgb * _Color.rgb;
                half nl = dot(n, light);
                half wrap = smoothstep(-0.63h, 0.92h, nl);
                half ao = i.surface.z;
                half3 diff = lerp(half3(0.59, 0.565, 0.61), half3(0.995, 0.975, 0.968), wrap);
                half spec = pow(saturate(dot(n,normalize(light + v))), 18 + gloss * 38);
                half edge = 1.0h - saturate(dot(v,n));
                half fresnel = edge * edge * (0.28h + 0.72h * saturate(n.y + 0.25h));
                half3 rim = half3(0.88, 0.945, 1.0) * (0.019h + 0.075h * gloss) * fresnel;
                half3 lit = (base * diff + rim + spec * (0.006h + gloss * gloss * 0.34h)) * ao;
                return half4(lit + base * i.surface.y * 0.74h, 1);
            }
            ENDCG
        }
    }
}

