Shader "Hidden/UndeadRemasterPostFX" {
Properties {
	_MainTex ("Source", 2D) = "white" {}
}
SubShader {
	ZTest Always
	Cull Off
	ZWrite Off
	Fog { Mode Off }

	CGINCLUDE
	#include "UnityCG.cginc"

	sampler2D _MainTex;
	float4 _MainTex_TexelSize;
	sampler2D _BloomTex;

	// x = threshold, y = softKnee, z = intensity, w = clampMax
	half4 _BloomParams;
	// x = sharpenStrength, y = vibrance, z = highlightKnee, w = vignetteStrength
	half4 _GradeParams;
	half _BlurOffset;

	struct v2f_simple
	{
		float4 pos : SV_POSITION;
		float2 uv : TEXCOORD0;
	};

	struct v2f_composite
	{
		float4 pos : SV_POSITION;
		float2 uv : TEXCOORD0;
		float2 uvBloom : TEXCOORD1;
	};

	v2f_simple vertSimple(appdata_img v)
	{
		v2f_simple o;
		o.pos = UnityObjectToClipPos(v.vertex);
		o.uv = v.texcoord.xy;
		return o;
	}

	v2f_composite vertComposite(appdata_img v)
	{
		v2f_composite o;
		o.pos = UnityObjectToClipPos(v.vertex);
		o.uv = v.texcoord.xy;
		o.uvBloom = v.texcoord.xy;
		#if UNITY_UV_STARTS_AT_TOP
		if (_MainTex_TexelSize.y < 0.0)
		{
			o.uvBloom.y = 1.0 - o.uvBloom.y;
		}
		#endif
		return o;
	}

	// Pass 0: 4-tap box downsample + soft-knee bright-pass filter (max-channel catches fiery/electric spells)
	fixed4 fragPrefilter(v2f_simple i) : SV_Target
	{
		float2 d = _MainTex_TexelSize.xy * 0.5;
		half3 c0 = tex2D(_MainTex, i.uv + float2(-d.x, -d.y)).rgb;
		half3 c1 = tex2D(_MainTex, i.uv + float2( d.x, -d.y)).rgb;
		half3 c2 = tex2D(_MainTex, i.uv + float2(-d.x,  d.y)).rgb;
		half3 c3 = tex2D(_MainTex, i.uv + float2( d.x,  d.y)).rgb;
		half3 c = (c0 + c1 + c2 + c3) * 0.25h;

		half br = max(c.r, max(c.g, c.b));
		half threshold = _BloomParams.x;
		half knee = _BloomParams.y;
		half soft = clamp(br - threshold + knee, 0.0h, 2.0h * knee);
		soft = (soft * soft) / (4.0h * knee + 1e-4h);
		half contrib = max(soft, br - threshold) / max(br, 1e-4h);
		half3 bloom = min(c * contrib, _BloomParams.w);
		return fixed4(bloom, 1.0);
	}

	// Pass 1: Dual-Filter Kawase downsample (5 taps)
	fixed4 fragBlurDown(v2f_simple i) : SV_Target
	{
		float2 hp = _MainTex_TexelSize.xy * _BlurOffset;
		half3 sum = tex2D(_MainTex, i.uv).rgb * 4.0h;
		sum += tex2D(_MainTex, i.uv - hp).rgb;
		sum += tex2D(_MainTex, i.uv + hp).rgb;
		sum += tex2D(_MainTex, i.uv + float2(hp.x, -hp.y)).rgb;
		sum += tex2D(_MainTex, i.uv - float2(hp.x, -hp.y)).rgb;
		return fixed4(sum * 0.125h, 1.0);
	}

	// Pass 2: Dual-Filter Kawase upsample (8-tap tent filter for smooth banding-free glow)
	fixed4 fragBlurUp(v2f_simple i) : SV_Target
	{
		float2 hp = _MainTex_TexelSize.xy * _BlurOffset;
		half3 sum = tex2D(_MainTex, i.uv + float2(-hp.x * 2.0, 0.0)).rgb;
		sum += tex2D(_MainTex, i.uv + float2( hp.x * 2.0, 0.0)).rgb;
		sum += tex2D(_MainTex, i.uv + float2(0.0,  hp.y * 2.0)).rgb;
		sum += tex2D(_MainTex, i.uv + float2(0.0, -hp.y * 2.0)).rgb;
		sum += tex2D(_MainTex, i.uv + float2(-hp.x,  hp.y)).rgb * 2.0h;
		sum += tex2D(_MainTex, i.uv + float2( hp.x,  hp.y)).rgb * 2.0h;
		sum += tex2D(_MainTex, i.uv + float2(-hp.x, -hp.y)).rgb * 2.0h;
		sum += tex2D(_MainTex, i.uv + float2( hp.x, -hp.y)).rgb * 2.0h;
		return fixed4(sum * (1.0h / 12.0h), 1.0);
	}

	// Pass 3: Bright & Crisp Composite (CAS Sharpening + Luminous Bloom + Brightness-Preserving Soft Shoulder + Smart Vibrance)
	fixed4 fragComposite(v2f_composite i) : SV_Target
	{
		half3 c = tex2D(_MainTex, i.uv).rgb;

		// 1. Contrast-Adaptive Sharpening (clamped strictly to local min/max -> crisp detail, zero white halos)
		half sharpen = _GradeParams.x;
		if (sharpen > 0.001h)
		{
			float2 ts = abs(_MainTex_TexelSize.xy);
			half3 n = tex2D(_MainTex, i.uv + float2(0.0, ts.y)).rgb;
			half3 s = tex2D(_MainTex, i.uv - float2(0.0, ts.y)).rgb;
			half3 e = tex2D(_MainTex, i.uv + float2(ts.x, 0.0)).rgb;
			half3 w = tex2D(_MainTex, i.uv - float2(ts.x, 0.0)).rgb;

			half3 minRGB = min(c, min(min(n, s), min(e, w)));
			half3 maxRGB = max(c, max(max(n, s), max(e, w)));

			half3 amp = saturate(min(minRGB, 1.0h - maxRGB) / max(maxRGB, 1e-4h));
			half3 weight = -0.19h * sharpen * sqrt(amp);
			half3 sharpCol = (c + (n + s + e + w) * weight) / max(1.0h + 4.0h * weight, 0.25h);
			c = clamp(sharpCol, minRGB, maxRGB);
		}

		// 2. Additive luminous bloom on blades, skills, fire, lightning, and highlights
		half3 bloom = tex2D(_BloomTex, i.uvBloom).rgb;
		c += bloom * _BloomParams.z;

		// 3. Brightness-preserving C1 soft highlight rolloff (ZERO darkening of shadows or midtones!)
		half knee = _GradeParams.z;
		half headroom = max(1.0h - knee, 0.05h);
		half3 over = max(c - knee, 0.0h);
		c = min(c, knee) + headroom * (over / (headroom + over));

		// 4. Smart vibrance + gentle crisp clarity (richer vivid colors without dulling brightness)
		half luma = dot(c, half3(0.299h, 0.587h, 0.114h));
		half maxC = max(c.r, max(c.g, c.b));
		half minC = min(c.r, min(c.g, c.b));
		half sat = maxC - minC;
		c = saturate(lerp(luma.xxx, c, 1.0h + _GradeParams.y * (1.0h - sat)) * 1.03h);

		// 5. Optional vignette (0.0 by default so screen edges stay bright & open)
		half vigStrength = _GradeParams.w;
		if (vigStrength > 0.001h)
		{
			half2 d = (i.uv - 0.5h) * half2(1.12h, 1.0h);
			half vig = 1.0h - smoothstep(0.32h, 0.95h, dot(d, d) * 1.45h) * vigStrength;
			c *= vig;
		}

		return fixed4(c, 1.0);
	}
	ENDCG

	Pass
	{
		Name "Prefilter"
		CGPROGRAM
		#pragma vertex vertSimple
		#pragma fragment fragPrefilter
		#pragma target 3.0
		ENDCG
	}

	Pass
	{
		Name "BlurDown"
		CGPROGRAM
		#pragma vertex vertSimple
		#pragma fragment fragBlurDown
		#pragma target 3.0
		ENDCG
	}

	Pass
	{
		Name "BlurUp"
		CGPROGRAM
		#pragma vertex vertSimple
		#pragma fragment fragBlurUp
		#pragma target 3.0
		ENDCG
	}

	Pass
	{
		Name "Composite"
		CGPROGRAM
		#pragma vertex vertComposite
		#pragma fragment fragComposite
		#pragma target 3.0
		ENDCG
	}
}
Fallback Off
}
