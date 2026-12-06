Shader "Mobile/VertexLit (Only Directional Lights)" {
Properties {
	_MainTex ("Base (RGB)", 2D) = "white" {}
	_BumpMap ("Normalmap", 2D) = "bump" {}
	_BumpScale ("Normal Scale", Range(0, 2)) = 0.85
}
SubShader {
	Tags { "RenderType" = "Opaque" }
	LOD 200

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
		half _BumpScale;

		struct appdata
		{
			float4 vertex : POSITION;
			float3 normal : NORMAL;
			float2 uv : TEXCOORD0;
		};

		struct v2f
		{
			float4 pos : SV_POSITION;
			float2 uv : TEXCOORD0;
			half3 worldNormal : TEXCOORD1;
			float3 worldPos : TEXCOORD2;
			UNITY_FOG_COORDS(3)
		};

		v2f vert(appdata v)
		{
			v2f o;
			o.pos = UnityObjectToClipPos(v.vertex);
			o.uv = TRANSFORM_TEX(v.uv, _MainTex);
			o.worldNormal = UnityObjectToWorldNormal(v.normal);
			o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
			UNITY_TRANSFER_FOG(o, o.pos);
			return o;
		}

		fixed4 frag(v2f i) : SV_Target
		{
			half3 albedo = tex2D(_MainTex, i.uv).rgb;
			half3 wNormal = i.worldNormal;
			if (_RemasterStrength > 0.001h)
			{
				half3 tNormal = UnpackNormal(tex2D(_BumpMap, i.uv));
				wNormal = PerturbNormalCotangent(wNormal, i.worldPos, i.uv, tNormal, _BumpScale * saturate(_RemasterStrength));
			}
			half3 viewDir = _WorldSpaceCameraPos.xyz - i.worldPos;
			half3 col = ComputeRemasterCharacterLighting(albedo, wNormal, viewDir, 0.0h, 0.0h);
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
}
