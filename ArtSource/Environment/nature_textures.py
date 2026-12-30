"""Environment textures (STEP 119-B): the nature sheet for trees, rocks and the mountain ring, and two repeating ground tiles.
(환경 텍스처: 나무·바위·산자락이 함께 쓰는 자연 시트, 반복되는 흙·자갈 바닥 무늬)

  T_Nature_*  512 px, one material for every tree, rock, stump, log and the mountains. Horizontal strips that repeat left to right
              (like the buildings' trim sheet). Snow, rock and gravel sit next to each other so the mountains can blend down them.
  T_Dirt_*    1024 px repeating dirt for the mine floor.
  T_Gravel_*  1024 px repeating gravel for the truck road and the test yard.

Used as a module by environment.py (STRIPS, SIZE, TILE_METERS stand in for the trim sheet's), and run alone to write the files:
    blender -b --factory-startup --python ArtSource/Environment/nature_textures.py
"""
import os

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
MODELS = os.path.join(ROOT, "Assets", "_Game", "Art", "Models", "Environment")
TEXTURES = os.path.join(ROOT, "Assets", "_Game", "Art", "Textures", "Environment")

SIZE = 512
TILE_METERS = 2.0                       # one width of the sheet = 2 m on a tree or rock
# name: (top pixel, height in pixels); snow, rock and gravel are neighbours on purpose (the mountains slide down them)
STRIPS = {
    "needles": (0, 96), "leaves": (96, 80), "birch": (176, 80), "bark": (256, 64),
    "snow": (320, 64), "rock": (384, 80), "gravel": (464, 48),
}
CELLS = {}

rng = np.random.default_rng(119)


def rgb(code):
    return np.array([int(code[i:i + 2], 16) / 255 for i in (1, 3, 5)], dtype=np.float32)


def noise(h, w, sx, sy):
    """Smooth random pattern that repeats at the edges; sx, sy = blur size in pixels."""
    n = np.fft.fft2(rng.standard_normal((h, w)))
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.fftfreq(w)[None, :]
    n = np.fft.ifft2(n * np.exp(-2 * (np.pi ** 2) * ((fx * sx) ** 2 + (fy * sy) ** 2))).real
    return (n / (n.std() + 1e-9)).astype(np.float32)


def mix(a, b, t):
    t = np.clip(t, 0, 1)[..., None]
    return a * (1 - t) + b * t


def normals(hgt, strength=1.0):
    dx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) * 0.5 * strength
    dv = (np.roll(hgt, 1, 0) - np.roll(hgt, -1, 0)) * 0.5 * strength
    n = np.dstack([-dx, -dv, np.ones_like(hgt)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5


def stones(h, w, count, small, big, seed):
    """Scattered round pebbles: height bumps and a brightness change per pebble (repeats at the edges)."""
    r = np.random.default_rng(seed)
    hgt = np.zeros((h, w), np.float32)
    tone = np.zeros((h, w), np.float32)
    for _ in range(count):
        cy, cx, rad = r.uniform(0, h), r.uniform(0, w), r.uniform(small, big)
        k = int(np.ceil(rad)) + 1
        ys = np.arange(int(cy) - k, int(cy) + k + 1)
        xs = np.arange(int(cx) - k, int(cx) + k + 1)
        d = np.sqrt((ys[:, None] - cy) ** 2 + (xs[None, :] - cx) ** 2) / rad
        bump = np.clip(1 - d * d, 0, 1).astype(np.float32)
        iy, ix = np.ix_(ys % h, xs % w)
        hgt[iy, ix] = np.maximum(hgt[iy, ix], bump * rad * 0.5)
        tone[iy, ix] = np.where(bump > 0, r.uniform(-0.25, 0.25), tone[iy, ix])
    return hgt, tone


def nature_sheet():
    col = np.zeros((SIZE, SIZE, 3), np.float32)
    hgt = np.zeros((SIZE, SIZE), np.float32)

    def put(name, c, h):
        top, height = STRIPS[name]
        col[top:top + height] = c
        hgt[top:top + height] = h

    # spruce needles: dark green, little clumps, darker gaps
    h = STRIPS["needles"][1]
    n1, n2 = noise(h, SIZE, 2, 2), noise(h, SIZE, 10, 6)
    c = rgb("#2C4A2A") * (1 + 0.18 * n1 + 0.12 * n2)[..., None]
    c = mix(c, rgb("#16261A"), np.clip(-n2 * 0.5 - 0.3, 0, 0.7))
    put("needles", c, n1 * 1.5 + n2)

    # birch leaves: lighter, yellow-green, blotchy
    h = STRIPS["leaves"][1]
    n1, n2 = noise(h, SIZE, 3, 3), noise(h, SIZE, 14, 10)
    c = mix(rgb("#7F9C3A") * (1 + 0.15 * n1)[..., None], rgb("#C3B248"), np.clip(n2 * 0.3, 0, 0.5))
    c = mix(c, rgb("#3D5422"), np.clip(-n2 * 0.4 - 0.2, 0, 0.6))
    put("leaves", c, n1 * 1.2)

    # birch bark: chalk white with black dashes going round the trunk (across the strip's height = around the trunk)
    h = STRIPS["birch"][1]
    c = rgb("#E4E0D4") * (1 + 0.05 * noise(h, SIZE, 6, 3))[..., None]
    dash = np.clip(noise(h, SIZE, 1.2, 9) - 1.6, 0, 1) * 2.5
    c = mix(c, rgb("#25221E"), dash)
    put("birch", c, -dash * 2)

    # spruce bark: grey-brown with grooves along the trunk (along the strip)
    h = STRIPS["bark"][1]
    groove = noise(h, SIZE, 40, 1.5)
    c = rgb("#5B4636") * (1 + 0.2 * groove)[..., None]
    c = mix(c, rgb("#7A7266"), np.clip(noise(h, SIZE, 30, 8) * 0.3, 0, 0.4))
    put("bark", c, groove * 2)

    # snow: white with a blue shade in the dips
    h = STRIPS["snow"][1]
    n1 = noise(h, SIZE, 8, 8)
    c = mix(rgb("#F1F4F7"), rgb("#BCC8D6"), np.clip(-n1 * 0.35, 0, 0.6))
    put("snow", c, n1 * 0.8)

    # rock: grey with cracks and a little moss
    h = STRIPS["rock"][1]
    n1, n2 = noise(h, SIZE, 3, 3), noise(h, SIZE, 18, 12)
    crack = np.clip(noise(h, SIZE, 30, 1.2) - 1.8, 0, 1) + np.clip(noise(h, SIZE, 1.2, 20) - 1.9, 0, 1)
    c = rgb("#7A7670") * (1 + 0.12 * n1 + 0.10 * n2)[..., None]
    c = mix(c, rgb("#5E6B3A"), np.clip(n2 * 0.3 - 0.3, 0, 0.4))
    c = mix(c, rgb("#33302C"), crack * 1.5)
    put("rock", c, n1 + n2 * 2 - crack * 4)

    # gravel: brown-grey pebbles
    h = STRIPS["gravel"][1]
    bumps, tone = stones(h, SIZE, 420, 2, 5, 3)
    c = rgb("#7C6A55") * (1 + tone + 0.08 * noise(h, SIZE, 2, 2))[..., None]
    put("gravel", c, bumps)

    return np.clip(col, 0, 1), normals(hgt, 1.2)


def dirt_tile(size=1024):
    """The mine floor: packed brown dirt with darker patches, small stones and faint scrapes."""
    big, mid, fine = noise(size, size, 90, 90), noise(size, size, 18, 18), noise(size, size, 2, 2)
    bumps, tone = stones(size, size, 900, 2, 6, 11)
    c = rgb("#76604A") * (1 + 0.07 * big + 0.05 * mid + 0.05 * fine)[..., None]
    c = mix(c, rgb("#5E4C3A"), np.clip(-big * 0.3 - 0.1, 0, 0.35))
    c = mix(c, rgb("#8A8070") * (1 + tone)[..., None], np.clip(bumps * 0.8, 0, 1))
    scrape = np.clip(noise(size, size, 60, 1.5) - 2.0, 0, 1) * 0.3
    c = mix(c, rgb("#8E7A62"), scrape)
    return np.clip(c, 0, 1), normals(mid * 1.5 + fine + bumps * 0.9 - scrape, 1.0)


def gravel_tile(size=1024):
    """The truck road and the test yard: grey-brown crushed stone, tightly packed."""
    bumps, tone = stones(size, size, 5200, 2, 6, 21)
    big = noise(size, size, 70, 70)
    c = rgb("#857563") * (1 + tone * 0.9 + 0.07 * big + 0.05 * noise(size, size, 1.5, 1.5))[..., None]
    c = mix(c, rgb("#4E4438"), np.clip(0.35 - bumps, 0, 0.35))
    return np.clip(c, 0, 1), normals(bumps + big, 1.0)


def rock_tile(size=1024):
    """Mountain rock: grey with cracks and layered bands, a little moss."""
    n1, n2, big = noise(size, size, 3, 3), noise(size, size, 22, 22), noise(size, size, 120, 60)
    crack = np.clip(noise(size, size, 60, 1.6) - 1.8, 0, 1) + np.clip(noise(size, size, 1.6, 40) - 2.0, 0, 1)
    layers = np.sin(np.arange(size)[:, None] / size * 2 * np.pi * 9 + big * 1.5) * np.ones((1, size))
    c = rgb("#7C776F") * (1 + 0.10 * n1 + 0.10 * n2 + 0.06 * layers)[..., None]
    c = mix(c, rgb("#5F6B3E"), np.clip(n2 * 0.25 - 0.35, 0, 0.35))
    c = mix(c, rgb("#36322D"), crack * 1.4)
    return np.clip(c, 0, 1), normals(n1 + n2 * 2 + layers - crack * 4, 1.2)


def snow_tile(size=512):
    """Snow: white with soft blue dips and wind ripples."""
    n1, n2 = noise(size, size, 6, 6), noise(size, size, 40, 8)
    c = mix(rgb("#F2F5F8"), rgb("#B9C6D5"), np.clip(-n1 * 0.25 - n2 * 0.15, 0, 0.55))
    return np.clip(c, 0, 1), normals(n1 * 0.6 + n2 * 0.8, 0.8)


def save(folder, name, colour, normal):
    import bpy
    os.makedirs(folder, exist_ok=True)
    size = colour.shape[0]
    one = np.ones((size, size, 1), np.float32)
    paths = {}
    for kind, px in (("BaseColor", np.dstack([colour, one])), ("Normal", np.dstack([normal, one]))):
        img = bpy.data.images.new(name + "_" + kind, size, size, alpha=False)
        img.colorspace_settings.name = "sRGB" if kind == "BaseColor" else "Non-Color"
        img.pixels.foreach_set(px[::-1].astype(np.float32).ravel())
        paths[kind] = os.path.join(folder, name + "_" + kind + ".png")
        img.filepath_raw = paths[kind]
        img.file_format = "PNG"
        img.save()
    return paths


def save_all():
    paths = save(MODELS, "T_Nature", *nature_sheet())
    save(TEXTURES, "T_Dirt", *dirt_tile())
    save(TEXTURES, "T_Gravel", *gravel_tile())
    save(TEXTURES, "T_Rock", *rock_tile())
    save(TEXTURES, "T_Snow", *snow_tile())
    return paths


if __name__ == "__main__":
    for p in save_all().values():
        print("WROTE", p)
