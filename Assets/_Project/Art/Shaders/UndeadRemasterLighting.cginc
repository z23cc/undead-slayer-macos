#ifndef UNDEAD_REMASTER_LIGHTING_INCLUDED
#define UNDEAD_REMASTER_LIGHTING_INCLUDED

#include "UnityCG.cginc"

fixed4 _LightColor0;
half _RemasterStrength;
half _HitFlash;

inline half3 SafeNormalizeHalf3(half3 v, half3 fallbackDir)
{
    half lenSq = dot(v, v);
    return lenSq > 1e-6h ? (v * rsqrt(lenSq)) : fallbackDir;
}

// Screen-space cotangent frame normal perturbation (Christian Schuler):
// Works cleanly on ALL meshes including legacy 2012 assets without vertex TANGENT streams.
inline half3 PerturbNormalCotangent(half3 worldNormal, float3 worldPos, float2 uv, half3 tangentNormal, half bumpScale)
{
    half3 N = SafeNormalizeHalf3(worldNormal, half3(0.0h, 1.0h, 0.0h));
    if (bumpScale <= 0.001h)
    {
        return N;
    }
    float3 dp1 = ddx(worldPos);
    float3 dp2 = ddy(worldPos);
    float2 duv1 = ddx(uv);
    float2 duv2 = ddy(uv);

    float3 dp2perp = cross(dp2, (float3)N);
    float3 dp1perp = cross((float3)N, dp1);
    float3 T = dp2perp * duv1.x + dp1perp * duv2.x;
    float3 B = dp2perp * duv1.y + dp1perp * duv2.y;

    float maxLenSq = max(dot(T, T), dot(B, B));
    if (maxLenSq < 1e-10)
    {
        return N;
    }
    float invMax = rsqrt(maxLenSq);
    half3 tVec = (half3)(T * invMax);
    half3 bVec = (half3)(B * invMax);

    half2 tnXY = tangentNormal.xy * bumpScale;
    half tnZ = sqrt(saturate(1.0h - dot(tnXY, tnXY)));
    return SafeNormalizeHalf3(tVec * tnXY.x + bVec * tnXY.y + N * tnZ, N);
}

inline half3 ComputeRemasterCharacterLighting(
    half3 albedo,
    half3 worldNormal,
    half3 worldViewDir,
    half glossOverride,
    half useGlossOverride)
{
    half3 N = SafeNormalizeHalf3(worldNormal, half3(0.0h, 1.0h, 0.0h));
    half3 V = SafeNormalizeHalf3(worldViewDir, half3(0.0h, 0.0h, 1.0h));

    // Classic 2012 Lambert fallback (matches original when HD mode is OFF)
    half3 classicL = SafeNormalizeHalf3(_WorldSpaceLightPos0.xyz, half3(0.0h, 1.0h, 0.0h));
    half classicNdotL = saturate(dot(N, classicL));
    half3 classicCol = albedo * (_LightColor0.rgb * classicNdotL + UNITY_LIGHTMODEL_AMBIENT.rgb);

    half remaster = saturate(_RemasterStrength);
    if (remaster <= 0.001h)
    {
        return lerp(classicCol, half3(1.35h, 1.32h, 1.25h), saturate(_HitFlash));
    }

    // Detect active Directional Light vs no-light showcase scenes (Forge / Pet)
    half lightLum = dot(_LightColor0.rgb, half3(0.299h, 0.587h, 0.114h));
    half hasDirLight = step(0.02h, lightLum);

    half3 studioL = SafeNormalizeHalf3(half3(0.38h, 0.72h, 0.42h) + V * 0.45h, half3(0.0h, 1.0h, 0.0h));
    half3 L = lerp(studioL, classicL, hasDirLight);

    // Preserve bright sunlit arcade energy while keeping warm daylight & cool moonlight color character
    half3 normDirCol = _LightColor0.rgb / max(lightLum, 0.001h);
    half3 dirTint = lerp(half3(1.0h, 0.99h, 0.96h), normDirCol, 0.45h);
    half dirPower = clamp(lightLum, 0.95h, 1.38h);
    half3 dirKeyColor = dirTint * dirPower;

    half3 studioKeyColor = half3(1.08h, 1.05h, 1.00h);
    half3 keyColor = lerp(studioKeyColor, dirKeyColor, hasDirLight);
    half3 keyTint = lerp(half3(1.0h, 0.98h, 0.94h), dirTint, hasDirLight);

    // Bright sculptural wrap diffuse: adds clear 3D form WITHOUT darkening shadow sides into mud
    half NdotL = dot(N, L);
    half directLit = saturate(NdotL);
    half wrapLit = saturate(NdotL * 0.5h + 0.5h);
    half diffuseFactor = directLit * 0.68h + wrapLit * 0.32h;

    // Airy warm-ground / bright-sky hemisphere ambient (keeps full daylight readability)
    half hemi = N.y * 0.5h + 0.5h;
    half3 skyAmb = lerp(half3(0.76h, 0.80h, 0.88h), keyTint * 0.86h, 0.42h);
    half3 groundAmb = half3(0.60h, 0.56h, 0.53h);
    half3 ambient = lerp(groundAmb, skyAmb, hemi);

    // Full-brightness vivid albedo (zero gamma darkening)
    half3 vividAlbedo = albedo * 1.04h;

    // Crisp armor & weapon Blinn-Phong metallic specular highlight
    half texLum = dot(albedo, half3(0.299h, 0.587h, 0.114h));
    half texMax = max(albedo.r, max(albedo.g, albedo.b));
    half texMin = min(albedo.r, min(albedo.g, albedo.b));
    half texSat = texMax - texMin;
    half autoSpecMask = saturate(texLum * 0.95h + 0.18h) * lerp(1.0h, 0.62h, texSat);
    half specMask = lerp(autoSpecMask, glossOverride, useGlossOverride);

    half3 H = SafeNormalizeHalf3(L + V, N);
    half NdotH = saturate(dot(N, H));
    half specPower = pow(NdotH, 22.0h) * 0.46h * specMask * saturate(NdotL * 1.5h + 0.35h);
    half3 specCol = lerp(keyColor, vividAlbedo * keyColor, 0.32h) * specPower;

    // Luminous Fresnel silhouette rim light so heroes, armor, and bosses pop sharply
    half NdotV = saturate(dot(N, V));
    half fresnel = pow(1.0h - NdotV, 2.8h);
    half rimMask = fresnel * saturate(N.y * 0.40h + 0.70h) * (0.50h + 0.50h * wrapLit);
    half3 rimTint = lerp(half3(0.86h, 0.92h, 1.0h), keyTint, 0.50h);
    half3 rimCol = rimTint * (rimMask * 0.44h);

    half3 lit = vividAlbedo * (ambient + keyColor * (diffuseFactor * 0.78h)) + specCol + rimCol;
    // Soft highlight shoulder only above 0.95 so sunlit armor never clips flat white while staying bright
    half3 over = max(lit - 0.95h, 0.0h);
    half3 remasterCol = min(lit, 0.95h) + over / (1.0h + over * 1.4h) * 0.35h;
    half3 finalCol = lerp(classicCol, remasterCol, remaster);
    return lerp(finalCol, half3(1.45h, 1.40h, 1.30h), saturate(_HitFlash));
}

#endif
