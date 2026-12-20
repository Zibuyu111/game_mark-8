"""Palette-indexed lighting and strokes that stay inside existing paint."""

import numpy as np
from PIL import Image, ImageDraw


def stroke(kit, image, base, color, path, width=1):
    mask = Image.new("1", image.size)
    ImageDraw.Draw(mask).line(path, fill=1, width=width)
    under = np.asarray(image) == kit.color(base)
    image.paste(kit.color(color), (0, 0, *image.size),
                Image.fromarray(np.asarray(mask) & under))


def bevel(kit, image, ramps, offset=1):
    """Light upper-left edges and shade lower-right edges of broad shapes."""
    source = np.asarray(image).copy()
    result = source.copy()
    edge = np.pad(source, offset, mode="edge")
    height, width = source.shape
    above = edge[:height, offset:offset + width]
    below = edge[2 * offset:2 * offset + height, offset:offset + width]
    left = edge[offset:offset + height, :width]
    right = edge[offset:offset + height, 2 * offset:2 * offset + width]
    for base, light, shade in ramps:
        index = kit.color(base)
        flat = source == index
        near_light = flat & ((above != index) | (left != index))
        near_shade = flat & ((below != index) | (right != index))
        result[near_shade & ~near_light] = kit.color(shade)
        result[near_light & ~near_shade] = kit.color(light)
    image.frombytes(result.tobytes())


def timber(kit, image, bounds, base, shade):
    """Broken growth lines follow each plank and skip all other materials."""
    x, y, w, h = bounds
    grain = Image.new("1", image.size)
    draw = ImageDraw.Draw(grain)
    for row, yy in enumerate(range(y + 5, y + h - 2, 7)):
        for xx in range(x + 3 + (row * 19) % 41, x + w - 8, 52):
            end = min(x + w - 3, xx + 20 + (row * 7 + xx) % 17)
            draw.line([(xx, yy), (xx + 5, yy), (xx + 9, yy - 1),
                       (end - 5, yy - 1), (end, yy - 2)], fill=1)
    pixels = np.asarray(image)
    image.paste(kit.color(shade), (0, 0, *image.size),
                Image.fromarray(np.asarray(grain) & (pixels == kit.color(base))))
