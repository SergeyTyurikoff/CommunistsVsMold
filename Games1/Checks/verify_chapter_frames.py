import argparse
import hashlib
import re
import struct
import sys
import zlib
from pathlib import Path


MAX_BYTES = 64 * 1024 * 1024
PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"
PNG_END = b"\x00\x00\x00\x00IEND\xaeB`\x82"
BIT_DEPTHS = {0: (1, 2, 4, 8, 16), 2: (8, 16), 3: (1, 2, 4, 8), 4: (8, 16), 6: (8, 16)}


def inspect_png(path):
    if path.is_symlink() or not path.is_file():
        raise ValueError(f"{path}: требуется обычный файл PNG")
    with path.open("rb") as stream:
        data = stream.read(MAX_BYTES + 1)
    if not 57 <= len(data) <= MAX_BYTES:
        raise ValueError(f"{path}: размер PNG вне диапазона 57 байт – 64 МиБ")
    if data[:8] != PNG_SIGNATURE:
        raise ValueError(f"{path}: неверная сигнатура PNG")
    width, height, depth, color, compression, filtering, interlace = struct.unpack(
        ">IIBBBBB", data[16:29]
    )
    if (data[8:16] != b"\x00\x00\x00\x0dIHDR"
            or zlib.crc32(data[12:29]) != int.from_bytes(data[29:33], "big")
            or not (0 < width < 2**31 and 0 < height < 2**31)
            or depth not in BIT_DEPTHS.get(color, ())
            or compression != 0 or filtering != 0 or interlace not in (0, 1)):
        raise ValueError(f"{path}: неверный заголовок IHDR")
    if not data.endswith(PNG_END):
        raise ValueError(f"{path}: отсутствует завершающий блок IEND")
    return (width, height), hashlib.sha256(data).digest()


def verify(root):
    if not root.is_dir():
        raise ValueError(f"Папка кадров не найдена: {root}")
    pngs = {
        p.relative_to(root).as_posix(): p for p in root.rglob("*") if p.name.lower().endswith(".png")
    }
    expected = set()
    for chapter in range(1, 13):
        number = f"{chapter:02d}"
        mains = [name for name in pngs if re.fullmatch(rf"{number}-{number}\.[0-9]{{2}}\.png", name)]
        if len(mains) != 1:
            raise ValueError(f"Глава {number}: нужен один кадр {number}-{number}.SS.png, найдено {len(mains)}")
        expected.add(mains[0])
        expected.update(f"details366/{mains[0][:-4]}-{offset}.png" for offset in (16, 39, 62))
    if expected - pngs.keys():
        raise ValueError("Отсутствуют кадры: " + ", ".join(sorted(expected - pngs.keys())))
    if pngs.keys() - expected:
        raise ValueError("Лишние PNG: " + ", ".join(sorted(pngs.keys() - expected)))

    reference = None
    seen = {}
    for name in sorted(expected):
        dimensions, digest = inspect_png(pngs[name])
        if reference is None:
            reference = dimensions
        if dimensions != reference:
            raise ValueError(f"{name}: разрешение {dimensions}, ожидается {reference}")
        if digest in seen:
            raise ValueError(f"{name}: точный дубликат {seen[digest]}")
        seen[digest] = name
    print(f"Проверено {len(expected)} PNG в 12 главах, разрешение {reference[0]}×{reference[1]}.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Проверка кадров Games1 после chapters306.")
    parser.add_argument("frames", type=Path, help="папка кадров с подпапкой details366")
    try:
        verify(parser.parse_args().frames)
    except (OSError, ValueError) as error:
        print(f"Ошибка: {error}", file=sys.stderr)
        sys.exit(1)
