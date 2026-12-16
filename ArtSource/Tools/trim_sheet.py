"""Paints the shared 1024 texture set for all buildings (STEP 112).
(모든 건물이 함께 쓰는 1024 텍스처 한 세트를 그린다: 색 / 노멀 / 금속·매끄러움)

The sheet is a stack of horizontal strips (logs, planks, rusty roof...). Every strip repeats left-right,
so long logs and roofs stay sharp. Colours come from ART_GUIDE.md 1.2, surface values from 1.3.
No shadows or light direction are painted in: the game camera turns around.
"""
import numpy as np

SIZE = 1024
TILE_METERS = 4.0                      # one full width of the sheet = 4 m
PX_PER_M = SIZE / TILE_METERS

# name: (top pixel, height in pixels)
STRIPS = {
    "log": (0, 208), "plank": (208, 128), "roof": (336, 240), "steel_rivet": (576, 112),
    "steel": (688, 80), "gold": (768, 48), "stone": (816, 112), "cells": (928, 96),
}
# square cells in the last strip: name -> left pixel
CELLS = {"log_end": 0, "glow": 96, "dark": 192, "yellow": 288}

rng = np.random.default_rng(112)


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


def paint():
    col = np.zeros((SIZE, SIZE, 3), np.float32)
    hgt = np.zeros((SIZE, SIZE), np.float32)      # height in pixels, for the normal map
    met = np.zeros((SIZE, SIZE), np.float32)
    smo = np.zeros((SIZE, SIZE), np.float32)

    def put(name, c, h, m, s, left=0, width=SIZE):
        top, height = STRIPS[name]
        area = (slice(top, top + height), slice(left, left + width))
        col[area], hgt[area], met[area], smo[area] = c, h, m, s

    wood, steel, rust, gold, rock = rgb("#80593A"), rgb("#59636B"), rgb("#8A4B2E"), rgb("#FFC83D"), rgb("#7C8084")

    # logs: long grain, a few dark cracks, greyed by weather
    h = STRIPS["log"][1]
    grain, big = noise(h, SIZE, 70, 1.6), noise(h, SIZE, 120, 18)
    crack = np.clip(noise(h, SIZE, 60, 1.2) - 1.7, 0, 1)
    c = wood * (1 + 0.10 * grain + 0.10 * big)[..., None]
    c = mix(c, rgb("#8E8375"), 0.16 + 0.14 * big)
    put("log", mix(c, wood * 0.35, crack * 1.3), grain * 0.5 - crack * 3, 0, 0.18)

    # planks: four boards with dark gaps
    h = STRIPS["plank"][1]
    y = np.arange(h)[:, None] * np.ones((1, SIZE))
    board = (y // 32).astype(int)
    gap = np.clip(1 - np.minimum(y % 32, 31 - y % 32) / 2.0, 0, 1)
    tone = np.array([0.0, 0.10, -0.08, 0.05])[board]
    grain = noise(h, SIZE, 60, 1.3)
    c = mix(wood * (0.95 + tone + 0.10 * grain)[..., None], rgb("#8E8375"), 0.15 + 0.08 * noise(h, SIZE, 90, 10))
    put("plank", mix(c, wood * 0.28, gap), grain * 0.4 - gap * 3, 0, 0.2)

    # rusty roof sheets: rust runs down the slope, some bare grey metal left, a sheet joint every metre
    h = STRIPS["roof"][1]
    run, spot = noise(h, SIZE, 6, 60), noise(h, SIZE, 22, 26)
    c = rust * (0.80 + 0.07 * run + 0.04 * noise(h, SIZE, 2, 8))[..., None]
    bare = np.clip(spot * 0.5 - 0.35, 0, 0.7)
    c = mix(c, rgb("#7B7672"), bare)
    c = mix(c, rgb("#5E3222"), np.clip(noise(h, SIZE, 14, 40) * 0.5 - 0.4, 0, 0.6))
    x = np.ones((h, 1)) * np.arange(SIZE)
    joint = np.clip(1 - np.abs((x % 256) - 128) / 2.0, 0, 1)
    put("roof", mix(c, rust * 0.35, joint), noise(h, SIZE, 3, 3) * 0.25 - joint * 2, 0.2 + 0.4 * bare, 0.15 + 0.15 * bare)

    # steel plate with two rows of rivets
    h = STRIPS["steel_rivet"][1]
    yy, xx = np.mgrid[0:h, 0:SIZE].astype(np.float32)
    d = np.minimum(np.hypot((xx % 64) - 32, yy - 14), np.hypot((xx % 64) - 32, yy - (h - 15)))
    dome = np.clip(1 - (d / 6.5) ** 2, 0, 1)
    ring = np.clip(1 - np.abs(d - 8) / 2, 0, 1)
    wear = noise(h, SIZE, 18, 12)
    c = steel * (1 + 0.06 * wear + 0.04 * noise(h, SIZE, 30, 1))[..., None]
    c = mix(c, rust * 0.8, np.clip(wear * 0.5 - 0.75, 0, 0.55) + ring * 0.35)
    put("steel_rivet", mix(c, steel * 1.35, dome * 0.6), np.sqrt(dome) * 5 + wear * 0.15, 0.5, 0.4)

    # plain steel
    h = STRIPS["steel"][1]
    wear = noise(h, SIZE, 24, 10)
    c = steel * (1 + 0.06 * wear + 0.05 * noise(h, SIZE, 40, 1))[..., None]
    put("steel", mix(c, rust * 0.8, np.clip(wear * 0.5 - 0.85, 0, 0.5)), wear * 0.12, 0.5, 0.4)

    # gold: the shiniest surface in the game
    h = STRIPS["gold"][1]
    n = noise(h, SIZE, 14, 8)
    put("gold", gold * (1 + 0.04 * n)[..., None], n * 0.12, 0.55, 0.6)      # fully metallic gold turns dark green where it reflects the brown ground

    # foundation stones: two rows of blocks, moss in the joints
    h = STRIPS["stone"][1]
    row = (yy[:h] // 56).astype(int)
    shifted = xx[:h] + row * 64
    ex = np.minimum(shifted % 128, 127 - shifted % 128)
    ey = np.minimum(yy[:h] % 56, 55 - yy[:h] % 56)
    seam = np.clip(1 - np.minimum(ex, ey) / 4.0, 0, 1)
    block = rng.uniform(-0.10, 0.10, (2, 8))[row, (shifted // 128).astype(int) % 8]
    rough = noise(h, SIZE, 5, 5)
    c = rock * (0.95 + block + 0.06 * rough)[..., None]
    c = mix(c, rgb("#66703F"), np.clip(noise(h, SIZE, 24, 14) * 0.4 - 0.25, 0, 0.6))
    put("stone", mix(c, rgb("#4A4A40"), seam), rough * 0.7 - seam * 4, 0, 0.2)

    # cells
    top, h = STRIPS["cells"]
    cy, cx = np.mgrid[0:h, 0:h].astype(np.float32) - (h - 1) / 2
    r = np.hypot(cx, cy)
    rings = np.sin(r * 0.9 + noise(h, h, 8, 8) * 0.5)
    c = mix(rgb("#A98258") * (1 + 0.10 * rings)[..., None], wood * 0.55, np.clip((r - 40) / 5, 0, 1))
    put("cells", c, rings * 0.3, 0, 0.18, CELLS["log_end"], h)
    put("cells", rgb("#FFD9A0") * np.ones((h, h, 1)), 0, 0, 0.5, CELLS["glow"], h)
    put("cells", rgb("#2A2C2E") * np.ones((h, h, 1)), 0, 0, 0.2, CELLS["dark"], h)
    put("cells", rgb("#E3A21A") * (1 + 0.04 * noise(h, h, 8, 8))[..., None], 0, 0, 0.4, CELLS["yellow"], h)

    # normal map (OpenGL style: green = up, as Unity expects)
    dx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) * 0.5
    dv = (np.roll(hgt, 1, 0) - np.roll(hgt, -1, 0)) * 0.5
    n = np.dstack([-dx, -dv, np.ones_like(hgt)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return np.clip(col, 0, 1), n * 0.5 + 0.5, met, np.clip(smo, 0, 1)


def save(folder, name):
    """Writes <name>_BaseColor / _Normal / _MetallicSmoothness.png and returns their paths."""
    import bpy
    import os
    col, nrm, met, smo = paint()
    one = np.ones((SIZE, SIZE, 1), np.float32)
    sets = {
        "BaseColor": np.dstack([col, one]),
        "Normal": np.dstack([nrm, one]),
        "MetallicSmoothness": np.dstack([met, met, met, smo]),   # Unity URP: metallic in red, smoothness in alpha
    }
    paths = {}
    for kind, px in sets.items():
        img = bpy.data.images.new(name + "_" + kind, SIZE, SIZE, alpha=(kind == "MetallicSmoothness"))
        img.alpha_mode = "CHANNEL_PACKED"
        img.colorspace_settings.name = "sRGB" if kind == "BaseColor" else "Non-Color"
        img.pixels.foreach_set(px[::-1].astype(np.float32).ravel())
        paths[kind] = os.path.join(folder, name + "_" + kind + ".png")
        img.filepath_raw = paths[kind]
        img.file_format = "PNG"
        img.save()
    return paths
