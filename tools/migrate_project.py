#!/usr/bin/env python3
"""Migrate AssetRipper-exported Unity 3.5.6f4 project to Unity 2022.3 LTS ARM64."""
import glob
import os
import re
import sys

PROJ = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LEGACY_PARTICLE_GUID = "a1b2c3d4e5f64789a0b1c2d3e4f56789"


def remove_conflicting_files():
    targets = [
        "Assets/Plugins/System.Runtime.CompilerServices.Unsafe.dll",
        "Assets/Plugins/System.Runtime.CompilerServices.Unsafe.dll.meta",
        "Assets/Plugins/System.Runtime.InteropServices.dll",
        "Assets/Plugins/System.Runtime.InteropServices.dll.meta",
        "Assets/Scripts/Assembly-CSharp/Properties/AssemblyInfo.cs",
        "Assets/Scripts/Assembly-CSharp/Properties/AssemblyInfo.cs.meta",
    ]
    removed = 0
    for rel in targets:
        p = os.path.join(PROJ, rel)
        if os.path.exists(p):
            os.remove(p)
            removed += 1
    print(f"[1] Removed {removed} conflicting AssetRipper files")


def parse_vec3(val):
    m = re.search(r"x:\s*([^,\s}]+),\s*y:\s*([^,\s}]+),\s*z:\s*([^,\s}]+)", val)
    if m:
        return (m.group(1), m.group(2), m.group(3))
    return ("0", "0", "0")


def rgba_int_to_color(rgba):
    v = int(rgba) & 0xFFFFFFFF
    r = (v & 0xFF) / 255.0
    g = ((v >> 8) & 0xFF) / 255.0
    b = ((v >> 16) & 0xFF) / 255.0
    a = ((v >> 24) & 0xFF) / 255.0
    return f"{{r: {r:.5f}, g: {g:.5f}, b: {b:.5f}, a: {a:.5f}}}"


def extract_kv(doc_text):
    kv = {}
    lines = doc_text.splitlines()
    i = 2
    while i < len(lines):
        line = lines[i]
        m = re.match(r"^  ([^:\n]+):(.*)$", line)
        if m:
            k = m.group(1).strip()
            v = m.group(2).strip()
            if v == "":
                # Check indented children
                sub = {}
                arr = []
                j = i + 1
                while j < len(lines) and (lines[j].startswith("    ") or lines[j].startswith("  - ")):
                    sline = lines[j]
                    if sline.startswith("  - "):
                        arr.append(sline[4:].strip())
                    else:
                        sm = re.match(r"^\s+([^:\n]+):(.*)$", sline)
                        if sm:
                            sub[sm.group(1).strip()] = sm.group(2).strip()
                    j += 1
                if arr:
                    kv[k] = arr
                elif sub:
                    kv[k] = sub
                else:
                    kv[k] = ""
                i = j
                continue
            else:
                kv[k] = v
        i += 1
    return kv


def convert_legacy_particles_in_file(fp):
    with open(fp, "r", encoding="utf-8", errors="ignore") as f:
        text = f.read()

    if ("EllipsoidParticleEmitter:" not in text and
            "MeshParticleEmitter:" not in text and
            "ParticleAnimator:" not in text and
            "ParticleRenderer:" not in text):
        return 0

    parts = text.split("\n--- ")
    header = parts[0]
    docs = parts[1:]

    # First pass: index all !u!15, !u!87, !u!12, !u!26 by GameObject fileID
    go_particles = {}  # go_fid -> {'emitter': (idx, cid, fid, kv), 'animator': (idx, fid, kv), 'renderer': (idx, fid, kv)}
    doc_meta = []
    for idx, d in enumerate(docs):
        m = re.match(r"!u!(\d+)\s+&(\d+)", d)
        cid = int(m.group(1)) if m else -1
        fid = m.group(2) if m else ""
        doc_meta.append((cid, fid))
        if cid in (15, 87, 12, 26):
            kv = extract_kv(d)
            gom = re.search(r"fileID:\s*(\d+)", str(kv.get("m_GameObject", "")))
            if gom:
                go_fid = gom.group(1)
                entry = go_particles.setdefault(go_fid, {})
                if cid in (15, 87):
                    entry["emitter"] = (idx, cid, fid, kv)
                elif cid == 12:
                    entry["animator"] = (idx, fid, kv)
                elif cid == 26:
                    entry["renderer"] = (idx, fid, kv)

    if not go_particles:
        return 0

    # Build map of doc indices to remove or replace, and GameObject component list updates
    remove_indices = set()
    replace_docs = {}  # doc_idx -> new_doc_str
    go_comp_replace = {}  # go_fid -> (old_fids_to_remove, keep_fid_as_114)

    converted = 0
    for go_fid, info in go_particles.items():
        if "emitter" not in info:
            # Orphan animator/renderer without emitter: remove cleanly
            rem_fids = set()
            if "animator" in info:
                remove_indices.add(info["animator"][0])
                rem_fids.add(info["animator"][1])
            if "renderer" in info:
                remove_indices.add(info["renderer"][0])
                rem_fids.add(info["renderer"][1])
            go_comp_replace[go_fid] = (rem_fids, None)
            continue

        e_idx, e_cid, e_fid, ekv = info["emitter"]
        akv = info["animator"][2] if "animator" in info else {}
        rkv = info["renderer"][2] if "renderer" in info else {}

        rem_fids = set()
        if "animator" in info:
            remove_indices.add(info["animator"][0])
            rem_fids.add(info["animator"][1])
        if "renderer" in info:
            remove_indices.add(info["renderer"][0])
            rem_fids.add(info["renderer"][1])
        go_comp_replace[go_fid] = (rem_fids, e_fid)

        # Extract fields
        prefab_parent = ekv.get("m_PrefabParentObject", "{fileID: 0}")
        prefab_internal = ekv.get("m_PrefabInternal", "{fileID: 0}")
        m_enabled = ekv.get("m_Enabled", "1")
        emit_on_start = ekv.get("m_Emit", "1")
        min_size = ekv.get("minSize", "0.1")
        max_size = ekv.get("maxSize", "0.1")
        min_energy = ekv.get("minEnergy", "1")
        max_energy = ekv.get("maxEnergy", "1")
        min_emission = ekv.get("minEmission", "50")
        max_emission = ekv.get("maxEmission", "50")
        world_vel = ekv.get("worldVelocity", "{x: 0, y: 0, z: 0}")
        local_vel = ekv.get("localVelocity", "{x: 0, y: 0, z: 0}")
        rnd_vel = ekv.get("rndVelocity", "{x: 0, y: 0, z: 0}")
        vel_scale_emit = ekv.get("emitterVelocityScale", "0.05")
        tangent_vel = ekv.get("tangentVelocity", "{x: 0, y: 0, z: 0}")
        ang_vel = ekv.get("angularVelocity", "0")
        rnd_ang_vel = ekv.get("rndAngularVelocity", "0")
        rnd_rot = ekv.get("rndRotation", "0")
        sim_world = ekv.get("Simulate in Worldspace?", "1")
        one_shot = ekv.get("m_OneShot", "0")
        ellipsoid = ekv.get("m_Ellipsoid", "{x: 0.1, y: 0.1, z: 0.1}")
        min_range = ekv.get("m_MinEmitterRange", "0")
        emitter_mesh = ekv.get("m_Mesh", "{fileID: 0}")

        does_anim_color = akv.get("Does Animate Color?", "0")
        colors = []
        for ci in range(5):
            ck = f"colorAnimation[{ci}]"
            if ck in akv and isinstance(akv[ck], dict) and "rgba" in akv[ck]:
                colors.append(rgba_int_to_color(akv[ck]["rgba"]))
            else:
                colors.append("{r: 1, g: 1, b: 1, a: 1}")
        size_grow = akv.get("sizeGrow", "0")
        force = akv.get("force", "{x: 0, y: 0, z: 0}")
        rnd_force = akv.get("rndForce", "{x: 0, y: 0, z: 0}")
        damping = akv.get("damping", "1")
        autodestruct = akv.get("autodestruct", "0")

        mats = rkv.get("m_Materials", [])
        mat_ref = mats[0] if isinstance(mats, list) and len(mats) > 0 else "{fileID: 0}"
        stretch = rkv.get("m_StretchParticles", "0")
        len_scale = rkv.get("m_LengthScale", "2")
        vel_scale = rkv.get("m_VelocityScale", "0")
        max_psize = rkv.get("m_MaxParticleSize", "0.25")
        uv_anim = rkv.get("UV Animation", {})
        uv_x = uv_anim.get("x Tile", "1") if isinstance(uv_anim, dict) else "1"
        uv_y = uv_anim.get("y Tile", "1") if isinstance(uv_anim, dict) else "1"
        uv_c = uv_anim.get("cycles", "1") if isinstance(uv_anim, dict) else "1"

        new_doc = f"""!u!114 &{e_fid}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_PrefabParentObject: {prefab_parent}
  m_PrefabInternal: {prefab_internal}
  m_GameObject: {{fileID: {go_fid}}}
  m_Enabled: {m_enabled}
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {LEGACY_PARTICLE_GUID}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: 
  emitOnStart: {emit_on_start}
  minSize: {min_size}
  maxSize: {max_size}
  m_minEnergy: {min_energy}
  m_maxEnergy: {max_energy}
  minEmission: {min_emission}
  maxEmission: {max_emission}
  worldVelocity: {world_vel}
  localVelocity: {local_vel}
  m_rndVelocity: {rnd_vel}
  emitterVelocityScale: {vel_scale_emit}
  tangentVelocity: {tangent_vel}
  angularVelocity: {ang_vel}
  rndAngularVelocity: {rnd_ang_vel}
  rndRotation: {rnd_rot}
  simulateInWorldspace: {sim_world}
  oneShot: {one_shot}
  ellipsoid: {ellipsoid}
  minEmitterRange: {min_range}
  emitterMesh: {emitter_mesh}
  doesAnimateColor: {does_anim_color}
  colorAnimation:
  - {colors[0]}
  - {colors[1]}
  - {colors[2]}
  - {colors[3]}
  - {colors[4]}
  sizeGrow: {size_grow}
  force: {force}
  rndForce: {rnd_force}
  damping: {damping}
  autodestruct: {autodestruct}
  particleMaterial: {mat_ref}
  stretchParticles: {stretch}
  lengthScale: {len_scale}
  velocityScale: {vel_scale}
  maxParticleSize: {max_psize}
  uvTileX: {uv_x}
  uvTileY: {uv_y}
  uvCycles: {uv_c}"""
        replace_docs[e_idx] = new_doc
        converted += 1

    # Second pass: update GameObject m_Component lists and assemble output
    out_docs = []
    for idx, d in enumerate(docs):
        if idx in remove_indices:
            continue
        if idx in replace_docs:
            out_docs.append(replace_docs[idx])
            continue
        cid, fid = doc_meta[idx]
        if cid == 1 and fid in go_comp_replace:
            rem_fids, keep_fid = go_comp_replace[fid]
            new_lines = []
            for line in d.splitlines():
                # Unity 3.5 format: "  - 15: {fileID: 1509266}" or Unity 5+ "  - component: {fileID: ...}"
                cm = re.match(r"^(\s*-\s*)(\d+):\s*\{fileID:\s*(\d+)\}\s*$", line)
                if cm:
                    prefix, comp_cid, comp_fid = cm.group(1), int(cm.group(2)), cm.group(3)
                    if comp_fid in rem_fids:
                        continue
                    if keep_fid and comp_fid == keep_fid and comp_cid in (15, 87):
                        new_lines.append(f"{prefix}114: {{fileID: {comp_fid}}}")
                        continue
                new_lines.append(line)
            out_docs.append("\n".join(new_lines))
        else:
            out_docs.append(d)

    new_text = header + "\n--- " + "\n--- ".join(out_docs)
    if not new_text.endswith("\n"):
        new_text += "\n"
    with open(fp, "w", encoding="utf-8") as f:
        f.write(new_text)
    return converted


def migrate_all_particles():
    files = (glob.glob(os.path.join(PROJ, "Assets", "**", "*.prefab"), recursive=True) +
             glob.glob(os.path.join(PROJ, "Assets", "**", "*.unity"), recursive=True))
    total_files = 0
    total_emitters = 0
    for fp in sorted(files):
        n = convert_legacy_particles_in_file(fp)
        if n > 0:
            total_files += 1
            total_emitters += n
    print(f"[2] Converted {total_emitters} legacy particle emitters across {total_files} prefabs/scenes")


def migrate_csharp_scripts():
    cs_files = glob.glob(os.path.join(PROJ, "Assets", "_Project", "Scripts", "Runtime", "**", "*.cs"), recursive=True)
    # Skip our own new LegacyParticleEmitter.cs and already-rewritten files
    skip = {"LegacyParticleEmitter.cs", "UI_Ready.cs", "FPS.cs", "PaymentManager.cs"}
    changed = 0
    for fp in sorted(cs_files):
        bn = os.path.basename(fp)
        if bn in skip:
            continue
        with open(fp, "r", encoding="utf-8") as f:
            orig = f.read()
        s = orig

        # 1. ParticleEmitter -> LegacyParticleEmitter
        s = re.sub(r"\bParticleEmitter\b", "LegacyParticleEmitter", s)
        s = re.sub(r"\.particleEmitter\b", ".GetComponent<LegacyParticleEmitter>()", s)

        # 2. Legacy Component shortcut properties -> GetComponent<T>()
        s = re.sub(r"\.audio\b", ".GetComponent<AudioSource>()", s)
        s = re.sub(r"\.animation\b", ".GetComponent<Animation>()", s)
        s = re.sub(r"\.renderer\b", ".GetComponent<Renderer>()", s)
        s = re.sub(r"\.rigidbody\b", ".GetComponent<Rigidbody>()", s)
        s = re.sub(r"\.collider\b", ".GetComponent<Collider>()", s)
        s = re.sub(r"\.camera\b", ".GetComponent<Camera>()", s)

        # 3. gameObject.active = expr; -> gameObject.SetActive(expr);
        s = re.sub(r"\.active\s*=\s*([^;]+);", r".SetActive(\1);", s)
        # Remaining .active reads (e.g. if (go.active)) -> .activeSelf
        s = re.sub(r"\.active\b", ".activeSelf", s)

        # 4. renderer.castShadows = false/true -> shadowCastingMode
        s = re.sub(r"\.castShadows\s*=\s*false\s*;", ".shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;", s)
        s = re.sub(r"\.castShadows\s*=\s*true\s*;", ".shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;", s)

        # 5. UI_skill.cs: replace obsolete WWW with UnityWebRequestTexture safely
        if bn == "UI_skill.cs":
            if "using UnityEngine.Networking;" not in s:
                s = "using UnityEngine.Networking;\n" + s
            s = re.sub(r"\bprivate\s+WWW\s+www;", "private UnityWebRequest www;", s)
            s = re.sub(
                r"www\s*=\s*new\s+WWW\(ss_url\[_index\]\);\s*yield return www;\s*if\s*\(www\.error\s*==\s*null\)\s*\{\s*ss_skill\s*=\s*www\.texture;\s*\}",
                """www = UnityWebRequestTexture.GetTexture(ss_url[_index]);
		yield return www.SendWebRequest();
		if (www.result == UnityWebRequest.Result.Success)
		{
			ss_skill = DownloadHandlerTexture.GetContent(www);
		}""",
                s,
                flags=re.S,
            )

        if s != orig:
            with open(fp, "w", encoding="utf-8") as f:
                f.write(s)
            changed += 1
    print(f"[3] Migrated {changed} C# script files")


def upgrade_bump_spec_shader():
    p = os.path.join(PROJ, "Assets", "_Project", "Art", "Shaders", "Mobile-BumpSpec.shader")
    if os.path.exists(p):
        content = """Shader "Mobile/Bumped Specular" {
Properties {
    _Shininess ("Shininess", Range (0.03, 1)) = 0.078125
    _MainTex ("Base (RGB) Gloss (A)", 2D) = "white" {}
    _BumpMap ("Normalmap", 2D) = "bump" {}
}
SubShader {
    Tags { "RenderType"="Opaque" }
    LOD 250

CGPROGRAM
#pragma surface surf MobileBlinnPhong exclude_path:prepass nolightmap noforwardadd halfasview interpolateview

inline fixed4 LightingMobileBlinnPhong (SurfaceOutput s, fixed3 lightDir, fixed3 halfDir, fixed atten)
{
    fixed diff = max (0, dot (s.Normal, lightDir));
    fixed nh = max (0, dot (s.Normal, halfDir));
    fixed spec = pow (nh, s.Specular*128) * s.Gloss;

    fixed4 c;
    c.rgb = (s.Albedo * _LightColor0.rgb * diff + _LightColor0.rgb * spec) * atten;
    UNITY_OPAQUE_ALPHA(c.a);
    return c;
}

sampler2D _MainTex;
sampler2D _BumpMap;
half _Shininess;

struct Input {
    float2 uv_MainTex;
};

void surf (Input IN, inout SurfaceOutput o) {
    fixed4 tex = tex2D(_MainTex, IN.uv_MainTex);
    o.Albedo = tex.rgb;
    o.Gloss = tex.a;
    o.Alpha = tex.a;
    o.Specular = _Shininess;
    o.Normal = UnpackNormal (tex2D(_BumpMap, IN.uv_MainTex));
}
ENDCG
}
FallBack "Mobile/VertexLit"
}
"""
        with open(p, "w", encoding="utf-8") as f:
            f.write(content)
        print("[4] Upgraded Mobile-BumpSpec.shader")


if __name__ == "__main__":
    remove_conflicting_files()
    migrate_all_particles()
    migrate_csharp_scripts()
    upgrade_bump_spec_shader()
    print("[DONE] Migration complete.")
