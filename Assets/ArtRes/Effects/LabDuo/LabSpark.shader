Shader "Battle/Lab Spark"
{
    Properties
    {
        _Tint ("Light", Color) = (0.22,0.87,1,1)
        _Phase ("Progress", Range(0,1)) = 0.25
        _Mode ("0 muzzle / 1 contact / 2 shards / 3 ground marker", Float) = 0
        _Size ("Diameter", Float) = 1.6
    }
    SubShader
    {
        Tags {"Queue"="Transparent+25" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True"}
        Pass
        {
            Blend One One Cull Off ZWrite Off ZTest LEqual ColorMask RGB
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Phase,_Mode,_Size;
            half4 _Tint;
            struct Out {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
            Out vert(float4 vertex:POSITION)
            {
                Out o;
                float2 p=vertex.xz;
                if (_Mode<2.5) {
                    float3 vpos=UnityObjectToViewPos(float3(0,0,0));
                    vpos.xy+=p*_Size*.5;
                    o.pos=mul(UNITY_MATRIX_P,float4(vpos,1));
                }
                else o.pos=UnityObjectToClipPos(float4(p.x*_Size*.5,0,p.y*_Size*.5,1));
                o.uv=p;
                return o;
            }
            float bell(float x) {return exp(-x*x);}
            float rr(float r,float v,float w){return bell((r-v)/max(w,.65*fwidth(r)));}
            half4 frag(Out i):SV_Target
            {
                float2 p=i.uv;
                float r=length(p);
                float a=atan2(p.x,p.y+.000001);
                float u=saturate(_Phase);
                float s=1.-(1.-u)*(1.-u);
                float fade=1.-smoothstep(.73,1.,r);
                half3 c=0;
                if(_Mode>2.5) {
                    float tick=abs(frac((a+_Time.y*.51)*.4774648)-.5);
                    float rail=rr(r,.75,.008)+.22*rr(r,.702,.006);
                    float ring=rr(r,.785,.018)*smoothstep(.065,.084,tick);
                    float nose=abs(p.y-.91+abs(p.x)*.85);
                    c=_Tint.rgb*(rail+.69*ring+.18*rr(r,.736,.061));
                    c+=half3(1,.54,.12)*rr(r,.804,.034)*(1.-smoothstep(.016,.029,tick));
                    c+=half3(.78,1,1)*bell(nose/.022)*(1-smoothstep(.105,.14,abs(p.x)));
                } else {
                    float core=bell(r*8.)*2.1+bell(r*3.)*.66;
                    float crossStar=bell(p.x*35.)*bell(p.y*2.7)+bell(p.y*45.)*bell(p.x*2.);
                    float ring=rr(r,.13+s*.56,.023);
                    float sector=floor((a+3.141593)*3.5);
                    float random=frac(sin(97.21*sector+31.76)*327.43);
                    float pos=frac((a+3.141593)*3.5);
                    float k=(.12+.88*s)*(.39+.53*random);
                    float sliver=bell((pos-random*.8-.1)/.12)*bell((r-k)/(.01+.055*random));
                    if(_Mode>1.5){
                        c=_Tint.rgb*(.92*sliver+core*.38*(1.-s)+.19*ring*(1.-s));
                        c+=half3(1,.85,.55)*sliver*(.3+random)+crossStar*pow(1.-u,6.);
                    }else{
                        c=_Tint.rgb*(core*(1.-u)+ring*(1.-s)*1.31+sliver*.49)+crossStar*pow(1.-u,2.);
                        if(_Mode<.5)c+=.44*core*(1-u);
                    }
                    c*=fade*(1.-smoothstep(.18,1.,u));
                }
                return half4(c*_Tint.a,0);
            }
            ENDCG
        }
    }
}
