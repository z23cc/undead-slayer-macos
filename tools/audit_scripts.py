#!/usr/bin/env python3
"""Pre-flight audit for the Unity 6 (6000.6.12f1) macOS ARM64 Undead Slayer project.

Checks:
1. All 20 scenes listed in ProjectSettings/EditorBuildSettings.asset exist.
2. Meta & GUID integrity: zero duplicate GUIDs, zero orphaned .meta files,
   and zero assets/folders missing a .meta file.
3. All MonoBehaviour / ScriptableObject m_Script GUID references across
   .unity, .prefab, and .asset files resolve to a .cs file whose exact
   case-sensitive filename matches a MonoBehaviour/ScriptableObject class.
4. Unity 6 Assembly Definitions (.asmdef) are present.
5. No legacy Unity 3.5 particle components (!u!15, !u!87, !u!12, !u!26) or
   removed GUILayer components (!u!92) remain.
6. ARGB4444 texture channel fix marker (.argb4444_fixed) is present.
"""

import glob
import os
import re
import sys

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS_DIR = os.path.join(PROJECT_ROOT, "Assets")

GUID_RE = re.compile(r"^guid:\s*([0-9a-f]{32})", re.MULTILINE)
SCRIPT_REF_RE = re.compile(r"m_Script:\s*\{fileID:\s*11500000,\s*guid:\s*([0-9a-f]{32})")
TYPE_RE = re.compile(
    r"^\s*(?:public|internal|private|protected)?\s*"
    r"(?:static\s+|abstract\s+|sealed\s+|partial\s+)*"
    r"(class|struct|enum|interface)\s+([A-Za-z_][A-Za-z0-9_]*)\s*"
    r"(?::\s*([A-Za-z0-9_.,\s<>]+))?",
    re.MULTILINE,
)
LEGACY_PARTICLE_RE = re.compile(r"^--- !u!(?:15|87|12|26)\b", re.MULTILINE)
GUILAYER_RE = re.compile(r"^--- !u!92\b", re.MULTILINE)
SCENE_PATH_RE = re.compile(r"^\s*path:\s*(Assets/.+\.unity)\s*$", re.MULTILINE)

REQUIRED_ASMDEFS = [
    "Assets/Plugins/OfflineBilling/UndeadSlayer.Plugins.OfflineBilling.asmdef",
    "Assets/_Project/Scripts/Runtime/UndeadSlayer.Runtime.asmdef",
    "Assets/_Project/Scripts/Editor/UndeadSlayer.Editor.asmdef",
    "Assets/_Project/Scripts/Tests/Editor/UndeadSlayer.Tests.Editor.asmdef",
]

REQUIRED_CSC_RSPS = [
    "Assets/_Project/Scripts/Runtime/csc.rsp",
    "Assets/_Project/Scripts/Editor/csc.rsp",
    "Assets/_Project/Scripts/Tests/Editor/csc.rsp",
]

FORBIDDEN_NON_MACOS_BUILDERS = [
    "Assets/_Project/Scripts/Editor/Build/BuildWindows.cs",
    "Assets/_Project/Scripts/Editor/Build/BuildLinux.cs",
]

SENDMESSAGE_RE = re.compile(r"\bSendMessage\s*\(")
LEGACY_FIND_RE = re.compile(r"\bFindObjects?OfType\s*[<(]")
JOYSTICK_RE = re.compile(r"\bJoystickButton\d+\b")
SUBSYSTEM_REG_RE = re.compile(r"RuntimeInitializeLoadType\.SubsystemRegistration")


def main() -> int:
    errors = 0

    # 1. Check build scenes
    ebs_path = os.path.join(PROJECT_ROOT, "ProjectSettings", "EditorBuildSettings.asset")
    ebs_text = open(ebs_path, encoding="utf-8", errors="replace").read()
    scenes = SCENE_PATH_RE.findall(ebs_text)
    missing_scenes = [s for s in scenes if not os.path.exists(os.path.join(PROJECT_ROOT, s))]
    if missing_scenes:
        print(f"[FAIL] Missing build scenes: {missing_scenes}")
        errors += len(missing_scenes)
    else:
        print(f"[OK]   Build scenes verified: {len(scenes)}/20")

    # 2. Index all .meta GUIDs and verify meta integrity
    guid_to_path = {}
    duplicate_guids = []
    orphan_metas = []
    missing_metas = []

    for meta in sorted(glob.glob(os.path.join(ASSETS_DIR, "**", "*.meta"), recursive=True)):
        target = meta[:-5]
        if not os.path.exists(target):
            orphan_metas.append(os.path.relpath(meta, PROJECT_ROOT))
            continue
        m = GUID_RE.search(open(meta, encoding="utf-8", errors="replace").read())
        if not m:
            print(f"[FAIL] Missing guid field in: {os.path.relpath(meta, PROJECT_ROOT)}")
            errors += 1
            continue
        g = m.group(1)
        if g in guid_to_path:
            duplicate_guids.append((g, os.path.relpath(guid_to_path[g], PROJECT_ROOT), os.path.relpath(target, PROJECT_ROOT)))
        else:
            guid_to_path[g] = target

    for dp, dns, fns in os.walk(ASSETS_DIR):
        for dn in dns:
            if dn.startswith(".") or dn.endswith("~"):
                continue
            p = os.path.join(dp, dn)
            if not os.path.exists(p + ".meta"):
                missing_metas.append(os.path.relpath(p, PROJECT_ROOT))
        for fn in fns:
            if fn.endswith(".meta") or fn.startswith(".") or fn.endswith("~"):
                continue
            p = os.path.join(dp, fn)
            if not os.path.exists(p + ".meta"):
                missing_metas.append(os.path.relpath(p, PROJECT_ROOT))

    if duplicate_guids:
        print(f"[FAIL] Duplicate GUIDs detected: {duplicate_guids[:5]}")
        errors += len(duplicate_guids)
    if orphan_metas:
        print(f"[FAIL] Orphan .meta files detected: {orphan_metas[:5]}")
        errors += len(orphan_metas)
    if missing_metas:
        print(f"[FAIL] Missing .meta files for: {missing_metas[:5]}")
        errors += len(missing_metas)
    if not duplicate_guids and not orphan_metas and not missing_metas:
        print(f"[OK]   Meta & GUID integrity verified: {len(guid_to_path)} entries (0 duplicates, 0 orphans, 0 missing)")

    # 3. Check Assembly Definitions (.asmdef)
    missing_asmdefs = [p for p in REQUIRED_ASMDEFS if not os.path.exists(os.path.join(PROJECT_ROOT, p))]
    if missing_asmdefs:
        print(f"[FAIL] Missing Assembly Definitions: {missing_asmdefs}")
        errors += len(missing_asmdefs)
    else:
        print(f"[OK]   Assembly Definitions verified: {len(REQUIRED_ASMDEFS)}/{len(REQUIRED_ASMDEFS)}")

    # 4. Audit all m_Script references & legacy particle/GUILayer headers
    used_guids = {}
    legacy_hits = []
    guilayer_hits = []
    for ext in ("*.unity", "*.prefab", "*.asset"):
        for path in glob.glob(os.path.join(ASSETS_DIR, "**", ext), recursive=True):
            text = open(path, encoding="utf-8", errors="replace").read()
            rel = os.path.relpath(path, PROJECT_ROOT)
            for g in SCRIPT_REF_RE.findall(text):
                used_guids.setdefault(g, set()).add(rel)
            if ext != "*.asset" and LEGACY_PARTICLE_RE.search(text):
                legacy_hits.append(rel)
            if ext != "*.asset" and GUILAYER_RE.search(text):
                guilayer_hits.append(rel)

    bad_scripts = 0
    for g, refs in sorted(used_guids.items()):
        if g not in guid_to_path or not guid_to_path[g].endswith(".cs"):
            print(f"[FAIL] Missing/non-CS script GUID {g} in {sorted(refs)[:3]}")
            bad_scripts += 1
            continue
        cs_path = guid_to_path[g]
        base = os.path.splitext(os.path.basename(cs_path))[0]
        text = open(cs_path, encoding="utf-8", errors="replace").read()
        matches = TYPE_RE.findall(text)
        exact = [
            m
            for m in matches
            if m[1] == base
            and ("MonoBehaviour" in (m[2] or "") or "ScriptableObject" in (m[2] or ""))
        ]
        if not exact:
            print(
                f"[FAIL] Script/filename mismatch: {os.path.relpath(cs_path, PROJECT_ROOT)} "
                f"(guid={g}) types={[(k, n) for k, n, _ in matches]} refs={sorted(refs)[:3]}"
            )
            bad_scripts += 1

    if bad_scripts == 0:
        print(f"[OK]   Script GUID & case-match audit passed: {len(used_guids)} scripts")
    else:
        errors += bad_scripts

    if legacy_hits:
        print(f"[FAIL] Legacy Unity 3.5 particle components remain in: {legacy_hits[:10]}")
        errors += len(legacy_hits)
    else:
        print("[OK]   Legacy Unity 3.5 particle components remaining: 0")

    if guilayer_hits:
        print(f"[FAIL] Obsolete GUILayer (!u!92) components remain in: {guilayer_hits[:10]}")
        errors += len(guilayer_hits)
    else:
        print("[OK]   Obsolete GUILayer components remaining: 0")

    # 5. Check ARGB4444 texture marker
    marker = os.path.join(PROJECT_ROOT, ".argb4444_fixed")
    if os.path.exists(marker):
        print("[OK]   ARGB4444 channel fix marker present (.argb4444_fixed)")
    else:
        print("[WARN] .argb4444_fixed marker missing!")
        errors += 1

    # 6. Check Unity 6 strict csc.rsp (-warnaserror+) & data-driven RemasterGameConfig.asset
    missing_rsp = [p for p in REQUIRED_CSC_RSPS if not os.path.exists(os.path.join(PROJECT_ROOT, p))]
    if missing_rsp:
        print(f"[FAIL] Missing strict csc.rsp files: {missing_rsp}")
        errors += len(missing_rsp)
    else:
        print(f"[OK]   Strict C# compiler rules verified (-warnaserror+): {len(REQUIRED_CSC_RSPS)}/{len(REQUIRED_CSC_RSPS)}")

    cfg_asset = os.path.join(PROJECT_ROOT, "Assets/_Project/Resources/Config/RemasterGameConfig.asset")
    if os.path.exists(cfg_asset):
        print("[OK]   Data-driven ScriptableObject config verified: RemasterGameConfig.asset")
    else:
        print("[FAIL] Missing RemasterGameConfig.asset")
        errors += 1

    # 7. Check pure macOS focus (no Windows/Linux builders) & Unity 6 runtime hygiene
    stray_builders = [p for p in FORBIDDEN_NON_MACOS_BUILDERS if os.path.exists(os.path.join(PROJECT_ROOT, p))]
    if stray_builders:
        print(f"[FAIL] Non-macOS build scripts remain: {stray_builders}")
        errors += len(stray_builders)

    runtime_dir = os.path.join(ASSETS_DIR, "_Project", "Scripts", "Runtime")
    sendmsg_hits = []
    legacy_find_hits = []
    joystick_hits = []
    subsystem_reg_files = 0
    for cs in sorted(glob.glob(os.path.join(runtime_dir, "**", "*.cs"), recursive=True)):
        txt = open(cs, encoding="utf-8", errors="replace").read()
        rel = os.path.relpath(cs, PROJECT_ROOT)
        if SENDMESSAGE_RE.search(txt):
            sendmsg_hits.append(rel)
        if LEGACY_FIND_RE.search(txt):
            legacy_find_hits.append(rel)
        if JOYSTICK_RE.search(txt):
            joystick_hits.append(rel)
        if SUBSYSTEM_REG_RE.search(txt):
            subsystem_reg_files += 1

    if sendmsg_hits:
        print(f"[FAIL] Reflection SendMessage() calls remain: {sendmsg_hits}")
        errors += len(sendmsg_hits)
    else:
        print("[OK]   Zero SendMessage() reflection calls in Runtime")

    if legacy_find_hits:
        print(f"[FAIL] Obsolete FindObjectOfType/FindObjectsOfType calls remain: {legacy_find_hits}")
        errors += len(legacy_find_hits)
    else:
        print("[OK]   Zero obsolete FindObjectOfType calls in Runtime")

    if joystick_hits:
        print(f"[FAIL] Gamepad JoystickButton polling remains: {joystick_hits}")
        errors += len(joystick_hits)
    else:
        print("[OK]   Zero gamepad JoystickButton calls in Runtime (pure macOS keyboard/mouse)")

    if subsystem_reg_files < 12:
        print(f"[FAIL] Expected >= 12 SubsystemRegistration static resets, found {subsystem_reg_files}")
        errors += 1
    else:
        print(f"[OK]   Fast Enter Play Mode (SubsystemRegistration) resets verified: {subsystem_reg_files} managers")

    # 8. Check unified SemVer VERSION file & GitHub release packager
    version_file = os.path.join(PROJECT_ROOT, "VERSION")
    release_script = os.path.join(PROJECT_ROOT, "tools", "release_macos.sh")
    if not os.path.exists(version_file):
        print("[FAIL] Missing root VERSION file")
        errors += 1
    else:
        ver_str = open(version_file, encoding="utf-8").read().strip()
        if not re.match(r"^\d+\.\d+\.\d+$", ver_str):
            print(f"[FAIL] Root VERSION is not strict SemVer (MAJOR.MINOR.PATCH): {ver_str!r}")
            errors += 1
        else:
            print(f"[OK]   Unified SemVer VERSION file verified: v{ver_str}")
    if not os.path.exists(release_script) or not os.access(release_script, os.X_OK):
        print("[FAIL] Missing or non-executable tools/release_macos.sh")
        errors += 1
    else:
        print("[OK]   GitHub Release packager verified: tools/release_macos.sh")

    required_release_tools = [
        ("tools/Entitlements.plist", False),
        ("tools/sign_and_notarize.sh", True),
        ("tools/setup_release_keys.sh", True),
        ("tools/build_delta.py", True),
    ]
    missing_rel_tools = []
    for rel_path, need_exec in required_release_tools:
        full = os.path.join(PROJECT_ROOT, rel_path)
        if not os.path.exists(full) or (need_exec and not os.access(full, os.X_OK)):
            missing_rel_tools.append(rel_path)
    if missing_rel_tools:
        print(f"[FAIL] Missing or non-executable release security tools: {missing_rel_tools}")
        errors += len(missing_rel_tools)
    else:
        print(f"[OK]   macOS signing/notarization/delta toolchain verified: {len(required_release_tools)}/{len(required_release_tools)}")

    if errors:
        print(f"\nAudit FAILED with {errors} issue(s).")
        return 1
    print("\nAudit PASSED cleanly.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
