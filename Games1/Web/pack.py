"""Package an uncompressed Unity export for a static host without special HTTP headers."""
import gzip
import hashlib
import json
from pathlib import Path
import shutil
import sys

CHUNK = 12 * 1024 * 1024

def pack(export, target):
    build = export / "Build"
    if target.exists() and any(target.iterdir()):
        raise RuntimeError("Use a new empty directory for the website")
    target.mkdir(parents=True, exist_ok=True)
    (target / ".nojekyll").touch()
    shutil.copyfile(Path(__file__).with_name("OFL.txt"), target / "OFL.txt")
    (target / "art").mkdir()
    art = Path(__file__).resolve().parents[2] / "CommunistsVsMold/Assets/Games1/Resources/Games1Art"
    for filename in ("cover.png", "sporebreak.png"):
        shutil.copyfile(art / filename, target / "art" / filename)
    parts = {}
    for kind, suffix in (("loader", ".loader.js"), ("data", ".data"),
                         ("framework", ".framework.js"), ("code", ".wasm")):
        (src,) = build.glob("*" + suffix)
        contents = src.read_bytes()
        if kind == "loader":
            name = hashlib.sha256(contents).hexdigest()[:16] + ".loader.js"
            shutil.copyfile(src, target / name)
            parts[kind] = name
            continue
        compressed = gzip.compress(contents, compresslevel=6, mtime=0)
        files = []
        for pos in range(0, len(compressed), CHUNK):
            chunk = compressed[pos:pos + CHUNK]
            name = hashlib.sha256(chunk).hexdigest()[:20] + ".bin"
            (target / name).write_bytes(chunk)
            files.append(name)
        parts[kind] = dict(files=files, bytes=len(compressed))
        print(f"{kind}: {len(contents):,} -> {len(compressed):,} bytes")
    streaming = export / "StreamingAssets"
    if streaming.exists() and any(streaming.rglob("*")):
        raise RuntimeError("Check and package new StreamingAssets explicitly")
    template = Path(__file__).with_name("player.html").read_text(encoding="utf-8-sig")
    result = template.replace("__FILES__", json.dumps(parts)).replace("__LOADER__", parts["loader"])
    (target / "index.html").write_text(result, encoding="utf-8")
    print(target)

if __name__ == "__main__":
    pack(Path(sys.argv[1]), Path(sys.argv[2]))
