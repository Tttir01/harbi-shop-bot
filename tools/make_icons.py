#!/usr/bin/env python3
"""Generate the Harbi Shop launcher icons (RGBA PNG) with no external deps.

Design: green rounded square, white notebook page with two lines and an
orange pencil leaning across it. Rendered with 4x supersampling.
"""
import math
import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "android" / "HarbiShop" / "Resources"

BRAND_TOP = (23, 132, 95)
BRAND_BOTTOM = (10, 78, 58)
PAPER = (255, 255, 255)
LINE = (176, 204, 191)
PENCIL = (242, 169, 59)
PENCIL_DARK = (176, 106, 22)

SIZES = {
    "mipmap-mdpi": 48,
    "mipmap-hdpi": 72,
    "mipmap-xhdpi": 96,
    "mipmap-xxhdpi": 144,
    "mipmap-xxxhdpi": 192,
}


def write_png(path, width, height, pixels):
    def chunk(tag, data):
        return (
            struct.pack(">I", len(data))
            + tag
            + data
            + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
        )

    rows = []
    stride = width * 4
    for y in range(height):
        rows.append(b"\x00" + bytes(pixels[y * stride:(y + 1) * stride]))
    raw = b"".join(rows)
    png = (
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
        + chunk(b"IDAT", zlib.compress(raw, 9))
        + chunk(b"IEND", b"")
    )
    path.write_bytes(png)


def rounded_rect(x, y, left, top, right, bottom, radius):
    if x < left or x > right or y < top or y > bottom:
        return False
    cx = min(max(x, left + radius), right - radius)
    cy = min(max(y, top + radius), bottom - radius)
    return (x - cx) ** 2 + (y - cy) ** 2 <= radius ** 2


def capsule(x, y, ax, ay, bx, by, width):
    dx, dy = bx - ax, by - ay
    length_sq = dx * dx + dy * dy
    if length_sq == 0:
        return math.hypot(x - ax, y - ay) <= width / 2
    t = max(0.0, min(1.0, ((x - ax) * dx + (y - ay) * dy) / length_sq))
    px, py = ax + t * dx, ay + t * dy
    return math.hypot(x - px, y - py) <= width / 2


def shade(x, y):
    """Return RGBA for unit coordinates (0..1) or None for transparent."""
    if not rounded_rect(x, y, 0.0, 0.0, 1.0, 1.0, 0.22):
        return None

    color = tuple(
        int(round(BRAND_TOP[i] + (BRAND_BOTTOM[i] - BRAND_TOP[i]) * y)) for i in range(3)
    )

    if rounded_rect(x, y, 0.215, 0.185, 0.665, 0.815, 0.045):
        color = PAPER
        for line_y in (0.32, 0.435, 0.55):
            if 0.295 <= x <= 0.585 and line_y <= y <= line_y + 0.045:
                color = LINE

    if capsule(x, y, 0.70, 0.80, 0.86, 0.30, 0.135):
        color = PENCIL
    if capsule(x, y, 0.83, 0.40, 0.875, 0.255, 0.10):
        color = PENCIL_DARK

    return (color[0], color[1], color[2], 255)


def render(size, supersample=4):
    big = size * supersample
    buffer = bytearray(big * big * 4)
    for py in range(big):
        y = (py + 0.5) / big
        row = py * big * 4
        for px in range(big):
            x = (px + 0.5) / big
            sample = shade(x, y)
            offset = row + px * 4
            if sample is None:
                continue
            buffer[offset:offset + 4] = bytes(sample)

    out = bytearray(size * size * 4)
    for y in range(size):
        for x in range(size):
            r = g = b = a = 0
            for sy in range(supersample):
                base = ((y * supersample + sy) * big + x * supersample) * 4
                for sx in range(supersample):
                    o = base + sx * 4
                    alpha = buffer[o + 3]
                    r += buffer[o] * alpha
                    g += buffer[o + 1] * alpha
                    b += buffer[o + 2] * alpha
                    a += alpha
            count = supersample * supersample
            if a == 0:
                continue
            i = (y * size + x) * 4
            out[i] = min(255, r // a)
            out[i + 1] = min(255, g // a)
            out[i + 2] = min(255, b // a)
            out[i + 3] = a // count
    return out


def main():
    for folder, size in SIZES.items():
        target = OUT / folder / "icon.png"
        target.parent.mkdir(parents=True, exist_ok=True)
        write_png(target, size, size, render(size))
        print("wrote", target, size)

    preview = OUT.parent / "docs" / "icon-512.png"
    preview.parent.mkdir(parents=True, exist_ok=True)
    write_png(preview, 256, 256, render(256, supersample=2))
    print("wrote", preview)


if __name__ == "__main__":
    main()
