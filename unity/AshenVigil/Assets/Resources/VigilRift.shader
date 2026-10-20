Shader "AshenVigil/DimensionalRift"
{
 Properties { _Color("Rift tint",Color)=(.35,.12,1,1) }
 SubShader { Tags {"Queue"="Transparent+30"} Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Color;
 struct v {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 // The shared solid sprite is a one-pixel subrect; use local geometry, not atlas UVs.
 v vert(appdata_base a){v o;o.pos=UnityObjectToClipPos(a.vertex);o.uv=a.vertex.xy*100+.5;return o;}
 fixed4 frag(v i):SV_Target {
 float2 p=i.uv*2-1;float r=length(p),a=atan2(p.y,p.x);
 float edge=.70+.025*sin(a*9+_Time.y*4)+.012*sin(a*19-_Time.y*7);
 float ring=exp(-abs(r-edge)*65),vortex=pow(saturate(sin(a*4-r*24+_Time.y*5)),10)*.2;
 float alpha=saturate((1-r)*10)*_Color.a;
 return float4(_Color.rgb*(ring*3+vortex)+float3(.008,.004,.025),alpha);
 }
 ENDCG } }
}
