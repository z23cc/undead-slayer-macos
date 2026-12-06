#!/usr/bin/env python3
"""Build a verified macOS .app file-level delta patch archive between two UndeadSlayer.app versions.

Because Unity macOS bundles keep Frameworks (~33 MB), Managed runtime DLLs (~28 MB),
and data.unity3d (~112 MB) largely unchanged across code/balance/UI releases, a file-level
delta paired with APFS Copy-on-Write (`cp -cR`) shrinks typical updates from ~135 MB down
to ~0.3-3 MB while letting Apple's `codesign --verify --deep --strict` mathematically
verify every single byte of the reconstructed bundle.
"""

import argparse
import hashlib
import json
import os
import shutil
import stat
import subprocess
import sys
import tempfile


def sha256_file(path: str) -> str:
    h = hashlib.sha256()
    with open(path, "rb") as f:
        while True:
            chunk = f.read(65536)
            if not chunk:
                break
            h.update(chunk)
    return h.hexdigest()


def scan_bundle(app_root: str):
    files = {}
    symlinks = {}
    dirs = set()
    for dp, dns, fns in os.walk(app_root, followlinks=False):
        rel_dp = os.path.relpath(dp, app_root)
        if rel_dp != ".":
            dirs.add(rel_dp.replace(os.sep, "/"))
        # Preserve symlinked directories cleanly without descending into them
        keep_dns = []
        for dn in dns:
            full = os.path.join(dp, dn)
            rel = os.path.relpath(full, app_root).replace(os.sep, "/")
            if os.path.islink(full):
                symlinks[rel] = os.readlink(full)
            else:
                keep_dns.append(dn)
        dns[:] = keep_dns
        for fn in fns:
            full = os.path.join(dp, fn)
            rel = os.path.relpath(full, app_root).replace(os.sep, "/")
            if os.path.islink(full):
                symlinks[rel] = os.readlink(full)
            else:
                st = os.lstat(full)
                is_exec = bool(st.st_mode & (stat.S_IXUSR | stat.S_IXGRP | stat.S_IXOTH))
                files[rel] = (sha256_file(full), is_exec, st.st_size)
    return files, symlinks, dirs


def main() -> int:
    parser = argparse.ArgumentParser(description="Build macOS .app delta patch archive")
    parser.add_argument("--old", required=True, help="Path to previous .app bundle")
    parser.add_argument("--new", required=True, help="Path to new .app bundle")
    parser.add_argument("--from-version", required=True)
    parser.add_argument("--from-build", required=True, type=int)
    parser.add_argument("--to-version", required=True)
    parser.add_argument("--to-build", required=True, type=int)
    parser.add_argument("--out", required=True, help="Output delta .zip path")
    parser.add_argument("--max-ratio", type=float, default=0.75, help="Skip if delta >= ratio * full zip size")
    parser.add_argument("--full-zip-size", type=int, default=0, help="Full zip size in bytes for ratio check")
    args = parser.parse_args()

    old_app = os.path.abspath(args.old)
    new_app = os.path.abspath(args.new)
    out_zip = os.path.abspath(args.out)

    if not os.path.isdir(old_app) or not os.path.isdir(new_app):
        print("Both --old and --new must be existing .app directories.", file=sys.stderr)
        return 1

    old_files, old_links, old_dirs = scan_bundle(old_app)
    new_files, new_links, new_dirs = scan_bundle(new_app)

    deleted = []
    # Any old regular file missing in new_files (including file->symlink conversions)
    for rel in sorted(old_files.keys()):
        if rel not in new_files:
            deleted.append(rel)
    # Any old symlink missing in new_links or pointing to a different target (re-created cleanly)
    for rel, old_target in sorted(old_links.items()):
        if rel not in new_links or new_links[rel] != old_target:
            deleted.append(rel)
    # Any old empty/removed directories deepest-first
    removed_dirs = sorted(old_dirs - new_dirs, key=lambda p: p.count("/"), reverse=True)
    deleted.extend(removed_dirs)

    changed_files = []
    for rel, (digest, is_exec, _) in sorted(new_files.items()):
        old_entry = old_files.get(rel)
        if old_entry is None or old_entry[0] != digest or old_entry[1] != is_exec:
            changed_files.append(rel)

    changed_symlinks = []
    for rel, target in sorted(new_links.items()):
        if old_links.get(rel) != target:
            changed_symlinks.append({"path": rel, "target": target})

    with tempfile.TemporaryDirectory(prefix="undead_delta_") as tmp:
        pkg_dir = os.path.join(tmp, "pkg")
        overlay_dir = os.path.join(tmp, "overlay")
        os.makedirs(pkg_dir)
        os.makedirs(overlay_dir)

        has_overlay = len(changed_files) > 0
        if has_overlay:
            for rel in changed_files:
                src = os.path.join(new_app, rel)
                dst = os.path.join(overlay_dir, rel)
                os.makedirs(os.path.dirname(dst), exist_ok=True)
                shutil.copy2(src, dst)
            overlay_zip = os.path.join(pkg_dir, "overlay.zip")
            subprocess.check_call(["/usr/bin/ditto", "-c", "-k", "--sequesterRsrc", overlay_dir, overlay_zip])

        meta = {
            "formatVersion": 1,
            "fromVersion": args.from_version,
            "fromBuild": args.from_build,
            "toVersion": args.to_version,
            "toBuild": args.to_build,
            "hasOverlay": has_overlay,
            "changedFileCount": len(changed_files),
            "deletedCount": len(deleted),
            "deleted": deleted,
            "symlinks": changed_symlinks,
        }
        with open(os.path.join(pkg_dir, "delta-meta.json"), "w", encoding="utf-8") as f:
            json.dump(meta, f, ensure_ascii=False, indent=2)
            f.write("\n")

        os.makedirs(os.path.dirname(out_zip), exist_ok=True)
        if os.path.exists(out_zip):
            os.remove(out_zip)
        subprocess.check_call(["/usr/bin/ditto", "-c", "-k", "--sequesterRsrc", pkg_dir, out_zip])

    size_bytes = os.path.getsize(out_zip)
    digest = sha256_file(out_zip)

    skipped = False
    if args.full_zip_size > 0 and size_bytes >= int(args.full_zip_size * args.max_ratio):
        os.remove(out_zip)
        skipped = True

    result = {
        "skipped": skipped,
        "deltaPath": "" if skipped else out_zip,
        "sizeBytes": 0 if skipped else size_bytes,
        "sha256": "" if skipped else digest,
        "changedFileCount": len(changed_files),
        "deletedCount": len(deleted),
        "symlinkCount": len(changed_symlinks),
    }
    print(json.dumps(result, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    sys.exit(main())
