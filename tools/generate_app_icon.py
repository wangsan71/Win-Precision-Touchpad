"""Build the tray/app icon from the 32x32 pixel-art source (app-source.png).

Sizes >= 32 use a nearest-neighbour upscale of the source so the pixel-art edges stay crisp.
16px needs a simplified drawing: the source's 1px window outline and three fingers collapse
into noise when plain-resampled, so a hand-tuned 16x16 pixel map is used for that frame.
"""
from __future__ import annotations

import struct
from io import BytesIO
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "src" / "WinTouchpad.App" / "Assets"
SOURCE = ASSETS / "app-source.png"

PALETTE = {
    "W": (255, 255, 255, 255),
    "S": (238, 195, 154, 255),
    "K": (0, 0, 0, 255),
    "B": (99, 155, 255, 255),
}

# Hand-tuned 16x16: window outline, three fingers, palm, blue cuff.
PIXEL_16 = (
    "................",
    ".KKKKKKKKKKKKKK.",
    ".KWWWWWWWWWWWWK.",
    ".KWWWKWKWKWWWWK.",
    ".KWWKSSKSSKSSWK.",
    ".KWWKSSKSSKSSWK.",
    ".KWWKSSKSSKSSWK.",
    ".KWWKSSKSSKSSWK.",
    ".KWSSSSSSSSSSWK.",
    ".KWSSSSSSSSSSWK.",
    ".KKKKSSSSSSKKKK.",
    "....KSSSSSSK....",
    "....KSSSSSSK....",
    ".....KBBBBK.....",
    ".....KBBBBK.....",
    "................",
)

# 24px is omitted on purpose: it is a 0.75x nearest scale of the 32px art and loses the
# outline; Windows falls back to the 32px frame instead.
SIZES = (16, 32, 48, 64, 128, 256)


def png_bytes(im: Image.Image) -> bytes:
    buf = BytesIO()
    im.save(buf, format="PNG", optimize=True)
    return buf.getvalue()


def write_ico(path: Path, images: list[Image.Image]) -> None:
    """ICO with PNG-compressed images (Vista+), one directory entry per size."""
    count = len(images)
    offset = 6 + 16 * count
    entries: list[tuple[int, int, int, int]] = []
    blobs: list[bytes] = []
    for im in images:
        data = png_bytes(im)
        w, h = im.size
        entry_w = 0 if w >= 256 else w
        entry_h = 0 if h >= 256 else h
        entries.append((entry_w, entry_h, len(data), offset))
        blobs.append(data)
        offset += len(data)

    out = bytearray()
    out += struct.pack("<HHH", 0, 1, count)
    for w, h, size, off in entries:
        out += struct.pack("<BBBBHHII", w, h, 0, 0, 1, 32, size, off)
    for b in blobs:
        out += b
    path.write_bytes(out)


def render_16() -> Image.Image:
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    for y, row in enumerate(PIXEL_16):
        assert len(row) == 16, f"row {y} has {len(row)} columns"
        for x, ch in enumerate(row):
            if ch != ".":
                im.putpixel((x, y), PALETTE[ch])
    return im


def render_from_source(size: int) -> Image.Image:
    with Image.open(SOURCE) as src:
        master = src.convert("RGBA")
    if master.size != (32, 32):
        master = master.resize((32, 32), Image.Resampling.NEAREST)
    return master.resize((size, size), Image.Resampling.NEAREST)


def render(size: int) -> Image.Image:
    return render_16() if size == 16 else render_from_source(size)


def main() -> None:
    ASSETS.mkdir(parents=True, exist_ok=True)
    master = render_from_source(256)
    (ASSETS / "app.png").write_bytes(png_bytes(master))
    frames = [render(s) for s in SIZES]
    write_ico(ASSETS / "app.ico", frames)

    raw = (ASSETS / "app.ico").read_bytes()
    reserved, itype, count = struct.unpack_from("<HHH", raw, 0)
    print(f"Wrote {ASSETS / 'app.png'} ({master.size})")
    print(f"Wrote {ASSETS / 'app.ico'} type={itype} count={count} bytes={len(raw)}")
    off = 6
    for i in range(count):
        w, h, cc, res, planes, bpp, size, o = struct.unpack_from("<BBBBHHII", raw, off)
        print(f"  [{i}] dir={w}x{h} bpp={bpp} size={size}")
        off += 16


if __name__ == "__main__":
    main()
