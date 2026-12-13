"""Paint the tileable bark and foliage maps used by the broadleaf family."""
import math
import random
import struct
import zlib
from pathlib import Path

TEXTURES = ("T_Broadleaf_Bark", "T_Broadleaf_Crown", "T_Broadleaf_Spray")
SIZE = 512


def png(path, pixels):
    def chunk(name, data):
        return struct.pack(">I", len(data)) + name + data + struct.pack(">I", zlib.crc32(name + data))

    stride = SIZE * 4
    scanlines = b"".join(b"\0" + pixels[y:y + stride] for y in range(0, len(pixels), stride))
    data = (b"\x89PNG\r\n\x1a\n" +
            chunk(b"IHDR", struct.pack(">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0)) +
            chunk(b"IDAT", zlib.compress(scanlines, 9)) + chunk(b"IEND", b""))
    path.write_bytes(data)


def make_bark():
    pixels = bytearray()
    for y in range(SIZE):
        v = math.tau * y / SIZE
        for x in range(SIZE):
            u = math.tau * x / SIZE
            bend = .13 * math.sin(v) + .06 * math.sin(v * 3 + u * 3)
            band = math.sin((u + bend) * 11 + math.sin(u * 5) * .4)
            folds = math.sin(19 * (u + bend) + .55 * math.cos(v * 2 + 4 * u)) ** 7
            scars = max(0, math.cos(u * 7 + math.sin(v + u * 2) * .65) *
                        math.sin(v * 2 + u * 5) - .67)
            light = int(218 + 13 * math.sin(u * 4) + 10 * band + 8 * folds - 88 * scars)
            pixels.extend((light, max(0, light - 6), max(0, light - 13), 255))
    return pixels


def leaf(pixels, cx, cy, length, width, angle, value, warm, bounds=(0, 0, SIZE, SIZE)):
    """Rasterize a faceted almond shape with a light midrib and edge coverage."""
    cosine, sine = math.cos(angle), math.sin(angle)
    radius = math.ceil(length + 1)
    for y in range(max(bounds[1], int(cy) - radius), min(bounds[3], int(cy) + radius + 1)):
        for x in range(max(bounds[0], int(cx) - radius), min(bounds[2], int(cx) + radius + 1)):
            dx, dy = x - cx, y - cy
            u = (dx * cosine + dy * sine) / length
            v = (-dx * sine + dy * cosine) / width
            distance = u * u + (abs(v) + .14 * abs(u)) ** 2
            alpha = max(0, min(1, (1 - distance) * min(width, 9) * 1.15 + .5))
            if not alpha:
                continue
            index = (y * SIZE + x) * 4
            lamina = value + 6 * (1 - abs(u)) + (5 if v > 0 else -4)
            if abs(v) < .038 and -.68 < u < .42:
                lamina += 5
            color = (lamina + warm, lamina, lamina - warm * 1.1)
            for channel, new in enumerate(color):
                pixels[index + channel] = round(max(0, min(255, pixels[index + channel] * (1 - alpha) + new * alpha)))
            pixels[index + 3] = round(255 * alpha + pixels[index + 3] * (1 - alpha))


def make_crown():
    pixels = bytearray(SIZE * SIZE * 4)
    rng = random.Random(31)
    tile = SIZE // 2
    for index, tone in enumerate((221, 196, 213, 232)):
        left, top = (index % 2) * tile, (index // 2) * tile
        for y in range(top, top + tile):
            for x in range(left, left + tile):
                wave = 4 * math.sin((x-left) * .045 + (y-top) * .038)
                value = int(tone - 10 + wave)
                offset = (y * SIZE + x) * 4
                pixels[offset:offset + 4] = bytes((value, value + 2, value - 5, 255))
        for _ in range(175):
            x, y = rng.uniform(0, tile), rng.uniform(0, tile)
            width = rng.uniform(3, 7)
            length, angle = width * rng.uniform(1.4, 2.1), rng.uniform(-math.pi, math.pi)
            value = tone + rng.randrange(-15, 16)
            warm = rng.uniform(-4, 8)
            for shift_x in (-tile, 0, tile):
                for shift_y in (-tile, 0, tile):
                    leaf(pixels, left + x + shift_x, top + y + shift_y, length, width, angle, value, warm,
                         (left, top, left + tile, top + tile))
    return pixels


def make_sprays():
    pixels = bytearray((210, 215, 199, 0)) * (SIZE * SIZE)
    rng = random.Random(72)
    for tile in range(4):
        cx, cy = 128 + 256 * (tile % 2), 128 + 256 * (tile // 2)
        tones = (204, 180, 200, 218)
        bases = [(-60, -16), (-38, -56), (-9, -65), (25, -60), (58, -36), (70, 2),
                 (58, 40), (28, 63), (-18, 54), (-52, 39), (-71, 17), (-33, -19),
                 (8, -23), (22, 16), (-22, 21), (2, 43)]
        for x, y in bases:
            x += rng.uniform(-10, 10)
            y += rng.uniform(-12, 12)
            if tile % 2:
                x *= .85
                y *= 1.05
            angle = math.atan2(y, x) + rng.uniform(-.68, .68)
            length = rng.uniform(19, 32)
            width = length * rng.uniform(.49, .72)
            leaf(pixels, cx + x, cy + y, length, width, angle, tones[tile] + rng.uniform(-12, 22),
                 rng.uniform(-3, 11))
    return pixels


def paint(directory: Path):
    directory.mkdir(parents=True, exist_ok=True)
    for name, draw in zip(TEXTURES, (make_bark, make_crown, make_sprays)):
        path = directory / (name + ".png")
        if not path.exists():
            png(path, draw())
