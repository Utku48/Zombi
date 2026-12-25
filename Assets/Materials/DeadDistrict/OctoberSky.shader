Shader "Dead District/October Sky" {
 Properties {
   _MainTex("Clouds", 2D)="grey"{}
   _SunDir("Sun direction", Vector)=(0.5,0.4,0.5,0)
 }
 SubShader {
   Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
   Cull Off ZWrite Off
   Pass {
     CGPROGRAM
     #pragma vertex vert
     #pragma fragment frag
     #include "UnityCG.cginc"
     sampler2D _MainTex;
     float4 _SunDir;
     struct data {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
     data vert(appdata_base v) {
       data o;
       o.pos=UnityObjectToClipPos(v.vertex);
       o.dir=v.vertex.xyz;
       return o;
     }
     half4 frag(data i):SV_Target {
       float3 v=normalize(i.dir);
       float h=saturate(v.y);
       float s=saturate(dot(v,normalize(_SunDir.xyz)));
       float2 t=v.xz/(h+.085)*float2(.12,.19);
       half cirrus=tex2D(_MainTex,t).g*.76+tex2D(_MainTex,t*2.89).g*.24;
       half cloud=smoothstep(.485,.69,cirrus)*smoothstep(.0,.18,h);
       half3 sky=lerp(half3(.86,.64,.46), half3(.135,.328,.465), smoothstep(0,.6,pow(h,.72)));
       sky=lerp(sky,half3(.84,.725,.58),cloud*.78);
       sky+=half3(.42,.235,.095)*pow(s,8)+half3(.66,.43,.19)*pow(s,100);
       sky+=smoothstep(.99952,.99979,s)*1.2;
       return half4(sky,1);
     }
     ENDCG
   }
 }
}