"""Builds src/ClipTyper.App/ClipTyper.ico from the SVG sources beside this script.

16 and 24 px use their own pixel-fitted drawings; every other size is rendered from ClipTyper-256.svg.
Frames up to 64 px are stored as 32-bit bitmaps, the 256 px frame as PNG, as Windows expects.

Requires: python -m pip install cairosvg pillow
Usage:    python assets/icon/build_ico.py
"""
import io
import struct
from pathlib import Path

import cairosvg
from PIL import Image

HERE = Path(__file__).resolve().parent
OUTPUT = HERE.parents[1] / "src" / "ClipTyper.App" / "ClipTyper.ico"
SIZES = (16, 20, 24, 32, 40, 48, 64, 256)
SUPERSAMPLE = 4


def source_for(size: int) -> Path:
    fitted = HERE / f"ClipTyper-{size}.svg"
    return fitted if fitted.exists() else HERE / "ClipTyper-256.svg"


def render(size: int) -> Image.Image:
    source = source_for(size)
    fitted = source.stem.endswith(f"-{size}")
    scale = 1 if fitted else SUPERSAMPLE
    png = cairosvg.svg2png(url=str(source), output_width=size * scale, output_height=size * scale)
    image = Image.open(io.BytesIO(png)).convert("RGBA")
    return image if fitted else image.resize((size, size), Image.LANCZOS)


def bitmap_frame(image: Image.Image) -> bytes:
    size = image.width
    header = struct.pack("<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0, 0, 0, 0, 0, 0)
    pixels = image.transpose(Image.FLIP_TOP_BOTTOM).tobytes("raw", "BGRA")
    mask_row = ((size + 31) // 32) * 4
    return header + pixels + bytes(mask_row * size)  # alpha carries transparency; the AND mask stays clear


def png_frame(image: Image.Image) -> bytes:
    buffer = io.BytesIO()
    image.save(buffer, "PNG", optimize=True)
    return buffer.getvalue()


def main() -> None:
    frames = [png_frame(img) if size >= 256 else bitmap_frame(img) for size in SIZES for img in [render(size)]]
    directory = struct.pack("<HHH", 0, 1, len(frames))
    offset = len(directory) + 16 * len(frames)
    entries = b""
    for size, data in zip(SIZES, frames):
        entries += struct.pack("<BBBBHHII", size % 256, size % 256, 0, 0, 1, 32, len(data), offset)
        offset += len(data)
    OUTPUT.write_bytes(directory + entries + b"".join(frames))
    print(f"Wrote {OUTPUT} ({', '.join(map(str, SIZES))} px)")


if __name__ == "__main__":
    main()
