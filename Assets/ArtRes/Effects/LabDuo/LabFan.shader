Shader "Battle/Lab Fan"
{
    Properties
    {
        _Tint ("Arc tint", Color) = (0.16,0.9,1,1)
        _Phase ("Elapsed seconds", Range(0,1.35)) = 0.25
        _Range ("Reach", Float) = 128
        _Angle ("Full sector degrees", Range(1,150)) = 68
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual Blend One One ColorMask RGB
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            half4 _Tint;
            float _Phase, _Range, _Angle;
            struct Out { float4 pos:SV_POSITION; float2 local:TEXCOORD0; float2 state:TEXCOORD1; };
            Out vert(float4 vertex:POSITION)
            {
                Out o;
                float reach = max(.01, _Range);
                float r = 9 * _Phase + 68 * _Phase * _Phase;
                float arc = radians(_Angle * .5);
                float size = min(reach, r);
                float2 p = vertex.xz * size;
                p.x *= sin(arc);
                o.pos = UnityObjectToClipPos(float4(p.x,0,p.y,1));
                o.local = p;
                o.state = float2(size, smoothstep(0,.22,r)*(1-smoothstep(.89,1.0,r/reach)));
                return o;
            }
            float beam(float x) { return exp(-x*x); }
            half4 frag (Out i):SV_Target
            {
                float r = length(i.local);
                float d = r / max(i.state.x,.0001);
                float angle = abs(atan2(i.local.x, max(.00001,i.local.y))) / radians(max(_Angle,.1)*.5);
                float px = min(.05,max(.002,fwidth(d)));
                float ax = min(.12,max(.001,fwidth(angle)));
                float mask = (1-smoothstep(1-ax,1+ax,angle)) * (1-smoothstep(1.,1.+px,d));
                float edge = beam((angle-.992)/max(.012,ax));
                float radial = abs(frac(angle*3.5+.5)-.5);
                float streak = beam(radial/.044);
                float grain = frac(sin(floor(angle*60.1)*74.04)*321.281);
                float fade = smoothstep(0.,.18,d);
                float core = beam((d-.984)/max(px,.011));
                float shine = beam((d-.982)/.055);
                float trim = beam((d-.923)/max(.005,px)) + .65*beam((d-.89)/max(.0035,px));
                float pulse = .66+.34*sin(101*d-50*_Phase+grain);
                float tail = (1.-smoothstep(.7,1.23,_Phase)*(1.-smoothstep(.1,.78,d)));
                half3 col = half3(.001,.043,.16)*(.31+.42*grain+1.78*d*d);
                col += _Tint.rgb*(shine*.47+trim*.57+streak*pulse*.23*d);
                col += half3(.84,.98,1.)*core + half3(.76,.85,1.)*edge;
                col += half3(.61,.39,.11)*beam((angle-.973)/.006);
                return half4(col * (fade * tail * mask * i.state.y * _Tint.a),0);
            }
            ENDCG
        }
    }
}
