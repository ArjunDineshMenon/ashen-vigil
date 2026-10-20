Shader "AshenVigil/ImportedArmor"
{
    Properties { _MainTex("Original armor texture",2D)="white"{} _Glow("Dodge aura",Color)=(0,0,0,0) _Ward("Cinderward silver",Range(0,1))=0 }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Opaque"}
        Cull Back ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;float4 _Glow;float _Ward;
            struct appdata{float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
            struct v2f{float4 vertex:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;};
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.normal=UnityObjectToWorldNormal(v.normal);o.uv=v.uv;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float3 n=normalize(i.normal),v=normalize(_WorldSpaceCameraPos.xyz-i.world),l=normalize(float3(-.6,1,-.7));
                float3 color=tex2D(_MainTex,i.uv).rgb;
                color=lerp(color,dot(color,float3(.3,.6,.1))*float3(.8,1.1,1.35)+.035,_Ward*.7);
                float light=saturate(dot(n,l)),fill=saturate(dot(n,normalize(float3(.8,.2,-1))));
                float metal=saturate((color.b+color.g-color.r)*2),spec=pow(saturate(dot(n,normalize(l+v))),40);
                float rim=pow(1-saturate(dot(n,v)),3);
                color*=float3(.33,.37,.43)+light*float3(.9,.84,.73)+fill*float3(.17,.21,.27);
                color+=spec*(.13+metal*.4)*float3(.85,.90,1)+rim*float3(.06,.09,.13);
                color+=_Glow.rgb*(.15+rim*1.7);
                return float4(color,1);
            }
            ENDCG
        }
    }
}
