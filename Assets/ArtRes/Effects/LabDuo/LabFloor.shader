Shader "Battle/Lab Floor"
{
    Properties
    {
        _Base ("Steel",Color) = (.162,.209,.28,1)
        _Lamp ("Cyan indicator",Color) = (.06,.83,1,1)
        _Warning ("Amber stripe",Color) = (.97,.63,.18,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half3 _Base,_Lamp,_Warning;
            struct Out{float4 pos:SV_POSITION;float2 p:TEXCOORD0;};
            Out vert(float4 v:POSITION) {
                Out o;
                o.pos=UnityObjectToClipPos(float4(v.x*233.,0,v.z*233.,1));
                o.p=v.xz*233.;
                return o;
            }
            float stripe(float x,float w,float aa){return 1-smoothstep(w,w+aa,abs(x));}
            float grid(float x,float pitch){return abs(frac(x/pitch+.5)-.5)*pitch;}
            half4 frag(Out i):SV_Target {
                float2 p=i.p;
                float r=length(p);
                float a=atan2(p.x,p.y+.00001);
                float aa=max(.0001,max(fwidth(p.x),fwidth(p.y)));
                float detail=1-smoothstep(.037,.112,aa);
                float2 q=abs(frac(p*.5)-.5)*2.;
                float edge=min(1.-max(q.x,q.y),(1.906-q.x-q.y)*.707);
                float seam=.17*stripe(edge-.033,.004,aa)-.59*stripe(edge,.012,aa);
                float bolt=stripe(length(q-.884),.012,aa);
                float2 rail=abs(abs(frac(p/16.+.5)-.5)*16.-float2(3.83,5.86));
                float side=min(rail.x,rail.y);
                float along=rail.x<rail.y?p.y:p.x;
                half3 col=_Base*(.56+.75*exp(-.018*r*r)+detail*(seam+.4*bolt));
                col=lerp(col,col*.40,stripe(side,.335,aa)*detail);
                col+=_Base*detail*stripe(side-.30,.009,aa)*.45;
                float hatch=step(.48,frac((along+.81*side)*6.4))*step(grid(along,3.2),.55);
                col+=_Warning*(.35*detail*hatch*stripe(side,.11,aa));
                col+=_Lamp*detail*.42*stripe(side-.263,.015,aa)*stripe(grid(along-_Time.y*.98,4),.39,aa);
                col+=_Lamp*.12*stripe(r-2.84,.01,aa)+_Lamp*.075*stripe(r-2.52,.012,aa);
                col+=_Warning*.44*stripe(r-2.43,.024,aa)*step(.418,grid(a,1.047198));
                col+=_Lamp*.28*stripe(r-2.71,.047,aa)*stripe(grid(a, .0523599)*r,.008,aa)*detail;
                col+=_Lamp*(1-detail)*stripe(min(grid(p.x,8),grid(p.y,8)),.015,aa)*.015;
                col+=_Lamp*(1-detail)*stripe(r-9.45,.094,aa)*.076;
                return half4(col,1);
            }
            ENDCG
        }
    }
}


