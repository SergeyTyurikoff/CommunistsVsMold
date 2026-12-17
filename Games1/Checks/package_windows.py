"""Package a fresh Unity Windows player for private playtesting and verify the extracted copy."""
import argparse
import hashlib
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

REQUIRED = {"Games1.exe", "UnityPlayer.dll", "Games1_Data/globalgamemanagers",
            "Games1_Data/Managed/Assembly-CSharp.dll", "Games1_Data/level0",
            "Games1_Data/resources.assets", "Games1_Data/resources.resource"}


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def package(build, archive, clean):
    if build in archive.parents or build in clean.parents or archive.exists() or clean.exists():
        raise ValueError("Use fresh output paths outside the player directory")
    files = {}
    for item in sorted(build.rglob("*")):
        if item.is_symlink() or getattr(item, "is_junction", lambda: False)():
            raise ValueError(f"Unexpected link {item.name}")
        if not item.is_file() or "DoNotShip" in str(item.relative_to(build)) or item.suffix.lower() in {".log", ".pdb"}:
            continue
        files[item.relative_to(build).as_posix()] = item
    missing = REQUIRED.difference(files)
    if missing:
        raise ValueError(f"Missing files: {sorted(missing)}")
    if any(n.split("/")[0] not in {"Games1.exe", "UnityPlayer.dll", "Games1_Data", "MonoBleedingEdge",
                                  "UnityCrashHandler64.exe", "D3D12", "dstorage.dll", "dstoragecore.dll"}
           for n in files):
        raise ValueError("Unexpected player root contents")
    files["ПРОЧТИ.txt"] = Path(__file__).resolve().parents[1] / "Docs" / "Windows.txt"
    files["Звук-46.txt"] = Path(__file__).resolve().parents[1] / "Docs" / "Audio-46.md"
    files["Выстрелы.txt"] = Path(__file__).resolve().parents[1] / "Docs" / "Audio-64.md"
    files["Бои.txt"] = Path(__file__).resolve().parents[1] / "Docs" / "Audio-42.md"
    files["Аудио.txt"] = Path(__file__).resolve().parents[1] / "Docs" / "Audio-39.md"
    files["Фонотека.txt"] = Path(__file__).resolve().parents[1] / "Docs" / "Audio-41.md"
    files["Озвучение.txt"] = Path(__file__).resolve().parents[1] / "Docs" / "Audio-40.md"
    hashes = {name: digest(file) for name, file in files.items()}
    with ZipFile(archive, "x", ZIP_DEFLATED, compresslevel=2) as z:
        for name, file in files.items():
            z.write(file, name)
    clean.mkdir(parents=True)
    with ZipFile(archive) as z:
        if z.namelist() != list(files):
            raise ValueError("Mismatched archive")
        z.extractall(clean)
    for name, expected in hashes.items():
        if digest(clean / name) != expected:
            raise ValueError(f"Invalid copy: {name}")
    checksum = digest(archive)
    archive.with_suffix(".zip.sha256").write_text(f"{checksum}  {archive.name}\n", encoding="ascii")
    print(f"PASS {len(files)} files including guide, {archive.stat().st_size} bytes, SHA256 {checksum}")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    for key in ("build", "archive", "clean"):
        cli.add_argument(key, type=Path)
    args = cli.parse_args()
    package(args.build.resolve(), args.archive.resolve(), args.clean.resolve())
