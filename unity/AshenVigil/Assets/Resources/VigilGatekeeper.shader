Shader "AshenVigil/GatekeeperBurialSurface"
{
    Properties
    {
        _Color("Burial pigment",Color)=(.4,.25,.2,1)
        _Glow("Mana veins",Color)=(0,0,0,1)
        _Flesh("Sinew",Range(0,1))=0
        _Molten("Molten fissures",Range(0,1))=0
        _Ivory("Excavated bone",Range(0,1))=0
        _Dissolve("Evaporation",Range(0,1))=0
        _Cavity("Baked cavity",2D)="white"{}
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
            float4 _Color,_Glow;float _Flesh,_Dissolve,_Molten,_Ivory;sampler2D _Cavity;
            struct app {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
            struct vary {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float3 local:TEXCOORD2;float2 uv:TEXCOORD3;};
            vary vert(app v){vary o;o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.normal=UnityObjectToWorldNormal(v.normal);o.local=v.vertex.xyz;o.uv=v.uv;return o;}
            float hash(float3 p){return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453);}
            float noise(float3 p)
            {
                float3 c=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(lerp(hash(c),hash(c+float3(1,0,0)),f.x),lerp(hash(c+float3(0,1,0)),hash(c+float3(1,1,0)),f.x),f.y),lerp(lerp(hash(c+float3(0,0,1)),hash(c+float3(1,0,1)),f.x),lerp(hash(c+float3(0,1,1)),hash(c+1),f.x),f.y),f.z);
            }
            float grain(float3 p){return noise(p)*.6+noise(p*3.2)*.27+noise(p*9.7)*.13;}
            fixed4 frag(vary i):SV_Target
            {
                float3 p=i.local*13;float g=grain(p),d=noise(i.local*5.3)*.72+noise(i.local*19.1)*.28;
                clip(d-_Dissolve*1.04);
                float3 n=normalize(i.normal),v=normalize(_WorldSpaceCameraPos.xyz-i.world);if(dot(n,v)<0)n=-n;
                float3 gradient=float3(grain(p+float3(.06,0,0))-g,grain(p+float3(0,.06,0))-g,grain(p+float3(0,0,.06))-g);
                n=normalize(n-(gradient-n*dot(n,gradient))*4);
                float veins=pow(1-abs(sin(i.local.y*47+noise(i.local*8)*12)),12);
                float pits=smoothstep(.26,.50,g),stain=noise(i.local*4);
                float3 pigment=_Color.rgb*(.42+.8*g)*lerp(.48,1,pits);
                pigment=lerp(pigment,pigment*float3(.30,.12,.12),pow(1-stain,3)*.75+veins*_Flesh*.3);
                float3 light=normalize(float3(-.5,1,-.7)),fill=normalize(float3(.7,.2,-.7));
                float lambert=saturate(dot(n,light)),rim=pow(1-saturate(dot(n,v)),3);
                float spec=pow(saturate(dot(n,normalize(light+v))),lerp(30,68,_Flesh));
                float3 result=pigment*(float3(.20,.22,.28)+lambert*float3(1.25,.95,.78)+saturate(dot(n,fill))*float3(.26,.30,.4));
                result+=rim*float3(.18,.21,.27)+spec*lerp(.08,.28,_Flesh);
                result=lerp(result,_Color.rgb*(.38+lambert*.65+rim*.15)*(.75+g*.4),_Ivory);
                result*=lerp(.40,1,tex2D(_Cavity,i.uv).r);
                result+=_Glow.rgb*(rim*.8+veins*.9+.06);
                float fissure=1-smoothstep(.015,.065,abs(noise(i.local*7.2)-.5));
                result+=_Molten*float3(2.4,.48,.025)*(fissure+rim*.4);
                result+=float3(1,.27,.04)*step(d,_Dissolve*1.04+.04)*step(.01,_Dissolve)*2;
                return float4(result,1);
            }
            ENDCG
        }
    }
}
