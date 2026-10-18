Shader "AshenVigil/SculptedCharacter"
{
    Properties
    {
        _Color ("Surface",Color)=(0.6,0.65,0.7,1)
        _Metal ("Metal",Range(0,1))=0
        _Mail ("Chainmail",Range(0,1))=0
        _Glow ("Spectral glow",Color)=(0,0,0,1)
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Opaque"}
        Cull Off ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color,_Glow; float _Metal,_Mail;
            struct input {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
            struct vary {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;};
            vary vert(input v){vary o;o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.normal=UnityObjectToWorldNormal(v.normal);o.uv=v.uv;return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 f=frac(p);f=f*f*(3-2*f);float2 c=floor(p);return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);}
            fixed4 frag(vary i):SV_Target
            {
                float3 n=normalize(i.normal),v=normalize(_WorldSpaceCameraPos.xyz-i.world);
                if(dot(n,v)<0)n=-n;
                float3 key=normalize(float3(-.6,1,-.8)),fill=normalize(float3(.8,.4,-.5));
                float grain=hash(floor(i.uv*180));
                float scratch=pow(saturate(sin(i.uv.y*420+i.uv.x*13)),32)*.06;
                float2 mailUV=i.uv*float2(26,48);mailUV.x+=fmod(floor(mailUV.y),2)*.5;
                float ring=abs(length((frac(mailUV)-.5)*float2(1,1.15))-.31);
                float mailShade=lerp(.35,1,smoothstep(.045,.09,ring));
                float weave=lerp(1,mailShade,_Mail);
                float lambert=saturate(dot(n,key)),second=saturate(dot(n,fill));
                float spec=pow(saturate(dot(n,normalize(key+v))),lerp(22,95,_Metal));
                float fresnel=pow(1-saturate(dot(n,v)),3);
                float wear=noise(i.uv*float2(19,12));
                float3 base=_Color.rgb*(.63+.20*wear+.17*grain-scratch)*weave;
                float3 lit=base*(float3(.20,.23,.28)+lambert*float3(1.1,1.03,.89)+second*float3(.29,.34,.42));
                lit+=spec*lerp(.055,.65,_Metal)*float3(1,.95,.83)*(.6+.4*wear);
                lit+=fresnel*float3(.24,.32,.40)*(.2+.55*_Metal);
                lit+=_Glow.rgb*(.22+fresnel*1.8);
                return float4(lit,1);
            }
            ENDCG
        }
    }
}
