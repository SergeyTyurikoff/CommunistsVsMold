"""Check Games1/Resources audio and optionally compare a browser art directory."""

import argparse
import hashlib
import io
from pathlib import Path
import re
import shutil
import subprocess
import sys
import wave


def expected_names(root):
    sources = sorted(root.rglob("*.cs")) or list(Path(__file__).parent.glob("*.cs"))
    if not sources:
        raise ValueError(f"{root}: Games1 C# sources not found")
    names = set()
    for source in sources:
        names.update(re.findall(r'"(g1_[A-Za-z0-9_]+|InkCrack|InkBoom)"',
                                source.read_text(encoding="utf-8-sig")))
    names.difference_update({"g1_bark_", "g1_music", "g1_metal_"})
    names.update(f"g1_music{i}" for i in range(1, 13))
    names.update(f"g1_bark_{role}{i}" for role in ("station", "chief", "king", "medusa")
                 for i in range(1, 4))
    # Manifest entries whose definitions are absent from the source copies.
    names.update("g1_" + cue for cue in (
        "coda", "fanfare", "reply", "roof_knock", "roof_whistle", "roof_wind",
        "fight9", "fight12",
    ))
    # The two impact cues use Vorbis too. Keep expected formats independent of
    # what happens to be present so a missing clip still fails the preflight.
    formats = {"g1_fx_crush": ".ogg", "g1_fx_fist": ".ogg", "g1_rock": ".mp3"}
    return {name + (".ogg" if name.startswith("g1_metal_") else formats.get(name, ".wav"))
            for name in names}


def check_wav(data):
    if len(data) != 8 + int.from_bytes(data[4:8], "little"):
        raise ValueError("invalid RIFF size")
    with wave.open(io.BytesIO(data), "rb") as wav:
        frames, width = wav.getnframes(), wav.getsampwidth()
        samples = wav.readframes(frames)
        if len(samples) != frames * width * wav.getnchannels() or wav.readframes(1):
            raise ValueError("truncated or incomplete PCM data")
        if samples.count(b"\x80" if width == 1 else b"\0") == len(samples):
            raise ValueError("empty or silent PCM track")


def ogg_crc_table():
    for byte in range(256):
        crc = byte << 24
        for _ in range(8):
            crc = ((crc << 1) ^ (0x04C11DB7 if crc & 0x80000000 else 0)) & 0xFFFFFFFF
        yield crc


def check_ogg(data):
    table = tuple(ogg_crc_table())
    offset = sequence = 0
    serial = data[14:18]
    continued = False
    while offset < len(data):
        header = data[offset:offset + 27]
        if len(header) != 27 or header[:5] != b"OggS\0":
            raise ValueError("invalid Ogg page header")
        page_body = offset + 27 + header[26]
        lacing = data[offset + 27:page_body]
        end = page_body + sum(lacing)
        flags = header[5]
        if (end > len(data) or header[14:18] != serial
                or int.from_bytes(header[18:22], "little") != sequence
                or flags & ~7 or bool(flags & 1) != continued
                or bool(flags & 2) != (sequence == 0)
                or bool(flags & 4) != (end == len(data))):
            raise ValueError("invalid or truncated Ogg stream")
        if not sequence and data[page_body:page_body + 7] != b"\x01vorbis":
            raise ValueError("missing Vorbis identification packet")
        crc = 0
        for byte in header[:22] + bytes(4) + data[offset + 26:end]:
            crc = ((crc << 8) & 0xFFFFFFFF) ^ table[(crc >> 24) ^ byte]
        if crc != int.from_bytes(header[22:26], "little"):
            raise ValueError("Ogg page checksum mismatch")
        continued = bool(lacing and lacing[-1] == 255)
        offset, sequence = end, sequence + 1
    if sequence < 2 or continued:
        raise ValueError("incomplete Vorbis stream")


def check_mp3(data):
    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        try:
            import imageio_ffmpeg
            ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
        except ImportError as error:
            raise ValueError("MP3 validation requires ffmpeg") from error
    result = subprocess.run([ffmpeg, "-v", "error", "-xerror", "-i", "pipe:0",
                             "-f", "null", "-"], input=data, capture_output=True)
    if result.returncode:
        raise ValueError("invalid or incomplete MP3 stream")


def audio_files(directory):
    return {p.name: p for p in directory.iterdir()
            if p.is_file() and p.suffix.lower() in {".wav", ".ogg", ".mp3"}}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("games1", type=Path, help="path to Assets/Games1")
    parser.add_argument("art", type=Path, nargs="?", help="path to browser art")
    args = parser.parse_args()
    try:
        required = expected_names(args.games1)
        unity = audio_files(args.games1 / "Resources")
        web = audio_files(args.art) if args.art is not None else unity
    except (OSError, ValueError) as error:
        parser.exit(1, f"{error}\n")

    failed = False
    for name in sorted(required | unity.keys() | web.keys()):
        try:
            if name not in unity:
                raise ValueError("missing from Unity Resources")
            data = unity[name].read_bytes()
            check = {".wav": check_wav, ".ogg": check_ogg, ".mp3": check_mp3}[unity[name].suffix.lower()]
            check(data)
            if name not in web:
                raise ValueError("missing from browser art")
            if args.art is not None and hashlib.sha256(data).digest() != hashlib.sha256(
                    web[name].read_bytes()).digest():
                raise ValueError("Unity and browser SHA-256 differ")
        except (OSError, ValueError, EOFError, wave.Error) as error:
            print(f"{name}: {error}", file=sys.stderr)
            failed = True
    if not failed:
        print(f"PASS audio: {len(unity)} resources checked, {len(required)} required cues present")
    return int(failed)


if __name__ == "__main__":
    sys.exit(main())
