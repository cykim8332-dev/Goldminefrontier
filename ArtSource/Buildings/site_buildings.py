"""Ore storage, guard post, fuel tank and ore vein (STEP 119-A), all on the buildings' shared trim sheet.
(광석 저장소·경비 초소·연료 탱크·광맥: 건물 공용 텍스처 하나로 만든다)

Run:  blender -b --factory-startup --python ArtSource/Buildings/site_buildings.py
The trim sheet textures are read, never written again (the gold vault script owns them).
Blender is Z up; a model's FRONT looks to -Y here and becomes +Z in Unity. 1 unit = 1 m, pivot bottom centre.
"""
import math
import os
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, os.path.join(HERE, "..", "Tools"))

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix, Vector, noise  # noqa: E402

import kit  # noqa: E402

MODELS = os.path.join(ROOT, "Assets", "_Game", "Art", "Models")
BUILDINGS = os.path.join(MODELS, "Buildings")
MINING = os.path.join(MODELS, "Mining")


def material():
    paths = {k: os.path.join(BUILDINGS, "T_BuildingTrim_%s.png" % k) for k in ("BaseColor", "Normal", "MetallicSmoothness")}
    for kind, path in paths.items():
        img = bpy.data.images.load(path)
        img.colorspace_settings.name = "sRGB" if kind == "BaseColor" else "Non-Color"
    return kit.trim_material("M_BuildingTrim", paths)


# ---------------------------------------------------------------- lumps (ore heaps, rocks)

def lump(p, radii, at, strip, subdiv, seed, rough=0.22, floor=0.0, sink=0.08):
    """A rough rock: a noisy ball; everything under 'floor' is pressed flat, and the faces lying on it become one bottom face."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    off = Vector((seed * 7.31, seed * 3.17, seed * 1.93))
    for v in bm.verts:
        d = v.co.normalized()
        n = noise.fractal(d * 1.6 + off, 0.6, 2.0, 4) * rough + noise.noise(d * 4.5 + off) * rough * 0.35
        v.co = Vector((d.x * radii[0], d.y * radii[1], d.z * radii[2])) * (1 + n)
    low = floor - at[2] - sink
    for v in bm.verts:
        if v.co.z < low:
            v.co.z = low
    flat = [f for f in bm.faces if all(abs(v.co.z - low) < 1e-4 for v in f.verts)]
    bmesh.ops.delete(bm, geom=flat, context="FACES_ONLY")
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context="VERTS")
    rim = [e for e in bm.edges if e.is_boundary]
    if rim:   # one flat face closes the bottom: the rock is a closed piece, the hidden bottom costs few triangles
        bmesh.ops.holes_fill(bm, edges=rim, sides=0)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    p._project(bm, strip)
    p._merge(bm, Matrix.Translation(at))


def shard(p, at, normal, length, width, turn, strip="gold"):
    """A flat gold streak lying on a rock face."""
    n = Vector(normal).normalized()
    frame = Matrix.Rotation(turn, 3, n) @ n.to_track_quat("Z", "Y").to_matrix()   # a pure turn: the box stays outside-out
    p.box((length, width, 0.05), Vector(at) + n * 0.01, strip, 0.0, frame)


# ---------------------------------------------------------------- ore storage: 8 x 6 m, height 3 m

def ore_storage(detail):
    p = kit.Part("OreStorage_LOD%d" % detail, detail, seed=21)
    near = detail == 0
    pad = 0.16
    # steel deck plates, 2 m x 1.5 m each, so the texture is not stretched
    for i in range(4):
        for j in range(4):
            p.box((1.98, 1.48, pad), (-3 + 2 * i, -2.25 + 1.5 * j, pad / 2), "steel", 0.01)
    back, depth, wall_h = 2.75, 5.0, 1.7
    bays = (-2.66, 0.0, 2.66)                  # bay middles; walls between them
    walls_x = (-3.82, -1.28, 1.28, 3.82)
    post = 0.13
    # timber bin walls: log posts, planks between them
    for x in walls_x:
        for y in (back, back - depth / 2, back - depth + 0.2):
            p.log(wall_h + 0.3, post, (x, y, pad + (wall_h + 0.3) / 2), (0, 0, 1))
        for k in range(int(wall_h / 0.32)):
            p.box((0.09, depth - 0.1, 0.30), (x, back - depth / 2 + 0.1, pad + 0.17 + 0.32 * k), "plank", 0.01, grain=1)
    for x in (-2.64, 0, 2.64):
        p.log(wall_h + 0.3, post, (x, back, pad + (wall_h + 0.3) / 2), (0, 0, 1))
    for k in range(int(wall_h / 0.32)):
        p.box((7.64, 0.09, 0.30), (0, back + 0.03, pad + 0.17 + 0.32 * k), "plank", 0.01)
    # a log along the top of every wall
    for x in walls_x:
        p.log(depth, 0.1, (x, back - depth / 2 + 0.1, pad + wall_h + 0.05), (0, 1, 0))
    p.log(7.8, 0.1, (0, back + 0.03, pad + wall_h + 0.05), (1, 0, 0))
    # ore heaps, one per bay
    for i, x in enumerate(bays):
        lump(p, (1.05, 1.9, 1.15 - 0.15 * i), (x, 0.55, pad), "stone", 3 if near else 1, 11 + i, 0.18, floor=pad)
    # lamp post with a lantern and a sign board over the middle wall
    p.log(2.6, 0.08, (3.82, back - depth + 0.2, pad + 1.3 + 0.2), (0, 0, 1))
    p.box((0.5, 0.08, 0.06), (3.6, back - depth + 0.2, pad + 2.75), "steel", 0.006)
    p.box((0.16, 0.16, 0.24), (3.42, back - depth + 0.2, pad + 2.6), "glow", 0.01)
    p.box((2.0, 0.07, 0.5), (0, back + 0.11, pad + wall_h + 0.55), "plank", 0.01)
    for x in (-0.8, 0.8):
        p.box((0.08, 0.08, 0.55), (x, back + 0.11, pad + wall_h + 0.25), "steel", 0.006)
    if near:   # a few loose stones in front of the bays
        rnd = random.Random(5)
        for k in range(10):
            x = rnd.uniform(-3.5, 3.5)
            y = rnd.uniform(-2.6, -1.9)
            lump(p, (0.2, 0.16, 0.13), (x, y, pad), "stone", 2, 40 + k, 0.25, floor=pad)
    return p


# ---------------------------------------------------------------- guard post: 4 x 4 m, height 4 m

LOG_R, COURSE = 0.14, 0.26


def guard_post(detail):
    p = kit.Part("GuardPost_LOD%d" % detail, detail, seed=31)
    near = detail == 0
    floor, courses, wall = 0.28, 7, 1.15     # cabin 2.6 m wide, porch in front
    top = floor + COURSE * courses + 0.05
    for side in (-1, 1):     # stone foundation: kerbs
        p.box((3.7, 0.4, floor), (0, side * 1.65, floor / 2), "stone", 0.04)
        p.box((0.4, 2.9, floor), (side * 1.65, 0, floor / 2), "stone", 0.04)
    p.box((2.9, 2.9, floor - 0.02), (0, 0, floor / 2 - 0.01), "dark", 0)
    cy = 0.35                # the cabin sits back; the porch is in front (-Y)
    p.box((2.2, 2.2, top - floor), (0, cy, (top + floor) / 2), "dark", 0)
    for i in range(courses):
        z = floor + LOG_R + COURSE * i
        for side in (-1, 1):
            p.log(2.9, LOG_R, (side * wall, cy, z), (0, 1, 0))
            p.log(2.9, LOG_R, (0, cy + side * wall, z + COURSE / 2 - 0.02), (1, 0, 0))
    # plank door and side windows
    p.box((0.9, 0.08, 1.75), (0, cy - wall - 0.15, floor + 0.88), "plank", 0.012, grain=2)
    p.box((1.05, 0.06, 0.12), (0, cy - wall - 0.17, floor + 1.80), "plank", 0.01)
    if near:
        p.box((0.06, 0.06, 0.06), (0.32, cy - wall - 0.21, floor + 0.9), "steel", 0.0)
    for side in (-1, 1):
        p.box((0.06, 0.62, 0.5), (side * (wall + 0.15), cy, floor + 1.15), "glow", 0)
        p.box((0.08, 0.80, 0.08), (side * (wall + 0.17), cy, floor + 1.44), "plank", 0.01)
        p.box((0.08, 0.80, 0.08), (side * (wall + 0.17), cy, floor + 0.86), "plank", 0.01)
    # porch: plank floor, two log posts
    p.box((2.9, 1.0, 0.08), (0, -1.15, floor + 0.04), "plank", 0.01)
    for x in (-1.25, 1.25):
        p.log(top - floor + 0.2, 0.09, (x, -1.55, floor + (top - floor + 0.2) / 2), (0, 0, 1))
    # roof: two corrugated sheets over cabin and porch, ridge along Y
    ridge, eave, half = 3.78, top + 0.05, 1.75
    length = 3.75
    rise = ridge - eave
    angle, slope = math.atan2(rise, half), math.hypot(rise, half)
    ymid = 0.0
    for side in (-1, 1):
        p.prism([(-1.35, top - 0.1), (1.35, top - 0.1), (1.35, eave + rise * (1 - 1.35 / half) - 0.03),
                 (0, ridge - 0.05), (-1.35, eave + rise * (1 - 1.35 / half) - 0.03)], 0.16,
                (0, cy + side * wall if side > 0 else -1.55, 0), "plank")
        tilt = Matrix.Rotation(side * angle, 4, "Y")
        mid = Matrix.Translation((side * half / 2, ymid, (ridge + eave) / 2 + 0.03))
        p.wavy_sheet(length, slope, 0.035, 16, 0.02, mid @ tilt @ Matrix.Rotation(side * math.pi / 2, 4, "Z"))
        turn = tilt.to_3x3()
        for y in (-1, 1):
            p.box((slope, 0.07, 0.16), mid.translation + turn @ Vector((0, y * (length / 2 - 0.02), -0.05)), "plank", 0.012, turn)
    p.lathe([(-length / 2 + ymid - 0.04, 0.09), (length / 2 + ymid + 0.04, 0.09)], 8 if near else 5, (0, 0, ridge + 0.04), "steel", (0, 1, 0))
    # lantern by the door, alarm bell on the porch post, bench and a rifle rack
    p.box((0.13, 0.13, 0.2), (0.62, cy - wall - 0.2, floor + 1.95), "glow", 0.01)
    p.box((0.18, 0.16, 0.03), (0.62, cy - wall - 0.2, floor + 2.07), "steel", 0.006)
    p.box((0.45, 0.06, 0.05), (-1.25, -1.62, top - 0.15), "steel", 0.006)
    p.lathe([(0, 0.06), (0.06, 0.12), (0.22, 0.15)], 12 if near else 6, (-1.25, -1.82, top - 0.12), "gold", (0, 0, -1),
            cap="dark")
    p.box((1.2, 0.36, 0.07), (-0.75, -0.95, floor + 0.45), "plank", 0.01)
    for x in (-1.25, -0.25):
        p.box((0.07, 0.3, 0.4), (x, -0.95, floor + 0.22), "plank", 0.006)
    if near:
        p.box((0.06, 0.5, 0.06), (wall + 0.2, cy + 0.9, floor + 1.0), "plank", 0.006)
        for k, (y, z) in enumerate(((0, 0), (0.3, 0), (0.6, 0), (0.15, 0.24), (0.45, 0.24), (0.3, 0.47))):
            p.log(0.7, 0.11, (-wall - 0.3, cy - 0.3 + y, floor + 0.12 + z), (1, 0, 0))   # firewood beside the cabin
    # chimney pipe
    p.lathe([(0, 0.09), (0.62, 0.09)], 8 if near else 5, (0.8, cy + 0.6, ridge - 0.55), "steel", (0, 0, 1))
    return p


# ---------------------------------------------------------------- fuel tank: 4 x 4 m, height up to 4 m

def fuel_tank(detail):
    p = kit.Part("FuelTank_LOD%d" % detail, detail, seed=41)
    near = detail == 0
    floor = 0.22
    for side in (-1, 1):     # stone kerb pad with a dark middle (a spill tray)
        p.box((3.8, 0.35, floor), (0, side * 1.72, floor / 2), "stone", 0.03)
        p.box((0.35, 3.1, floor), (side * 1.72, 0, floor / 2), "stone", 0.03)
    p.box((3.1, 3.1, floor - 0.04), (0, 0, (floor - 0.04) / 2), "dark", 0)
    # tank on two saddles, axis along X
    r, half, cz = 0.95, 1.45, floor + 0.35 + 0.95
    sides = 48 if near else 12
    prof = [(-half - 0.28, 0.05), (-half - 0.22, 0.45), (-half - 0.1, 0.82), (-half, r), (half, r), (half + 0.1, 0.82),
            (half + 0.22, 0.45), (half + 0.28, 0.05)] if near else [(-half - 0.25, 0.3), (-half, r), (half, r), (half + 0.25, 0.3)]
    p.lathe(prof, sides, (0, 0, cz), "steel_rivet", (1, 0, 0))
    for x in (-1, 1):        # steel bands round the tank
        p.lathe([(-0.07, r + 0.025), (0.07, r + 0.025)], sides, (x * 0.95, 0, cz), "steel", (1, 0, 0), cap="yellow")
    for x in (-0.95, 0.95):
        p.box((0.28, 1.6, 0.45), (x, 0, floor + 0.22), "steel", 0.02)
        p.box((0.28, 1.3, 0.35), (x, 0, floor + 0.55), "steel", 0.02)
    # man-hole and vent on top
    p.lathe([(0, 0.26), (0.16, 0.26)], 16 if near else 8, (0.4, 0, cz + r - 0.05), "steel", (0, 0, 1), cap="steel")
    p.lathe([(0, 0.05), (0.45, 0.05)], 8 if near else 5, (-0.7, 0, cz + r - 0.05), "steel", (0, 0, 1))
    p.lathe([(0, 0.11), (0.08, 0.11)], 8 if near else 5, (-0.7, 0, cz + r + 0.4), "steel", (0, 0, 1), cap="dark")
    # ladder at the right end and a rail on top
    lx = half + 0.36
    for y in (-0.22, 0.22):
        p.box((0.05, 0.05, cz + r + 0.9 - floor), (lx, y, (cz + r + 0.9 + floor) / 2), "steel", 0.0)
    for k in range(7 if near else 3):
        z = floor + 0.35 + k * (0.32 if near else 0.75)
        p.box((0.04, 0.44, 0.04), (lx, 0, z), "steel", 0.0)
    for y in (-0.5, 0.5):
        p.box((1.6, 0.04, 0.04), (0.6, y, cz + r + 0.75), "yellow", 0.0)
        for x in (-0.15, 0.6, 1.35):
            p.box((0.04, 0.04, 0.75), (x, y, cz + r + 0.38), "yellow", 0.0)
    # yellow fuel pump in front with a hose and a nozzle
    p.box((0.6, 0.45, 1.25), (-1.05, -1.25, floor + 0.62), "yellow", 0.03)
    p.box((0.46, 0.04, 0.32), (-1.05, -1.48, floor + 1.0), "glow", 0)
    p.box((0.66, 0.5, 0.06), (-1.05, -1.25, floor + 1.28), "steel", 0.01)
    p.lathe([(0, 0.035), (1.1, 0.035)], 6 if near else 4, (-1.05, -0.95, floor + 0.55), "steel", (0, 1, 0))
    if near:
        hose = [(-0.75, -1.5, 1.05), (-0.62, -1.6, 0.7), (-0.6, -1.55, 0.35), (-0.7, -1.47, 0.2)]
        for a, b in zip(hose, hose[1:]):
            a, b = Vector(a), Vector(b)
            p.lathe([(0, 0.03), ((b - a).length, 0.03)], 6, a + Vector((0, 0, floor)), "steel", tuple(b - a))
        p.box((0.06, 0.08, 0.22), (-0.75, -1.5, floor + 1.0), "steel", 0.006)
    # feed pipe from the tank bottom to the pump, with a valve wheel
    p.lathe([(0, 0.05), (0.7, 0.05)], 10 if near else 5, (-1.05, -0.25, floor + 0.3), "steel", (0, -1, 0))
    p.lathe([(-0.06, 0.08), (0.06, 0.08)], 12 if near else 6, (-1.05, -0.6, floor + 0.3), "steel", (0, -1, 0), cap="yellow")
    if near:
        p.lathe([(0, 0.02), (0.18, 0.02)], 6, (-1.05, -0.6, floor + 0.3), "steel", (0, 0, 1))
        p.lathe([(-0.02, 0.13), (0.02, 0.13)], 16, (-1.05, -0.6, floor + 0.5), "steel", (0, 0, 1), cap="yellow")
    # oil drums on a wooden pallet in front, one lying behind the tank
    pallet = (0.8, -1.32)
    for k in range(5):
        p.box((1.15, 0.12, 0.03), (pallet[0], pallet[1] - 0.3 + 0.15 * k, floor + 0.13), "plank", 0.004)
    for x in (-0.5, 0.0, 0.5):
        p.box((0.1, 0.72, 0.1), (pallet[0] + x, pallet[1], floor + 0.06), "plank", 0.006)
    drum = [(0, 0.27), (0.02, 0.29), (0.05, 0.29), (0.06, 0.28), (0.3, 0.28), (0.31, 0.29), (0.33, 0.28), (0.55, 0.28),
            (0.56, 0.29), (0.58, 0.28), (0.82, 0.28), (0.83, 0.29), (0.86, 0.29), (0.88, 0.27)] if near else [(0, 0.29), (0.88, 0.29)]
    for k, x in enumerate((-0.31, 0.31)):
        p.lathe(drum, 32 if near else 8, (pallet[0] + x, pallet[1], floor + 0.145), "steel" if k else "roof", (0, 0, 1),
                cap="yellow" if k else "dark")
    p.lathe(drum, 32 if near else 8, (-0.6, 1.3, floor + 0.29), "roof", (1, 0, 0), cap="dark")
    return p


# ---------------------------------------------------------------- ore vein: 8 x 7 m, 2.4 m high (scaled in Unity to each vein)

VEIN_SIZE = (8.0, 7.0, 2.4)


def vein_rock(detail):
    p = kit.Part("OreVein_LOD%d" % detail, detail, seed=51)
    near = detail == 0
    lump(p, (3.55, 3.0, 2.3), (0, 0, 0), "stone", 4 if near else 3, 3, 0.2)
    for k, (x, y, rr) in enumerate(((2.9, -2.3, 0.75), (-3.1, -1.6, 0.6), (-1.0, 2.9, 0.55), (3.2, 1.4, 0.5), (0.6, -2.9, 0.45))):
        lump(p, (rr * 1.2, rr, rr * 0.9), (x, y, 0), "stone", 3 if near else 1, 20 + k, 0.25)
    return p


def vein_gold(detail, rock):
    """Gold streaks laid on the rock surface (a gold-rich vein keeps them, a plain one hides them in Unity)."""
    p = kit.Part("OreVeinGold_LOD%d" % detail, detail, seed=61)
    rnd = random.Random(9)
    mesh = rock.data
    faces = [f for f in mesh.polygons if f.normal.z > -0.2 and f.center.z > 0.4]
    count = 16 if detail == 0 else 8
    for _ in range(count):
        f = faces[rnd.randrange(len(faces))]
        shard(p, f.center, f.normal, rnd.uniform(0.5, 0.95), rnd.uniform(0.08, 0.14), rnd.uniform(0, math.pi))
    outside_out(p.bm)
    return p


def outside_out(bm):
    """Blender's normal fixing sometimes turns a very thin box inside out; each piece is checked by its volume and turned back."""
    seen = set()
    for start in bm.faces:
        if start in seen:
            continue
        piece, stack = [], [start]
        seen.add(start)
        while stack:
            f = stack.pop()
            piece.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen:
                        seen.add(g)
                        stack.append(g)
        c = piece[0].verts[0].co.copy()
        volume = sum((f.verts[0].co - c).dot((f.verts[i].co - c).cross(f.verts[i + 1].co - c))
                     for f in piece for i in range(1, len(f.verts) - 1))
        if volume < 0:
            bmesh.ops.reverse_faces(bm, faces=piece)


# ---------------------------------------------------------------- build all

def export(name, folder, parts, mat):
    kit.new_scene()
    mat = material()
    root = kit.empty(name)
    objs = []
    for make in parts:
        objs.append(make(mat, root))
    kit.export_fbx(os.path.join(folder, name + ".fbx"), root)
    for ob in root.children_recursive:
        if ob.type == "MESH":
            vs = [ob.matrix_world @ v.co for v in ob.data.vertices]
            lo = [min(v[i] for v in vs) for i in range(3)]
            hi = [max(v[i] for v in vs) for i in range(3)]
            print("TRIS", ob.name, kit.triangles(ob), "x %.2f..%.2f  y %.2f..%.2f  z %.2f..%.2f" % (lo[0], hi[0], lo[1], hi[1], lo[2], hi[2]))


def build():
    for name, make in (("OreStorage", ore_storage), ("GuardPost", guard_post), ("FuelTank", fuel_tank)):
        export(name, BUILDINGS, [lambda m, r, d=d, make=make: make(d).finish(m, r) for d in (0, 1)], None)

    def rock_and_gold(m, r):
        made = []
        for d in (0, 1):
            rock = vein_rock(d).finish(m, r)
            made += [rock, vein_gold(d, rock).finish(m, r)]
        # the close rock decides the middle: every part moves so that it sits on the pivot
        vs = [v.co for v in made[0].data.vertices]
        shift = Vector((-(min(v.x for v in vs) + max(v.x for v in vs)) / 2, -(min(v.y for v in vs) + max(v.y for v in vs)) / 2, 0))
        for ob in made:
            ob.data.transform(Matrix.Translation(shift))
    os.makedirs(MINING, exist_ok=True)
    export("OreVein", MINING, [rock_and_gold], None)


if __name__ == "__main__":
    build()
