Shader "Custom/CosmicNebulaBackground"
{
    Properties
    {
        _TimeScale  ("Speed",          Float) = 0.038
        _NoiseScale ("Nebula Scale",   Float) = 2.2
        _Brightness ("Brightness",     Float) = 0.22
        _NebulaStr  ("Nebula Strength",Float) = 0.18
    }
    SubShader
    {
        Tags{"Queue"="Background""IgnoreProjector"="True"}
        Blend One Zero
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct a2v{float4 v:POSITION;float2 u:TEXCOORD0;};
            struct v2f{float4 p:SV_POSITION;float2 u:TEXCOORD0;};
            float _TimeScale,_NoiseScale,_Brightness,_NebulaStr;

            float2 h2(float2 p){p=float2(dot(p,float2(127.1,311.7)),dot(p,float2(269.5,183.3)));return frac(sin(p)*43758.5453)*2-1;}
            float h1(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float vn(float2 p){float2 i=floor(p),f=frac(p),u=f*f*(3-2*f);
                return lerp(lerp(dot(h2(i),f),dot(h2(i+float2(1,0)),f-float2(1,0)),u.x),
                            lerp(dot(h2(i+float2(0,1)),f-float2(0,1)),dot(h2(i+float2(1,1)),f-float2(1,1)),u.x),u.y);}
            float fbm(float2 p){float v=0,a=.5,fr=1;[unroll]for(int i=0;i<5;i++){v+=a*vn(p*fr);a*=.5;fr*=1.95;p=float2(p.x*.8-p.y*.6,p.x*.6+p.y*.8);}return v;}

            v2f vert(a2v v){v2f o;o.p=UnityObjectToClipPos(v.v);o.u=v.u;return o;}

            fixed4 frag(v2f i):SV_Target
            {
                float2 uv=i.u;
                float t=_Time.y*_TimeScale;
                float2 nuv=float2(uv.x*1.778,uv.y)*_NoiseScale;

                // Domain-warped FBM for subtle nebula
                float2 q=float2(fbm(nuv+t*.3),fbm(nuv+float2(5.2,1.3)+t*.25));
                float2 r=float2(fbm(nuv+4*q+float2(1.7,9.2)+t*.15),fbm(nuv+4*q+float2(8.3,2.8)+t*.12));
                float f=fbm(nuv+4*r+t*.10);
                float ft=saturate(f*.5+.5);

                // Near-black base — space should feel DEEP
                float3 col=float3(0.0015,0.001,0.012);

                // Nebula: only in strongest FBM peaks, very dark colours
                float3 nA=float3(0.28,0.03,0.55);
                float3 nB=float3(0.03,0.35,0.60);
                float3 nC=float3(0.60,0.35,0.02);
                float3 nebula=lerp(lerp(nA,nB,smoothstep(.3,.6,ft)),nC,smoothstep(.6,.9,ft));
                float mask=smoothstep(0.50,0.80,ft)*_NebulaStr;
                col=lerp(col,nebula*0.45,mask);

                // Breathing glow
                col*=0.92+0.08*sin(t*.55+uv.x*1.1+uv.y*1.7);

                // ── Stars: TINY, sharp, spaced out ─────────────────────
                // Layer 1 – scattered bright stars (few, crisp)
                {float2 su=uv*65;float2 sc=floor(su),sf=frac(su);
                 float2 sp=h2(sc)*.45+.5;float d=length(sf-sp);
                 float s=smoothstep(0.022,0.0,d); // tiny
                 float tw=.55+.45*sin(_Time.y*(1.5+h1(sc)*3.5)+h1(sc+float2(3,5))*6.28);
                 s*=tw;
                 // Only ~55% of cells have a star
                 s*=step(0.45,h1(sc+float2(7.1,2.3)));
                 float hv=h1(sc+float2(13,7));
                 float3 sc2=lerp(float3(1,1,1),lerp(float3(.8,.85,1),float3(1,.95,.65),hv),.45);
                 float gl=smoothstep(0.10,0,d)*.3*tw*step(0.45,h1(sc+float2(7.1,2.3)));
                 col+=s*sc2*3.0+gl*sc2*.5;}

                // Layer 2 – very fine micro stars  
                {float2 mu=uv*190;float2 mc=floor(mu),mf=frac(mu);
                 float2 mp=h2(mc+float2(43,17))*.45+.5;
                 float md=length(mf-mp);
                 float ms=smoothstep(0.018,0,md);
                 ms*=step(0.68,h1(mc+float2(7,3)));// sparse
                 col+=ms*float3(.82,.86,1)*0.85;}

                // Subtle glow centers (very faint)
                {float2 g0=float2(.25,.65),g1=float2(.75,.38),g2=float2(.5,.82);
                 float3 gc0=nA,gc1=nB,gc2=nC;
                 col+=exp(-length(uv-g0)*6)*(.3+.3*sin(t*.52))*0.12*gc0;
                 col+=exp(-length(uv-g1)*7)*(.3+.3*sin(t*.43+2.1))*0.10*gc1;
                 col+=exp(-length(uv-g2)*8)*(.3+.3*sin(t*.65+4.2))*0.08*gc2;}

                // Vignette – heavy edges to focus attention centre
                float2 vig=uv*2-1;
                col*=1-saturate(dot(vig,vig)*.55);

                col*=_Brightness;
                return fixed4(col,1);
            }
            ENDCG
        }
    }
    FallBack Off
}
