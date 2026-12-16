"""Gold vault (STEP 112): log walls, rusty roof, riveted steel front, round vault door on a hinge.
(금 창고: 통나무 벽, 녹슨 지붕, 강철 앞면, 경첩으로 열리는 둥근 금고 문)

Run:  blender -b --factory-startup --python ArtSource/Buildings/gold_vault.py
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, os.path.join(HERE, "..", "Tools"))

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import kit  # noqa: E402
import trim_sheet  # noqa: E402

MODELS = os.path.join(ROOT, "Assets", "_Game", "Art", "Models", "Buildings")
LOG_R, COURSE, COURSES, WALL = 0.15, 0.27, 8, 1.45     # log radius, height step, rows, wall centre line
FLOOR = 0.3
WALL_TOP = FLOOR + COURSE * COURSES + 0.06
EAVE, RIDGE, ROOF_HALF, ROOF_LEN = WALL_TOP - 0.10, WALL_TOP + 1.10, 1.94, 3.9
DOOR_Z, HINGE = 1.38, Vector((-0.93, -1.80, 1.38))


def body(detail):
    p = kit.Part("GoldVault_LOD%d" % detail, detail)
    near = detail == 0
    for side in (-1, 1):     # foundation: four kerbs, so the stones are not stretched over one big top
        p.box((3.8, 0.44, FLOOR), (0, side * 1.68, FLOOR / 2), "stone", 0.04)
        p.box((0.44, 2.92, FLOOR), (side * 1.68, 0, FLOOR / 2), "stone", 0.04)
    p.box((2.8, 2.8, WALL_TOP - FLOOR), (0, 0, (WALL_TOP + FLOOR) / 2), "dark", 0)
    for i in range(COURSES):
        z = FLOOR + LOG_R + COURSE * i
        for side in (-1, 1):
            p.log(3.62, LOG_R, (side * WALL, 0, z), (0, 1, 0))
            top = i == COURSES - 1   # the top one is shorter: it must stay under the roof
            p.log(3.05 if top else 3.62, LOG_R, (0, side * WALL, z + COURSE / 2 - 0.02), (1, 0, 0))

    for side in (-1, 1):     # sill beam under the raised front and back logs
        p.box((2.7, 0.24, 0.16), (0, side * WALL, FLOOR + 0.07), "plank", 0.012)

    # gables and roof
    rise, run = RIDGE - EAVE, ROOF_HALF
    angle, slope = math.atan2(rise, run), math.hypot(rise, run)
    for side in (-1, 1):
        half = 1.62
        p.prism([(-half, WALL_TOP - 0.12), (half, WALL_TOP - 0.12), (half, EAVE + rise * (1 - half / run) - 0.03),
                 (0, RIDGE - 0.05), (-half, EAVE + rise * (1 - half / run) - 0.03)], 0.18, (0, side * WALL, 0), "plank")
        # roof sheet: waves run along the ridge, the slope goes down to the side
        tilt = Matrix.Rotation(side * angle, 4, "Y")
        mid = Matrix.Translation((side * run / 2, 0, (RIDGE + EAVE) / 2 + 0.03))
        p.wavy_sheet(ROOF_LEN, slope, 0.035, 18, 0.022, mid @ tilt @ Matrix.Rotation(side * math.pi / 2, 4, "Z"))
        turn = tilt.to_3x3()
        for y in ((-1.35, 0.0, 1.35) if near else (0.0,)):
            p.box((slope - 0.05, 0.16, 0.035), mid.translation + turn @ Vector((0, y, 0.05)), "steel_rivet", 0.008, turn)
        for y in (-1, 1):   # boards along the gable edge
            p.box((slope, 0.07, 0.17), mid.translation + turn @ Vector((0, y * (ROOF_LEN / 2 - 0.02), -0.05)), "plank", 0.012, turn)
    for side in (-1, 1):     # plate that closes the ridge at both ends
        p.prism([(-0.17, RIDGE - 0.16), (0, RIDGE - 0.27), (0.17, RIDGE - 0.16), (0.10, RIDGE + 0.02), (-0.10, RIDGE + 0.02)],
                0.05, (0, side * (ROOF_LEN / 2 + 0.005), 0), "steel")
    p.lathe([(-ROOF_LEN / 2 - 0.045, 0.10), (ROOF_LEN / 2 + 0.045, 0.10)], 10 if near else 6, (0, 0, RIDGE + 0.05), "gold", (0, 1, 0))

    # riveted steel front with a frame around the door
    for i in range(5):       # five plates, each as high as the riveted strip
        p.box((2.5, 0.2, 0.43), (0, -1.60, FLOOR + 0.216 + 0.432 * i), "steel_rivet", 0.012)
    for x in (-1, 1):
        p.box((0.22, 0.12, 2.2), (x * 1.22, -1.68, FLOOR + 1.1), "steel_rivet", 0.015)
    n = 32 if near else 12
    p.lathe([(0, 0.80), (0, 1.0), (0.10, 1.0), (0.13, 0.95), (0.13, 0.80)] if near else [(0, 1.0), (0.1, 1.0)],
            n, (0, -1.69, DOOR_Z), "steel", (0, -1, 0), cap="dark")

    # side straps
    for side in (-1, 1):
        for y in (-0.8, 0.8):
            p.box((0.05, 0.14, WALL_TOP - FLOOR), (side * (WALL + LOG_R + 0.01), y, (WALL_TOP + FLOOR) / 2), "steel_rivet", 0.01)

    # gold bars sign on the front gable: the building reads as "gold" from afar
    bar = [(-0.21, 0), (0.21, 0), (0.15, 0.17), (-0.15, 0.17)]
    for x, z in ((-0.23, 0), (0.23, 0), (0, 0.19)):
        p.prism(bar, 0.16, (x, -WALL - 0.14, WALL_TOP + 0.20 + z), "gold")
    p.box((1.06, 0.09, 0.07), (0, -WALL - 0.13, WALL_TOP + 0.16), "steel", 0.01)

    # vent pipe, and lanterns beside the door
    p.lathe([(0, 0.11), (0.62, 0.11)], 10 if near else 6, (0.95, 0.75, RIDGE - 0.62), "steel", (0, 0, 1))
    p.lathe([(0, 0.17), (0.05, 0.17), (0.14, 0.03)], 10 if near else 6, (0.95, 0.75, RIDGE + 0.02), "steel", (0, 0, 1))
    if near:
        for x in (-1, 1):
            p.box((0.15, 0.14, 0.03), (x * 1.22, -1.81, 2.06), "steel", 0.006)
            p.box((0.10, 0.10, 0.19), (x * 1.22, -1.81, 1.95), "glow", 0.01)
            p.box((0.13, 0.13, 0.03), (x * 1.22, -1.81, 1.84), "steel", 0.006)
    return p


def door(detail):
    """Built closed, with its turning point on the hinge line."""
    p = kit.Part("GoldVault_Door_LOD%d" % detail, detail, seed=7)
    near = detail == 0
    front = Vector((0, -1.80, DOOR_Z))
    out = (0, -1, 0)
    if near:
        p.lathe([(-0.06, 0.78), (0.03, 0.78), (0.06, 0.74), (0.06, 0.66), (0.03, 0.63)], 32, front, "steel", out)
        p.lathe([(0.02, 0.645), (0.075, 0.635), (0.075, 0.56), (0.02, 0.55)], 32, front, "gold", out, cap="steel")
        p.lathe([(0.02, 0.50), (0.09, 0.46), (0.09, 0.14)], 24, front, "steel", out)
        for i in range(8):   # locking bolts
            a = math.radians(22.5 + 45 * i)
            at = front + Vector((math.cos(a) * 0.70, -0.055, math.sin(a) * 0.70))
            p.lathe([(0, 0.045), (0.03, 0.045), (0.045, 0.03)], 8, at, "steel", out)
        ring, hub = 0.30, front + Vector((0, -0.15, 0))
        p.lathe([(-0.07, 0.06), (0.02, 0.06), (0.035, 0.045)], 10, hub, "gold", out)
        for i in range(5):   # hand wheel: spokes with round grips
            a = math.radians(90 + 72 * i)
            d = Vector((math.cos(a), 0, math.sin(a)))
            p.lathe([(0.03, 0.02), (ring + 0.06, 0.02)], 6, hub, "steel", d)
            p.lathe([(ring + 0.04, 0.02), (ring + 0.06, 0.035), (ring + 0.10, 0.035), (ring + 0.12, 0.02)], 8, hub, "gold", d)
    else:
        p.lathe([(-0.06, 0.78), (0.05, 0.76)], 12, front, "steel", out)
        p.lathe([(0.04, 0.64), (0.07, 0.62)], 12, front, "gold", out, cap="steel")
        p.lathe([(0.06, 0.12), (0.17, 0.10)], 6, front, "gold", out)
    for z in (-0.42, 0.42):  # hinges
        p.lathe([(-0.13, 0.05), (0.13, 0.05)], 8 if near else 5, HINGE + Vector((0, -0.03, z)), "steel", (0, 0, 1))
        p.box((0.36, 0.05, 0.12), HINGE + Vector((0.20, -0.055, z)), "steel", 0.01)
    return p


def build():
    kit.new_scene()
    os.makedirs(MODELS, exist_ok=True)
    paths = trim_sheet.save(MODELS, "T_BuildingTrim")
    mat = kit.trim_material("M_BuildingTrim", paths)
    root = kit.empty("GoldVault")
    for d in (0, 1):
        body(d).finish(mat, root)
    pivot = kit.empty("DoorPivot", HINGE, root)
    for d in (0, 1):
        door(d).finish(mat, pivot, HINGE)
    kit.export_fbx(os.path.join(MODELS, "GoldVault.fbx"), root)
    for img in bpy.data.images:
        if img.filepath_raw:
            img.filepath = img.filepath_raw
    blend = os.path.join(HERE, "GoldVault.blend")
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=blend)
    bpy.ops.file.make_paths_relative()
    bpy.ops.wm.save_as_mainfile(filepath=blend)
    for ob in root.children_recursive:
        if ob.type == "MESH":
            print("TRIS", ob.name, kit.triangles(ob))


if __name__ == "__main__":
    build()
