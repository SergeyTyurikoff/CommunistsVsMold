"""Games1 Windows releases. Only manage Captures/ReleaseN/WinN[rX] with verified archives."""
import argparse
import hashlib
import os
import re
import stat
import subprocess
import tempfile
import time
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[2]
CAP = ROOT / 'CommunistsVsMold' / 'Captures'
LAUNCH = ROOT / 'Games1' / 'Play.cmd'
PLAYER = {'Games1.exe', 'UnityPlayer.dll', 'Games1_Data/globalgamemanagers',
          'Games1_Data/Managed/Assembly-CSharp.dll', 'Games1_Data/level0'}
BUILD = re.compile(r'Win([1-9][0-9]{2,5})(?:r([1-9][0-9]*))?')
RAW = re.compile(r'(?:[0-9]{5,}\.jpg|mix-[0-9]+-[0-9]+\.f32)')


def safe(path):
    if path.is_symlink() or (path.lstat().st_file_attributes if os.name == 'nt' else 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT:
        raise ValueError(f'Linked path: {path}')
    return path


def local(path):
    if path.resolve(strict=True) != path.absolute():
        raise ValueError(f'Unexpected path: {path}')
    return safe(path)


def key(build):
    match = BUILD.fullmatch(build.name)
    if not match or build.parent != CAP / ('Release' + match[1]):
        raise ValueError(f'Not a managed build: {build}')
    local(build)
    return int(match[1]), int(match[2] or 0)


def archive(build):
    return build.parent / ('Games1-' + build.name[3:] + '-Windows.zip')


def contents(build):
    version, _ = key(build)
    files = {}
    for folder, dirs, names in os.walk(build, onerror=raise_error):
        for name in dirs + names:
            safe(Path(folder) / name)
        for name in names:
            item = Path(folder) / name
            rel = item.relative_to(build)
            if rel.parts[0].endswith('_BurstDebugInformation_DoNotShip'):
                continue
            files[rel.as_posix()] = item
    play = f'Play-{version}.cmd'
    if not PLAYER.issubset(files) or play not in files or files[play].read_bytes() != LAUNCH.read_bytes():
        raise ValueError(f'Incomplete player or changed profile: {build}')
    return files


def raise_error(error):
    raise error


def verify(build, zip_path):
    files = contents(build)
    with ZipFile(local(zip_path)) as z:
        if sorted(z.namelist()) != sorted(files):
            raise ValueError(f'Archive file list mismatch: {build}')
        for name, path in files.items():
            with z.open(name) as packed, path.open('rb') as original:
                if hashlib.file_digest(packed, 'sha256').digest() != hashlib.file_digest(original, 'sha256').digest():
                    raise ValueError(f'Archive mismatch: {name}')
    return files


def package(build):
    version, _ = key(build)
    play = build / f'Play-{version}.cmd'
    if not play.exists():
        with play.open('xb') as f:
            f.write(LAUNCH.read_bytes())
    dest = archive(build)
    if dest.exists():
        verify(build, dest)
        return
    files = contents(build)
    allowed = {'Games1.exe', 'UnityPlayer.dll', 'UnityCrashHandler64.exe', 'Games1_Data',
               'MonoBleedingEdge', 'D3D12', 'dstorage.dll', 'dstoragecore.dll', play.name, 'Играть.txt'}
    if any(name.split('/')[0] not in allowed for name in files):
        raise ValueError('Unexpected files at player root')
    fd, filename = tempfile.mkstemp(dir=build.parent, suffix='.zip.partial')
    temp = Path(filename)
    try:
        with os.fdopen(fd, 'wb') as output, ZipFile(output, 'w', ZIP_DEFLATED, compresslevel=2) as z:
            for name, path in files.items():
                z.write(path, name)
        verify(build, temp)
        temp.rename(dest)
    finally:
        temp.unlink(missing_ok=True)


def prune(running):
    pairs = sorted((p for p in CAP.glob('Release*/Win*') if BUILD.fullmatch(p.name)
                    and p.is_dir() and archive(p).is_file()), key=key, reverse=True)
    if len(pairs) <= 2:
        return
    for build in pairs[:2]:
        verify(build, archive(build))
    for build in pairs[2:]:
        if (build / 'Games1.exe') in running:
            print('Keep running player:', build.name)
            continue
        files = verify(build, archive(build))
        # Never recursively delete an arbitrary folder. Only files just verified and Unity's debug report.
        debug = []
        for item in build.rglob('*'):
            safe(item)
            if item.is_file() and item.relative_to(build).parts[0].endswith('_BurstDebugInformation_DoNotShip'):
                if item.name != 'lib_burst_generated.txt':
                    raise ValueError(f'Unknown debug file: {item}')
                debug.append(item)
        (build / 'Games1.exe').unlink()  # Windows refuses deletion of an active executable.
        for item in [*files.values(), *debug]:
            if item != build / 'Games1.exe':
                item.unlink()
        for folder, _, _ in os.walk(build, topdown=False, onerror=raise_error):
            Path(folder).rmdir()
        archive(build).unlink()
        print('Retired', build.name)


def clean_raw(temp, cutoff):
    folders = []
    if temp.is_dir():
        folders.extend(p for p in local(temp).iterdir() if re.fullmatch(r'Games1-[a-f0-9]{32}', p.name))
    if (CAP / 'Games1').is_dir():
        folders.extend(p / 'frames' for p in local(CAP / 'Games1').iterdir()
                       if re.fullmatch(r'[0-9]{8}-[0-9]{6}', p.name))
    for folder in folders:
        if not folder.is_dir():
            continue
        files = [safe(p) for p in local(folder).iterdir() if RAW.fullmatch(p.name) and p.is_file()]
        if not files or max(folder.stat().st_mtime, *(p.stat().st_mtime for p in files)) >= cutoff:
            continue
        for file in files:
            file.unlink()
        if not any(folder.iterdir()):
            folder.rmdir()
        print('Released', len(files), 'old frames/audio files')


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--publish', type=Path)
    cli.add_argument('--clean', action='store_true')
    cli.add_argument('--verify', type=Path, metavar='BUILD', help='verify one Windows release without writing')
    args = cli.parse_args()
    if args.verify:
        if args.publish or args.clean:
            cli.error('--verify is read-only and cannot accompany --publish or --clean')
        build = args.verify.absolute()
        print(build.name, len(verify(build, archive(build))), 'files OK')
        return
    if not args.publish and not args.clean:
        for build in CAP.glob('Release*/Win*'):
            if BUILD.fullmatch(build.name) and archive(build).is_file():
                print(build.name, len(verify(build, archive(build))), 'files OK')
        return
    if os.name != 'nt':
        raise RuntimeError('Windows release tool')
    import msvcrt
    with (local(CAP) / '.release.lock').open('a+b') as handle:
        msvcrt.locking(handle.fileno(), msvcrt.LK_NBLCK, 1)
        if args.publish:
            package(args.publish.absolute())
        # Do not collect while another test or video encode is still active.
        query = ("$ErrorActionPreference='Stop'; [Console]::OutputEncoding=[Text.Encoding]::UTF8; "
                 "Get-CimInstance Win32_Process -Filter \"Name='Games1.exe' OR Name LIKE 'ffmpeg%.exe'\" "
                 "| ForEach-Object { if (!$_.ExecutablePath -or $_.Name -ne 'Games1.exe' -or "
                 "$_.CommandLine -match 'games1-check') { 'busy' } else { $_.ExecutablePath } }")
        rows = subprocess.check_output(['powershell.exe', '-NoProfile', '-NonInteractive', '-Command', query],
                                       encoding='utf-8-sig', timeout=30).splitlines()
        if 'busy' in rows:
            print('Cleanup deferred during capture')
            return
        prune({Path(line) for line in rows})
        clean_raw(Path(os.environ['TEMP']) / 'Sergey Tyurikoff' / 'Коммунисты против Плесени',
                  time.time() - 24 * 3600)


if __name__ == '__main__':
    main()
