"""Paint transparent, directional needle sprays for the conifer cards."""
import math
import random

from broadleaf_textures import SIZE, png


def stroke(pixels, start, end, radius, tone, taper, frame):
    """An antialiased tapered stroke, composited into a single atlas cell."""
    ax, ay = start
    dx, dy = end[0] - ax, end[1] - ay
    length_sq = dx * dx + dy * dy
    for y in range(max(frame[1], math.floor(min(ay, end[1]) - radius - 1)),
                   min(frame[3], math.ceil(max(ay, end[1]) + radius + 1))):
        for x in range(max(frame[0], math.floor(min(ax, end[0]) - radius - 1)),
                       min(frame[2], math.ceil(max(ax, end[0]) + radius + 1))):
            t = max(0, min(1, ((x + .5 - ax) * dx + (y + .5 - ay) * dy) / length_sq))
            distance = math.hypot(x + .5 - ax - dx * t, y + .5 - ay - dy * t)
            coverage = max(0, min(1, radius * (1 - taper * t) + .65 - distance))
            if not coverage:
                continue
            index = (y * SIZE + x) * 4
            old_alpha = pixels[index + 3] / 255
            mix = coverage + old_alpha * (1 - coverage)
            for channel in range(3):
                value = tone[channel]
                pixels[index + channel] = round((value * coverage +
                    pixels[index + channel] * old_alpha * (1 - coverage)) / mix)
            pixels[index + 3] = round(mix * 255)


def paint_needle_cards(path):
    if path.exists():
        return
    path.parent.mkdir(parents=True, exist_ok=True)
    pixels = bytearray((190, 199, 170, 0)) * (SIZE * SIZE)
    for tile in range(4):
        rng = random.Random(377 + tile * 17)
        left, top = (tile % 2) * 256, (tile // 2) * 256
        frame = left + 13, top + 13, left + 243, top + 243
        lean = (-21, 16, -11, 24)[tile]
        brightness = (204, 174, 197, 221)[tile]
        density = (1.04, .96, 1.10, .95)[tile]

        def leader(t):
            return left + 128 + lean * math.sin(t * 1.16), top + 235 - 198 * t

        stroke(pixels, leader(0), leader(1), 2.7, (151, 145, 117), .69, frame)
        for side in (-1, 1):
            for index in range(11):
                t = .105 + index * .073 + (.025 if side > 0 else 0)
                x, y = leader(t)
                spread = (81 - 52 * t) * rng.uniform(.79, 1.09) * density
                raise_tip = rng.uniform(18, 29)
                tip = x + side * spread, y - raise_tip
                stroke(pixels, (x, y), tip, 1.65, (160, 166, 142), .72, frame)
                for needle in range(13):
                    along = (needle + .8) / 14
                    root_x = x + (tip[0] - x) * along
                    root_y = y + (tip[1] - y) * along
                    length = rng.uniform(15, 33) * (1 - .57 * t) * (1 - .37 * along)
                    for angle in (-1, 1):
                        bend = rng.uniform(.28, .87)
                        end_x = root_x + side * length * bend
                        end_y = root_y + angle * length * rng.uniform(.69, 1.1) - 3
                        shade = brightness + rng.randrange(-30, 29)
                        stroke(pixels, (root_x, root_y), (end_x, end_y), rng.uniform(1.22, 2.21),
                               (shade + 4, shade + 5, shade - 12), .76, frame)
        for index in range(14):
            t = .80 + index * .014
            x, y = leader(t)
            side = 1 if index % 2 else -1
            size = rng.uniform(7, 19) * (1 - .38 * (t - .8) / .2)
            stroke(pixels, (x, y), (x + side * size, y - size * .83), 1.45,
                   (brightness + 12, brightness + 16, brightness - 5), .73, frame)
    png(path, pixels)
