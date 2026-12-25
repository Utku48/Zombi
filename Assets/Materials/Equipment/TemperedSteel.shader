Shader "Dead District/Tempered Steel" {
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
     half3 v=normalize(_WorldSpaceCameraPos.xyz-i.world);
     half3 halfDir=normalize(v+_WorldSpaceLightPos0.xyz);
     half highlight=pow(saturate(dot(n,halfDir)),42.0h)*sh;
     half rim=pow(1-saturate(dot(v,n)),3.0h);
     half3 baseColor=i.col.rgb*_Tint.rgb;
     half3 rgb=baseColor*(ambient+_LightColor0.rgb*sun*sh);
     rgb+=(highlight*_LightColor0.rgb*.82h+rim*half3(.22,.28,.37)) * saturate(i.col.r*2.3);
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