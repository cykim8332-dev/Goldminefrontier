"""Takes the blue of the hard hat out of a character's colour texture, so the game can paint it in the miner type's colour (STEP 114).
(안전모의 파란색만 떼어 내 알파 채널에 담는다. 게임이 그 자리에 유형 색을 더함)

Every miner is made with a BLUE hard hat and no other blue clothes. Colour = texture + alpha x helmet colour, so dirt, shine
and the lamp stay as they are. Only the part of the texture used by the head is looked at, and the spare border around it (seen from
far away, when the game uses smaller versions of the texture).

Run:  blender -b <Name>.blend --python ArtSource/Tools/split_helmet.py -- <T_Name_BaseColor.png> <output.png> [test picture folder]
"""
import os
import sys

import bpy
import numpy as np

source, target = sys.argv[sys.argv.index("--") + 1:][:2]
tests = sys.argv[sys.argv.index("--") + 3:]
PAINTS = {"blue": (0.16, 0.40, 0.86), "yellow": (0.96, 0.77, 0.10), "khaki": (0.49, 0.50, 0.24), "red": (0.80, 0.17, 0.14),
          "purple": (0.54, 0.31, 0.76)}


def to_linear(c):
    c = np.asarray(c, dtype=np.float64)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def used_area(size, head, margin):
    """The texture pixels used by faces that hang on the head (head=True) or by all the others, and a margin in pixels around them."""
    area = np.zeros((size, size), bool)
    for ob in [o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith(("_LOD0", "_LOD1"))]:
        heads = {g.index for g in ob.vertex_groups if "head" in g.name.lower()}
        on_head = [sum(g.weight for g in v.groups if g.group in heads) > 0.5 for v in ob.data.vertices]
        uv = ob.data.uv_layers.active.data
        for p in ob.data.polygons:
            if any(on_head[v] for v in p.vertices) != head:
                continue
            c = np.array([uv[i].uv for i in p.loop_indices][:3]) * size
            lo, hi = np.floor(c.min(0)).astype(int) - 3, np.ceil(c.max(0)).astype(int) + 3
            xs, ys = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1]))
            d = (c[1, 1] - c[2, 1]) * (c[0, 0] - c[2, 0]) + (c[2, 0] - c[1, 0]) * (c[0, 1] - c[2, 1])
            if abs(d) < 1e-9:
                continue
            a = ((c[1, 1] - c[2, 1]) * (xs + .5 - c[2, 0]) + (c[2, 0] - c[1, 0]) * (ys + .5 - c[2, 1])) / d
            b = ((c[2, 1] - c[0, 1]) * (xs + .5 - c[2, 0]) + (c[0, 0] - c[2, 0]) * (ys + .5 - c[2, 1])) / d
            edge = margin * max(np.ptp(c[:, 0]), np.ptp(c[:, 1]), 1) / abs(d)
            inside = (a > -edge) & (b > -edge) & (1 - a - b > -edge)
            area[ys[inside] % size, xs[inside] % size] = True
    return area


def with_border(area, free, steps=48):
    """The area grown step by step into the free pixels next to it."""
    for _ in range(steps):
        near = area | np.roll(area, 1, 0) | np.roll(area, -1, 0) | np.roll(area, 1, 1) | np.roll(area, -1, 1)
        area = area | (near & free)
    return area


image = bpy.data.images.load(source)
size = image.size[0]
pixels = np.empty(size * size * 4, np.float32)
image.pixels.foreach_get(pixels)
pixels = pixels.reshape(size, size, 4)
if pixels[..., 3].min() < 0.99:
    sys.exit("HELMET the hard hat was taken out of this texture already; start from the cleaned character")
colour = to_linear(pixels[..., :3])
r, g, b = (colour[..., i] for i in range(3))
blueness = np.where(b > 1e-4, (b - np.maximum(r, g * 0.9)) / np.maximum(b, 1e-4), 0)
gate = np.clip((blueness - 0.25) / 0.25, 0, 1)
head = used_area(size, True, 3)
head = with_border(head, (gate > 0.1) & ~used_area(size, False, 1))
outside = (gate > 0.9) & (b > 0.15) & ~head
gate = gate * head
strong = gate > 0.9
# pale reflections on the hard hat are only a little blue; they count when they touch its clear blue (eyes do not)
pale = np.clip((blueness - 0.06) / 0.14, 0, 1) * with_border(strong, head & (blueness > 0.06), 160)
blue = np.median(colour[strong & (b > np.percentile(b[strong], 50))], axis=0)
blue = blue / blue.max() * np.percentile(b[strong], 97)
share = np.clip((b - r) / (blue[2] - blue[0]), 0, 1) * np.maximum(gate, pale)
left = np.clip(colour - share[..., None] * blue, 0, 1)
gate = np.maximum(gate, pale)
# what is left over must be plain shine, not a blue glow
grey = np.minimum(left.min(axis=2) + 0.02, left.max(axis=2))[..., None]
left = left * (1 - gate[..., None]) + grey * gate[..., None]
result = np.dstack([to_srgb(left), share]).astype(np.float32)
print("HELMET blue %s, painted %.1f%% of the texture, other blue outside the head %.2f%%"
      % (np.round(to_srgb(blue), 2), 100 * (share > 0.1).mean(), 100 * outside.mean()))


def save(data, path):
    out = bpy.data.images.new(os.path.basename(path), size, size, alpha=True)
    out.alpha_mode = "CHANNEL_PACKED"
    out.pixels.foreach_set(data.astype(np.float32).ravel())
    out.filepath_raw, out.file_format = path, "PNG"
    out.save()


save(result, target)
for name, paint in PAINTS.items() if tests else ():
    seen = to_srgb(left + share[..., None] * to_linear(paint))
    save(np.dstack([seen, np.ones_like(share)]), os.path.join(tests[0], "test_%s.png" % name))
