Shader "AshenVigil/FlowingLava"
{
 SubShader { Tags {"Queue"="Transparent"} Cull Off ZWrite Off
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct v {float4 pos:SV_POSITION;float2 world:TEXCOORD0;float2 uv:TEXCOORD1;};
 v vert(appdata_base a){v o;float4 w=mul(unity_ObjectToWorld,a.vertex);o.uv=a.vertex.xy*100+.5;w.y+=sin(w.x*8+_Time.y*2)*.025*step(.9,o.uv.y);o.pos=mul(UNITY_MATRIX_VP,w);o.world=w.xy;return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 fixed4 frag(v i):SV_Target {
 float2 p=i.world*4+float2(_Time.y*.13,-_Time.y*.08);
 float n=noise(p+noise(p*2)*1.4),crack=1-smoothstep(.02,.11,abs(n-.5));
 float crust=noise(p*9)*.2;float3 col=lerp(float3(.045,.012,.008)+crust*.14,float3(1.8,.36,.015),crack);
 col+=float3(1.4,.65,.08)*pow(saturate(i.uv.y),55);return float4(col,1);
 }
 ENDCG } }
}
