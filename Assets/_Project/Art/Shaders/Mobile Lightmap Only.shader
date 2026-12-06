Shader "Mobile/Legacy/Lightmap/Lightmap Only" {
Properties {
	_MainTex ("Base (RGB)", 2D) = "white" {}
	_LightMap ("Lightmap (RGB)", 2D) = "white" {}
	_BumpMap ("Normalmap", 2D) = "bump" {}
	_BumpScale ("Normal Scale", Range(0, 2)) = 1.0
}
SubShader {
	Tags { "RenderType" = "Opaque" }
	LOD 100

	Pass {
		Name "BASE"
		Tags { "LightMode" = "ForwardBase" }
		CGPROGRAM
		#pragma vertex vert
		#pragma fragment frag
		#pragma multi_compile_fwdbase
		#pragma multi_compile_fog
		#pragma target 3.0

		#include "UnityCG.cginc"
		#include "AutoLight.cginc"

		sampler2D _MainTex;
		float4 _MainTex_ST;
		sampler2D _LightMap;
		float4 _LightMap_ST;
		sampler2D _BumpMap;
		half _BumpScale;
		half _RemasterStrength;

		struct appdata
		{
			float4 vertex : POSITION;
			float2 uv0 : TEXCOORD0;
			float2 uv1 : TEXCOORD1;
		};

		struct v2f
		{
			float4 pos : SV_POSITION;
			float2 uv0 : TEXCOORD0;
			float2 uv1 : TEXCOORD1;
			UNITY_FOG_COORDS(2)
			SHADOW_COORDS(3)
		};

		v2f vert(appdata v)
		{
			v2f o;
			o.pos = UnityObjectToClipPos(v.vertex);
			o.uv0 = TRANSFORM_TEX(v.uv0, _MainTex);
			o.uv1 = TRANSFORM_TEX(v.uv1, _LightMap);
			UNITY_TRANSFER_FOG(o, o.pos);
			TRANSFER_SHADOW(o);
			return o;
		}

		fixed4 frag(v2f i) : SV_Target
		{
			half3 albedo = tex2D(_MainTex, i.uv0).rgb;
			half3 lm = tex2D(_LightMap, i.uv1).rgb;
			half3 classicCol = albedo * lm;

			half remaster = saturate(_RemasterStrength);
			if (remaster <= 0.001h)
			{
				return fixed4(classicCol, 1.0);
			}

			// True tangent-space normal map relief (cobblestone/masonry depth) + subtle specular glint + soft Metal shadows
			half lmLum = dot(lm, half3(0.299h, 0.587h, 0.114h));
			half3 tNorm = UnpackNormal(tex2D(_BumpMap, i.uv0));
			tNorm.xy *= _BumpScale;
			half3 lightTangent = normalize(half3(0.46h, 0.52h, 0.72h));
			half bumpNdotL = dot(normalize(tNorm), lightTangent);
			// Normalized around flat normal dot(0,0,1 . lightTangent) = 0.72 so overall brightness stays faithful
			half bumpRelief = clamp(1.0h + (bumpNdotL - 0.72h) * 0.78h * saturate(lmLum * 1.4h + 0.25h), 0.78h, 1.24h);
			half stoneSheen = pow(saturate(bumpNdotL), 16.0h) * 0.08h * saturate(lmLum * 1.5h);

			half3 cleanGrade = lerp(half3(0.97h, 0.99h, 1.04h), half3(1.06h, 1.04h, 1.00h), saturate(lmLum * 1.25h));
			fixed shadowAtten = SHADOW_ATTENUATION(i);
			half3 shadowTint = lerp(half3(0.68h, 0.71h, 0.78h), half3(1.0h, 1.0h, 1.0h), shadowAtten);
			half3 remasterCol = classicCol * cleanGrade * (1.03h * bumpRelief) * shadowTint + half3(1.0h, 0.96h, 0.88h) * (stoneSheen * shadowAtten);

			half3 col = lerp(classicCol, remasterCol, remaster);
			UNITY_APPLY_FOG(i.fogCoord, col);
			return fixed4(col, 1.0);
		}
		ENDCG
	}
}
}
