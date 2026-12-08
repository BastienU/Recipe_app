"""Recomputes the hashes of files changed after `dotnet publish` in the service worker manifest.

The published service worker checks each cached file against its SHA-256 hash: editing
index.html or appsettings.json afterwards (GitHub Pages base path, API address) would
otherwise make it refuse them and break offline use.
"""
import base64
import hashlib
import json
import re
import sys
from pathlib import Path

root = Path(sys.argv[1])
manifest_path = root / "service-worker-assets.js"
content = manifest_path.read_text(encoding="utf-8")
match = re.search(r"self\.assetsManifest\s*=\s*(\{.*\});?\s*$", content, re.S)
manifest = json.loads(match.group(1))

changed = 0
for asset in manifest["assets"]:
    path = root / asset["url"]
    if not path.is_file():
        continue
    new_hash = "sha256-" + base64.b64encode(hashlib.sha256(path.read_bytes()).digest()).decode()
    if new_hash != asset["hash"]:
        asset["hash"] = new_hash
        changed += 1

manifest_path.write_text("self.assetsManifest = " + json.dumps(manifest, indent=2) + ";\n", encoding="utf-8")
print(f"Updated {changed} hash(es)")
