Shader "Mobile/Bumped Specular" {
Properties {
	_Shininess ("Shininess", Range (0.03, 1)) = 0.078125
	_MainTex ("Base (RGB) Gloss (A)", 2D) = "white" {}
	_BumpMap ("Normalmap", 2D) = "bump" {}
}
SubShader {
	Tags { "RenderType" = "Opaque" }
	LOD 250

	Pass {
		Tags { "LightMode" = "ForwardBase" }
		CGPROGRAM
		#pragma vertex vert
		#pragma fragment frag
		#pragma multi_compile_fog
		#pragma target 3.0

		#include "UndeadRemasterLighting.cginc"

		sampler2D _MainTex;
		float4 _MainTex_ST;
		sampler2D _BumpMap;
		half _Shininess;

		struct appdata
		{
			float4 vertex : POSITION;
			float3 normal : NORMAL;
			float4 tangent : TANGENT;
			float2 uv : TEXCOORD0;
		};

		struct v2f
		{
			float4 pos : SV_POSITION;
			float2 uv : TEXCOORD0;
			half3 tSpace0 : TEXCOORD1;
			half3 tSpace1 : TEXCOORD2;
			half3 tSpace2 : TEXCOORD3;
			float3 worldPos : TEXCOORD4;
			UNITY_FOG_COORDS(5)
		};

		v2f vert(appdata v)
		{
			v2f o;
			o.pos = UnityObjectToClipPos(v.vertex);
			o.uv = TRANSFORM_TEX(v.uv, _MainTex);
			o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;

			half3 wNormal = UnityObjectToWorldNormal(v.normal);
			half3 wTangent = UnityObjectToWorldDir(v.tangent.xyz);
			half tangentSign = v.tangent.w * unity_WorldTransformParams.w;
			half3 wBitangent = cross(wNormal, wTangent) * tangentSign;

			o.tSpace0 = half3(wTangent.x, wBitangent.x, wNormal.x);
			o.tSpace1 = half3(wTangent.y, wBitangent.y, wNormal.y);
			o.tSpace2 = half3(wTangent.z, wBitangent.z, wNormal.z);
			UNITY_TRANSFER_FOG(o, o.pos);
			return o;
		}

		fixed4 frag(v2f i) : SV_Target
		{
			half4 tex = tex2D(_MainTex, i.uv);
			half3 tNormal = UnpackNormal(tex2D(_BumpMap, i.uv));
			half3 wNormal = half3(
				dot(i.tSpace0, tNormal),
				dot(i.tSpace1, tNormal),
				dot(i.tSpace2, tNormal)
			);
			half3 viewDir = _WorldSpaceCameraPos.xyz - i.worldPos;
			half gloss = saturate(tex.a + 0.25h);
			half3 col = ComputeRemasterCharacterLighting(tex.rgb, wNormal, viewDir, gloss, 1.0h);
			UNITY_APPLY_FOG(i.fogCoord, col);
			return fixed4(col, 1.0);
		}
		ENDCG
	}

	Pass {
		Name "ShadowCaster"
		Tags { "LightMode" = "ShadowCaster" }
		ZWrite On
		ZTest LEqual
		ColorMask 0

		CGPROGRAM
		#pragma vertex vertShadow
		#pragma fragment fragShadow
		#pragma multi_compile_shadowcaster
		#include "UnityCG.cginc"

		struct v2fShadow
		{
			V2F_SHADOW_CASTER;
		};

		v2fShadow vertShadow(appdata_base v)
		{
			v2fShadow o;
			TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
			return o;
		}

		fixed4 fragShadow(v2fShadow i) : SV_Target
		{
			SHADOW_CASTER_FRAGMENT(i)
		}
		ENDCG
	}
}
FallBack "Mobile/VertexLit"
}
