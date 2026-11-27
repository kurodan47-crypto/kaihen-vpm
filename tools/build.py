# Build the VPM packages, release zips and docs/index.json.
# Usage: python3 tools/build.py
# Source = the free edition in the company folder (Editor/ without Editor/Pro/).
# Script GUIDs come from the KaihenDev .meta files (same as the .unitypackage builds).
import os, sys, re, json, uuid, shutil, zipfile, hashlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.expanduser("~/AIこうしろうcompany/honbu/事業/VRChat/改変おたすけ工房/道具")
DEV = os.path.expanduser("~/UnityProjects/KaihenDev/Assets/NewTools")
REPO = "https://github.com/kurodan47-crypto/kaihen-vpm"
LISTING_URL = "https://kurodan47-crypto.github.io/kaihen-vpm/index.json"
AUTHOR = {"name": "Kaihen Otasuke", "url": REPO}

TOOLS = [
    {
        "tool": "GroundingFixer", "id": "com.kaihen-otasuke.grounding-fixer", "short": "grounding-fixer",
        "displayName": "Avatar Grounding Fixer (Free)", "version": "1.1.2",
        "description": "Finds why a VRChat avatar floats, sinks into the floor or has the wrong eye height, and explains how to fix each cause. Free edition: diagnosis only.",
        "keywords": ["vrchat", "avatar", "floating", "grounding", "view position"],
    },
    {
        "tool": "ParameterBitSaver", "id": "com.kaihen-otasuke.parameter-bit-saver", "short": "parameter-bit-saver",
        "displayName": "Parameter Bit Saver (Free)", "version": "1.0.2",
        "description": "Shows which synced parameters use your VRChat avatar's 256-bit budget, and marks unused, duplicate and empty ones. Free edition: analysis only.",
        "keywords": ["vrchat", "avatar", "expression parameters", "256 bits", "synced parameters"],
    },
]

FIXED_TIME = (2026, 1, 1, 0, 0, 0)

def folder_meta(g):
    return f"fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"

def text_meta(g):
    return f"fileFormatVersion: 2\nguid: {g}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"

def new_guid(key):
    # Stable GUIDs for files that are new in the VPM version (different namespace from the .unitypackage build).
    return uuid.uuid5(uuid.NAMESPACE_URL, "kaihen-vpm/" + key).hex

def build(t):
    pkg = os.path.join(ROOT, "packages", t["id"])
    if os.path.exists(pkg): shutil.rmtree(pkg)
    os.makedirs(os.path.join(pkg, "Editor"))
    ed_src = os.path.join(SRC, t["tool"], "Editor")
    for f in sorted(os.listdir(ed_src)):
        p = os.path.join(ed_src, f)
        if os.path.isdir(p) or not f.endswith((".cs", ".asmdef")): continue  # skips Editor/Pro/
        meta = os.path.join(DEV, t["tool"], f + ".meta")
        if not os.path.exists(meta): sys.exit("no meta " + meta)
        shutil.copyfile(p, os.path.join(pkg, "Editor", f))
        shutil.copyfile(meta, os.path.join(pkg, "Editor", f + ".meta"))
    open(os.path.join(pkg, "Editor.meta"), "w").write(folder_meta(new_guid(t["id"] + "/Editor")))
    shutil.copyfile(os.path.join(ROOT, "LICENSE.md"), os.path.join(pkg, "LICENSE.md"))
    open(os.path.join(pkg, "LICENSE.md.meta"), "w").write(text_meta(new_guid(t["id"] + "/LICENSE.md")))
    tag = f"{t['short']}-{t['version']}"
    zipname = f"{t['id']}-{t['version']}.zip"
    manifest = {
        "name": t["id"],
        "displayName": t["displayName"],
        "version": t["version"],
        "unity": "2022.3",
        "description": t["description"],
        "author": AUTHOR,
        "license": "LicenseRef-Kaihen-Otasuke-Free",
        "licensesUrl": f"{REPO}/blob/main/LICENSE.md",
        "documentationUrl": f"{REPO}#readme",
        "keywords": t["keywords"],
        "vpmDependencies": {"com.vrchat.avatars": ">=3.5.0"},
        "url": f"{REPO}/releases/download/{tag}/{zipname}",
    }
    open(os.path.join(pkg, "package.json"), "w").write(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n")
    open(os.path.join(pkg, "package.json.meta"), "w").write(text_meta(new_guid(t["id"] + "/package.json")))
    # Release zip: package.json at the root, fixed timestamps so the SHA256 is stable.
    os.makedirs(os.path.join(ROOT, "releases"), exist_ok=True)
    zp = os.path.join(ROOT, "releases", zipname)
    with zipfile.ZipFile(zp, "w", zipfile.ZIP_DEFLATED) as z:
        for dp, dns, fns in os.walk(pkg):
            dns.sort()
            for fn in sorted(fns):
                full = os.path.join(dp, fn); rel = os.path.relpath(full, pkg)
                zi = zipfile.ZipInfo(rel, FIXED_TIME); zi.compress_type = zipfile.ZIP_DEFLATED; zi.external_attr = 0o644 << 16
                z.writestr(zi, open(full, "rb").read())
    sha = hashlib.sha256(open(zp, "rb").read()).hexdigest()
    entry = dict(manifest); entry["zipSHA256"] = sha
    print(t["id"], t["version"], "tag", tag, "sha256", sha)
    return t["id"], t["version"], entry

def main():
    listing = {"name": "Kaihen Otasuke Tools", "id": "com.kaihen-otasuke.vpm", "url": LISTING_URL,
               "author": AUTHOR["name"], "packages": {}}
    for t in TOOLS:
        pid, ver, entry = build(t)
        listing["packages"][pid] = {"versions": {ver: entry}}
    open(os.path.join(ROOT, "docs", "index.json"), "w").write(json.dumps(listing, indent=2, ensure_ascii=False) + "\n")

if __name__ == "__main__":
    main()
