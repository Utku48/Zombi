Shader "Dead District/Sunlit Facets" {
 Properties {
   _MainTex ("Surface grain", 2D) = "gray" {}
   _Tint ("Tint", Color) = (1,1,1,1)
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Tags {"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "AutoLight.cginc"
   sampler2D _MainTex;
   fixed4 _Tint;
   struct app {
     float4 vertex:POSITION;
     float3 normal:NORMAL;
     fixed4 color:COLOR;
     UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct data {
     float4 pos:SV_POSITION;
     float3 world:TEXCOORD0;
     half3 norm:TEXCOORD1;
     half4 col:COLOR;
     SHADOW_COORDS(2)
     UNITY_FOG_COORDS(3)
   };
   data vert(app v) {
     UNITY_SETUP_INSTANCE_ID(v);
     data o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.norm=UnityObjectToWorldNormal(v.normal);
     o.col=v.color;
     #ifndef UNITY_COLORSPACE_GAMMA
       o.col.rgb=GammaToLinearSpace(v.color.rgb);
     #endif
     TRANSFER_SHADOW(o);
     UNITY_TRANSFER_FOG(o,o.pos);
     return o;
   }
   half4 frag(data i):SV_Target {
     half3 n=normalize(i.norm);
     half sun=saturate(dot(n,_WorldSpaceLightPos0.xyz));
     half sh=SHADOW_ATTENUATION(i);
     half3 ambient=lerp(unity_AmbientEquator.rgb, unity_AmbientSky.rgb, saturate(n.y));
     ambient=lerp(ambient,unity_AmbientGround.rgb,saturate(-n.y));
     float2 p=i.world.xz+i.world.y*float2(.62,.83);
     half2 dust=tex2D(_MainTex,p*.105).rg-.5;
     half weather=tex2D(_MainTex,p*float2(.163,.063)).g;
     half foot=saturate(1-i.world.y*.89)*(1-abs(n.y));
     half paint=1+dot(dust,half2(.169,.318))+.14*(weather-.5);
     paint*=1-foot*(.1+.4*saturate(.975-weather*1.4));
     paint*=1-.119*saturate((dust.g+weather-.866)*4.8);
     half3 baseColor=i.col.rgb*_Tint.rgb;
     half3 rgb=baseColor*paint*(ambient+_LightColor0.rgb*sun*sh);
     rgb=lerp(rgb,baseColor*1.55h,1-i.col.a);
     half4 col=half4(rgb,1);
     UNITY_APPLY_FOG(i.fogCoord,col);
     return col;
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
 Fallback "Diffuse"
}