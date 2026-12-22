"""Hand tools (STEP 117): a miner's pickaxe, a guard's rifle and a thief's revolver, held in the right hand.
(손 도구: 광부의 곡괭이, 경비원의 소총, 도둑의 권총 — 오른손에 듦)

Run:  blender -b --factory-startup --python ArtSource/Props/hand_tools.py

Each tool is a single mesh on the shared building trim sheet (no new texture or material). The pivot is where the hand grips;
the handle runs along +Z here (+Y in Unity), so the game only has to turn it to fit the hand bone. At most 400 triangles each. A gun has a separate MuzzleFlash part, hidden until it fires.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, os.path.join(HERE, "..", "Tools"))

import bpy  # noqa: E402

import kit  # noqa: E402

BUILDINGS = os.path.join(ROOT, "Assets", "_Game", "Art", "Models", "Buildings")
PROPS = os.path.join(ROOT, "Assets", "_Game", "Art", "Models", "Props")
MAX_TRIANGLES = 400


def shared_material():
    """M_BuildingTrim with the textures already in the project (they are not made again)."""
    paths = {}
    for kind in ("BaseColor", "Normal", "MetallicSmoothness"):
        path = os.path.join(BUILDINGS, "T_BuildingTrim_%s.png" % kind)
        image = bpy.data.images.load(path)
        paths[kind] = image.filepath_raw
    return kit.trim_material("M_BuildingTrim", paths)


def paint_cell(ob, cell):
    """Puts every corner of the mesh on one plain square of the trim sheet (a single colour)."""
    u0, v0, u1, v1 = kit.cell_rect(cell)
    centre = ((u0 + u1) / 2, (v0 + v1) / 2)
    for loop in ob.data.uv_layers.active.data:
        loop.uv = centre


def pickaxe():
    """Wooden handle 0.85 m, gripped 0.12 m from its end; a two-pointed steel head across the top."""
    p = kit.Part("PickaxeMesh", 0)
    low, high = -0.12, 0.73
    p.lathe([(low, 0.017), (low + 0.02, 0.020), (high - 0.10, 0.018), (high, 0.022)], 8, (0, 0, 0), "log",
            direction=(0, 0, 1), cap="log_end", wrap=True)
    # the head: a flat outline in X (across) and Z (up), 3.5 cm thick, curved down to two points
    outline = []
    for i in range(7):                                      # upper edge, point to point
        x = -0.24 + 0.48 * i / 6
        outline.append((x, high + 0.035 - 0.09 * (x / 0.24) ** 2))
    for i in range(6, -1, -1):                              # lower edge back
        x = -0.24 + 0.48 * i / 6
        thick = 0.05 * (1 - abs(x) / 0.24) + 0.006
        outline.append((x, high + 0.035 - 0.09 * (x / 0.24) ** 2 - thick))
    p.prism(outline, 0.035, (0, 0, 0), "steel")
    p.box((0.06, 0.05, 0.07), (0, 0, high - 0.005), "steel", 0)  # the eye the handle goes through
    return p


def rifle():
    """A guard's rifle, 1.05 m: the barrel runs along +Y (Unity) from the trigger hand, the wooden stock behind it."""
    p = kit.Part("RifleMesh", 0)
    p.box((0.045, 0.04, 0.30), (0, 0, -0.20), "plank", 0)               # stock, against the shoulder
    p.box((0.04, 0.035, 0.08), (0, 0, -0.03), "plank", 0)               # wrist of the stock, in the right hand
    p.box((0.035, 0.045, 0.20), (0, 0, 0.09), "steel", 0)               # receiver
    p.box((0.04, 0.04, 0.26), (0, 0, 0.30), "plank", 0)                 # forend, under the left hand
    p.lathe([(0.18, 0.011), (RIFLE_TIP, 0.011)], 8, (0, 0, 0), "steel", direction=(0, 0, 1))   # barrel
    return p


def pistol():
    """A thief's revolver: the grip runs along +Y (Unity) through the fist, the barrel points the way the fingers do (+X)."""
    p = kit.Part("PistolMesh", 0)
    p.box((0.03, 0.028, 0.11), (-0.01, 0, 0.0), "plank", 0)             # grip
    p.box((0.07, 0.034, 0.045), (0.03, 0, 0.07), "steel", 0)            # frame and cylinder
    p.lathe([(0.06, 0.009), (PISTOL_TIP, 0.009)], 8, (0, 0, 0.078), "steel", direction=(1, 0, 0))  # barrel
    return p


RIFLE_TIP, PISTOL_TIP = 0.72, 0.19


def flash(at, along):
    """A small bright star at the muzzle (the trim sheet's glow square), shown for a moment when the gun fires."""
    p = kit.Part("MuzzleFlash", 0)
    size = (0.03, 0.03, 0.12) if along == "z" else (0.12, 0.03, 0.03)
    cross = (0.10, 0.03, 0.03) if along == "z" else (0.03, 0.03, 0.10)
    p.box(size, at, "steel", 0)
    p.box(cross, at, "steel", 0)
    return p


def main():
    kit.new_scene()
    material = shared_material()
    made = []
    tools = ((pickaxe, None), (rifle, (0, 0, RIFLE_TIP + 0.06), "z"), (pistol, (PISTOL_TIP + 0.06, 0, 0.078), "x"))
    for item in tools:
        build = item[0]
        root = kit.empty(build.__name__.capitalize())
        ob = build().finish(material, root)
        count = kit.triangles(ob)
        if item[1] is not None:
            glow = flash(item[1], item[2]).finish(material, root)
            paint_cell(glow, "glow")
            count += kit.triangles(glow)
        assert count <= MAX_TRIANGLES, "%s has %d triangles" % (root.name, count)
        kit.export_fbx(os.path.join(PROPS, root.name + ".fbx"), root)
        made.append("%s %d triangles" % (root.name, count))
    print("MADE", ", ".join(made))


main()
