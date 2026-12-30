"""Mine surroundings (STEP 119-B): the mountain ring, the boundary fence, trees, rocks, stumps and fallen logs, plus where they stand.
(광산 둘레: 산자락 고리, 경계 울타리, 나무·바위·그루터기·쓰러진 통나무와 그 배치)

Run:  blender -b --factory-startup --python ArtSource/Environment/environment.py
Writes Assets/_Game/Art/Models/Environment/*.fbx and ArtSource/Environment/layout.json (read by Unity's Set Up Surroundings).
Everything stands OUTSIDE the 60 x 60 m mine (ART_GUIDE 1.5): nothing covers building land or anything you tap.
Blender is Z up; Unity gets Y up. 1 unit = 1 m.
"""
import json
import math
import os
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, os.path.join(HERE, "..", "Tools"))
sys.path.insert(0, HERE)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix, Vector, noise  # noqa: E402

import kit  # noqa: E402
import nature_textures as nt  # noqa: E402
import trim_sheet  # noqa: E402

OUT = os.path.join(ROOT, "Assets", "_Game", "Art", "Models", "Environment")
LAYOUT = os.path.join(HERE, "layout.json")
MINE_HALF = 30.0         # the boundary walls stand on x, z = +-30
RING_START = 31.5        # the slopes start just outside the fence
RING_REACH = 96.0        # far enough that the camera never sees past it


def use_sheet(sheet):
    """kit cuts texture coordinates from one sheet at a time: the nature sheet or the buildings' trim sheet."""
    kit.ts = sheet


def plain_material(name):
    return bpy.data.materials.new(name)


# ---------------------------------------------------------------- the ring of slopes and snowy mountains

def edge_distance(x, y):
    """How far a point is outside the mine square, with rounded corners."""
    p = 8.0
    return (abs(x) ** p + abs(y) ** p) ** (1 / p) - RING_START


def ring_height(x, y):
    d = edge_distance(x, y)
    if d <= 0:
        return 0.03
    t = min(1.0, d / 46.0)
    rise = 30.0 * (t * t * (3 - 2 * t)) ** 1.15
    bumps = noise.fractal(Vector((x / 18.0, y / 18.0, 3.1)), 0.55, 2.0, 4) * min(1.0, d / 10.0) * (3.2 + 4.0 * t)
    return max(0.03, 0.03 + rise + bumps)


SLOPE_BANDS = ("M_SlopeRock", "M_SlopeSnow")   # rock up the slope, snow on the tops (at most 2 materials per model)


def band(h):
    return 0 if h < 21.0 else 1


def mountains(_):
    """The slopes: one mesh, three materials chosen per face by height (repeating textures laid from above, 8 m per repeat)."""
    step = 3.0
    n = int(RING_REACH * 2 / step)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    verts = {}
    for i in range(n + 1):
        for j in range(n + 1):
            x, y = -RING_REACH + i * step, -RING_REACH + j * step
            verts[(i, j)] = bm.verts.new((x, y, ring_height(x, y)))
    for i in range(n):
        for j in range(n):
            corners = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
            if all(edge_distance(verts[c].co.x, verts[c].co.y) < -1.5 for c in corners):
                continue          # inside the mine: the ground plane is there
            for tri in ((0, 1, 2), (0, 2, 3)):
                vs = [verts[corners[k]] for k in tri]
                f = bm.faces.new(vs)
                mid = sum((v.co for v in vs), Vector()) / 3
                f.material_index = band(mid.z + noise.noise(Vector((mid.x / 9.0, mid.y / 9.0, 7.7))) * 3.0)
                for loop in f.loops:
                    loop[uv].uv = (loop.vert.co.x / 8.0, loop.vert.co.y / 8.0)
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context="VERTS")
    for f in bm.faces:          # an open sheet: every face must look up at the sky
        f.normal_update()
        if f.normal.z < 0:
            f.normal_flip()
    mesh = bpy.data.meshes.new("Slopes")
    bm.to_mesh(mesh)
    bm.free()
    for name in SLOPE_BANDS:
        mesh.materials.append(bpy.data.materials.get(name) or plain_material(name))
    mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    ob = bpy.data.objects.new("Slopes", mesh)
    bpy.context.scene.collection.objects.link(ob)
    return ob


# ---------------------------------------------------------------- rough lumps (rocks, birch crowns)

def lump(p, radii, at, strip, subdiv, seed, rough=0.22, flat_bottom=True):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    off = Vector((seed * 7.31, seed * 3.17, seed * 1.93))
    for v in bm.verts:
        d = v.co.normalized()
        k = noise.fractal(d * 1.6 + off, 0.6, 2.0, 4) * rough
        v.co = Vector((d.x * radii[0], d.y * radii[1], d.z * radii[2])) * (1 + k)
    if flat_bottom:
        low = -0.06 - at[2]
        for v in bm.verts:
            v.co.z = max(v.co.z, low)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bm.normal_update()
    p._project(bm, strip)
    p._merge(bm, Matrix.Translation(at))


# ---------------------------------------------------------------- trees

def spruce(detail, height, seed):
    p = kit.Part("Spruce%d_LOD%d" % (seed, detail), detail, seed=seed)
    near = detail == 0
    rnd = random.Random(seed)
    p.lathe([(0, 0.2 * height / 8), (height * 0.35, 0.12 * height / 8), (height * 0.97, 0.03)], 8 if near else 5,
            (0, 0, 0), "bark", (0, 0, 1))
    tiers = 5 if near else 2
    base = height * 0.18
    for k in range(tiers):
        f = k / tiers
        z0 = base + (height - base) * f * 0.92
        top = base + (height - base) * min(1.0, (f + (1.6 if near else 1.2) / tiers) * 0.98)
        r = (1.0 - f) * height * 0.24 + 0.25
        h = top - z0
        prof = [(0, 0.12), (0.02, r), (h * 0.3, r * 0.62), (h, 0.02)] if near else [(0, 0.12), (0.02, r), (h, 0.02)]
        p.lathe(prof, 12 if near else 6, (0, 0, z0), "needles", (0, 0, 1))
    if not near:
        return p
    # bend the tier rims a little so the tree is not a perfect cone
    for v in p.bm.verts:
        if v.co.z > base:
            a = math.atan2(v.co.y, v.co.x)
            wobble = 1 + 0.08 * math.sin(a * 5 + rnd.uniform(0, 6))
            v.co.x *= wobble
            v.co.y *= wobble
    return p


def birch(detail, height, seed):
    p = kit.Part("Birch%d_LOD%d" % (seed, detail), detail, seed=seed)
    near = detail == 0
    rnd = random.Random(seed)
    p.lathe([(0, 0.14), (height * 0.5, 0.1), (height * 0.85, 0.05)], 8 if near else 5, (0, 0, 0), "birch", (0, 0, 1),
            wrap=True)
    crowns = ((0, 0, 0.62, 1.5), (0.6, 0.3, 0.75, 1.2), (-0.5, -0.4, 0.8, 1.1), (0.1, -0.2, 0.9, 0.95)) if near \
        else ((0, 0, 0.65, 1.6), (0.1, 0, 0.85, 1.2))
    for k, (x, y, fz, rr) in enumerate(crowns):
        lump(p, (rr, rr * 0.9, rr * 1.1), (x, y, height * fz), "leaves", 2 if near else 1, seed * 10 + k, 0.3, False)
    if near:
        for k in range(3):
            a = rnd.uniform(0, 2 * math.pi)
            d = (math.cos(a) * 0.8, math.sin(a) * 0.8, 0.6)
            p.lathe([(0, 0.04), (1.0, 0.015)], 5, (0, 0, height * (0.45 + 0.1 * k)), "birch", d, wrap=True)
    return p


def rock(detail, size, seed):
    p = kit.Part("Rock%d_LOD%d" % (seed, detail), detail, seed=seed)
    lump(p, (size, size * 0.8, size * 0.6), (0, 0, size * 0.2), "rock", 3 if detail == 0 else 1, seed, 0.3)
    return p


def stump(detail):
    p = kit.Part("Stump_LOD%d" % detail, detail, seed=71)
    near = detail == 0
    p.lathe([(0, 0.42), (0.1, 0.36), (0.45, 0.3), (0.5, 0.28)] if near else [(0, 0.4), (0.5, 0.3)], 10 if near else 6,
            (0, 0, 0), "bark", (0, 0, 1))
    if near:
        for k in range(4):   # roots
            a = k * math.pi / 2 + 0.4
            p.lathe([(0, 0.1), (0.55, 0.03)], 5, (math.cos(a) * 0.25, math.sin(a) * 0.25, 0.08), "bark",
                    (math.cos(a), math.sin(a), -0.25))
    return p


def fallen_log(detail):
    p = kit.Part("FallenLog_LOD%d" % detail, detail, seed=81)
    near = detail == 0
    p.lathe([(-2.0, 0.24), (-1.9, 0.27), (1.8, 0.22), (2.0, 0.2)] if near else [(-2.0, 0.26), (2.0, 0.21)],
            10 if near else 6, (0, 0, 0.24), "bark", (1, 0, 0))
    if near:
        for x, a in ((-0.8, 0.9), (0.4, -1.1), (1.2, 0.6)):   # broken branch stubs
            p.lathe([(0, 0.06), (0.4, 0.03)], 5, (x, 0, 0.3), "bark", (0, math.sin(a), math.cos(a)))
    return p


# ---------------------------------------------------------------- the boundary fence: one 60 m side, used four times

def fence_side(detail):
    p = kit.Part("Fence_LOD%d" % detail, detail, seed=91)
    near = detail == 0
    span = 3.0
    posts = int(MINE_HALF * 2 / span) + 1
    for k in range(posts):
        x = -MINE_HALF + k * span
        painted = k % 5 == 0
        p.log(1.3, 0.1, (x, 0, 0.65), (0, 0, 1)) if near else p.box((0.2, 0.2, 1.3), (x, 0, 0.65), "log", 0)
        if painted:            # yellow-painted posts keep the mine's edge easy to see
            p.box((0.24, 0.24, 0.32), (x, 0, 1.12), "yellow", 0.01 if near else 0)
    for z in (0.45, 0.95):
        for k in range(posts - 1):
            x = -MINE_HALF + (k + 0.5) * span
            if near:
                p.log(span + 0.1, 0.065, (x, 0, z), (1, 0, 0))
            else:
                p.box((span, 0.12, 0.12), (x, 0, z), "log", 0)
    return p


# ---------------------------------------------------------------- export and layout

def export(name, makers, mat):
    kit.new_scene()
    root = kit.empty(name)
    material = mat()          # one material for every part (a second copy would become a second material in Unity)
    for make in makers:
        make(material, root)
    path = os.path.join(OUT, name + ".fbx")
    kit.export_fbx(path, root)
    for ob in root.children_recursive:
        if ob.type == "MESH":
            d = ob.dimensions
            print("TRIS", ob.name, kit.triangles(ob), "size %.1f x %.1f x %.1f" % (d.x, d.y, d.z))


SPRUCES = {"SpruceA": (6.5, 1), "SpruceB": (8.5, 2), "SpruceC": (10.5, 3)}
BIRCHES = {"Birch": (8.0, 4)}
ROCKS = {"RockA": (0.7, 11), "RockB": (1.2, 12), "RockC": (1.8, 13), "RockD": (2.6, 14)}


def layout():
    """Where every tree, rock, stump and log stands: seeded, outside the fence, on the lower slopes (heights from the ring)."""
    rnd = random.Random(1190)
    placed = []

    def free(x, y, gap):
        return all((x - q["x"]) ** 2 + (y - q["z"]) ** 2 > gap * gap for q in placed)

    def scatter(models, count, near, far, max_height, gap, scale):
        tries = 0
        made = 0
        while made < count and tries < count * 60:
            tries += 1
            x, y = rnd.uniform(-RING_REACH * 0.7, RING_REACH * 0.7), rnd.uniform(-RING_REACH * 0.7, RING_REACH * 0.7)
            d = edge_distance(x, y)
            if d < near or d > far or ring_height(x, y) > max_height or not free(x, y, gap):
                continue
            placed.append({"model": rnd.choice(models), "x": round(x, 2), "z": round(y, 2),
                           "y": round(ring_height(x, y) - 0.05, 2), "turn": round(rnd.uniform(0, 360), 1),
                           "scale": round(rnd.uniform(*scale), 2)})
            made += 1

    scatter(list(SPRUCES), 150, 2.0, 26.0, 9.0, 2.6, (0.8, 1.25))
    scatter(list(BIRCHES), 45, 1.5, 16.0, 5.0, 3.0, (0.85, 1.15))
    scatter(list(ROCKS), 60, 0.8, 24.0, 9.0, 2.2, (0.7, 1.3))
    scatter(["Stump"], 14, 1.0, 12.0, 4.0, 1.5, (0.8, 1.2))
    scatter(["FallenLog"], 10, 1.5, 12.0, 4.0, 4.5, (0.85, 1.15))
    with open(LAYOUT, "w", encoding="utf-8") as f:
        json.dump({"note": "made by ArtSource/Environment/environment.py; read by Tools > Gold Mine Frontier > Set Up Surroundings",
                   "items": placed}, f, indent=1)
    print("LAYOUT", len(placed), "items")


def build():
    os.makedirs(OUT, exist_ok=True)
    nature = lambda: plain_material("M_Nature")   # noqa: E731
    use_sheet(nt)
    export("Mountains", [lambda m, r: setattr(mountains(m), "parent", r)], nature)
    for name, (h, seed) in SPRUCES.items():
        export(name, [lambda m, r, d=d, h=h, s=seed: spruce(d, h, s).finish(m, r) for d in (0, 1)], nature)
    for name, (h, seed) in BIRCHES.items():
        export(name, [lambda m, r, d=d, h=h, s=seed: birch(d, h, s).finish(m, r) for d in (0, 1)], nature)
    for name, (size, seed) in ROCKS.items():
        export(name, [lambda m, r, d=d, z=size, s=seed: rock(d, z, s).finish(m, r) for d in (0, 1)], nature)
    export("Stump", [lambda m, r, d=d: stump(d).finish(m, r) for d in (0, 1)], nature)
    export("FallenLog", [lambda m, r, d=d: fallen_log(d).finish(m, r) for d in (0, 1)], nature)
    use_sheet(trim_sheet)
    export("Fence", [lambda m, r, d=d: fence_side(d).finish(m, r) for d in (0, 1)], lambda: plain_material("M_BuildingTrim"))
    layout()


if __name__ == "__main__":
    build()
