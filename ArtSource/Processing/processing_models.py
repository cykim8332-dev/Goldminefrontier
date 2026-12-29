"""Processing models (STEP 118): the gold plant and the crusher made from bought models.
(구매한 모델로 금 가공 시설과 쇄석기를 만든다)

Run:  blender -b --factory-startup --python ArtSource/Processing/processing_models.py -- <SM_PK4239_EAF_Tilting_Shell.fbx> <..._LOD2.fbx> <crusher.obj>

crusher.obj is the bought jaw crusher's IGES file turned into triangles by FreeCAD (ArtSource/Processing/iges_to_obj.py).

Gold plant: the furnace of the bought steelworks kit, on a steel deck in the plant's 8 x 6 m place.

Only the tilting shell of the kit is used (the kit's other parts are 8-14 m and belong to a steelworks). The bought files stay
outside the project (licence: no redistribution, no AI use). Parts:
  Deck      the steel floor (does not move)
  Furnace   tips round its foot towards its pouring spout at +X (Unity: turns round Z)
    Molten  the glowing metal inside — the game shows it only while the plant works
Painted on the shared building trim sheet like the equipment (Vehicles/equipment_models.py).
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, os.path.join(HERE, "..", "Tools"))
sys.path.insert(0, os.path.join(HERE, "..", "Vehicles"))

import kit  # noqa: E402
import equipment_models as eq  # noqa: E402

OUT = os.path.join(ROOT, "Assets", "_Game", "Art", "Models", "Processing")
DECK = (8.0, 6.0, 0.4)          # the plant's place and the floor's thickness
SCALE = 0.97                    # furnace 3.5 m high on the 0.4 m deck = about the old 4 m box


def shell(path):
    """Imports one version of the shell into the open scene (no collision hulls) and returns it as one mesh."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    keep = None
    for ob in new:
        if ob.type == "MESH" and not ob.name.startswith("UCX"):
            keep = ob
        else:
            bpy.data.objects.remove(ob)
    bpy.context.view_layer.update()
    keep.data = keep.data.copy()
    keep.data.transform(keep.matrix_world)
    keep.parent = None
    keep.matrix_world = Matrix()
    # the spout looks to -Y in the file: turn it to +X, shrink a little, stand it on the deck
    keep.data.transform(Matrix.Translation((-0.2, 0, DECK[2])) @ Matrix.Scale(SCALE, 4) @ Matrix.Rotation(math.radians(90), 4, "Z")
                        @ Matrix.Translation((0, 0, 0.54)))
    for uv in list(keep.data.uv_layers)[1:]:
        keep.data.uv_layers.remove(uv)      # the kit's second set is for baked light; Unity would read the wrong one
    return keep


def split_molten(ob):
    """Moves the faces of the molten metal material into a mesh of their own."""
    index = next(i for i, s in enumerate(ob.material_slots) if s.material and "molten" in s.material.name.lower())
    molten = ob.copy()
    molten.data = ob.data.copy()
    bpy.context.scene.collection.objects.link(molten)
    for target, keep_molten in ((ob, False), (molten, True)):
        bm = bmesh.new()
        bm.from_mesh(target.data)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if (f.material_index == index) != keep_molten], context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(target.data)
        bm.free()
    return molten


def deck(material, detail, size=DECK):
    part = kit.Part("Deck_LOD%d" % detail, detail)
    part.box(size, (0, 0, size[2] / 2), "steel_rivet")
    return part.finish(material)


# the jaw crusher's two flywheels (the big wheel and its hub on each side), by their part number in crusher.obj
FLYWHEELS = ("part_555", "part_513", "part_695", "part_678")
CRUSHER_HEIGHT = 5.0
CRUSHER_DECK = (6.0, 6.0, 0.5)
# the file's walkway (perforated floor plates, rails, steps and the chute under it) starts below this height (mm): it is left out —
# its thousands of holes cannot be reduced — and a plain steel deck takes its place
WALKWAY_BELOW = -1450
# part sizes (mm across): smaller ones are left out, up to BIG_PART they become simple lumps
SMALL_PART = 100
BIG_PART = 900


def seen_from_outside(objects):
    """The parts a camera above the ground can see: rays from 144 directions (all round, 5-80 degrees up) on a 56 x 56 grid each.
    Parts inside the machine (jaws, shafts, bearings, hidden bolts) are never hit."""
    points, faces, owner = [], [], []
    for i, ob in enumerate(objects):
        base = len(points)
        points.extend(v.co.copy() for v in ob.data.vertices)
        for p in ob.data.polygons:
            faces.append([base + k for k in p.vertices])
            owner.append(i)
    tree = BVHTree.FromPolygons(points, faces)
    lo = Vector([min(v[i] for v in points) for i in range(3)])
    hi = Vector([max(v[i] for v in points) for i in range(3)])
    centre, reach = (lo + hi) / 2, (hi - lo).length / 2 + 10
    seen, grid = set(), 56
    for a in range(24):
        for up in (5, 20, 35, 50, 65, 80):
            az, el = math.radians(a * 15), math.radians(up)
            d = Vector((math.cos(az) * math.cos(el), math.sin(az) * math.cos(el), math.sin(el)))
            u = d.cross(Vector((0, 0, 1))).normalized()
            w = d.cross(u).normalized()
            for i in range(grid):
                for j in range(grid):
                    start = centre + d * reach + u * ((i / (grid - 1) - 0.5) * 2 * reach) + w * ((j / (grid - 1) - 0.5) * 2 * reach)
                    hit = tree.ray_cast(start, -d, 4 * reach)[2]
                    if hit is not None:
                        seen.add(owner[hit])
    return {objects[i] for i in seen}


def hulls(name, objects, smallest, largest=1e12, colour="steel"):
    """Every part from smallest to largest across becomes its convex hull (a closed lump of few triangles), painted as colour."""
    bm = bmesh.new()
    for ob in objects:
        lo, hi = eq.bounds([ob])
        if not smallest <= (hi - lo).length < largest:
            continue
        piece = bmesh.new()
        piece.from_mesh(ob.data)
        piece.transform(ob.matrix_world)
        result = bmesh.ops.convex_hull(piece, input=piece.verts)
        bmesh.ops.delete(piece, geom=[g for g in result["geom_interior"] + result["geom_unused"] if isinstance(g, bmesh.types.BMVert)],
                         context="VERTS")
        tmp = bpy.data.meshes.new("tmp")
        piece.to_mesh(tmp)
        piece.free()
        bm.from_mesh(tmp)
        bpy.data.meshes.remove(tmp)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(bpy.data.materials.get(colour) or bpy.data.materials.new(colour))
    ob = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def crusher(path):
    """The jaw crusher in its 6 x 6 m place, 5 m high. Its flywheels turn round X (the same in Unity) on one shared axle.
    Parts: Body (does not move), Flywheels (turn while crushing)."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.obj_import(filepath=path)
    bpy.context.view_layer.update()
    material = eq.shared_material()
    wheels, body = [], []
    for ob in [o for o in bpy.data.objects if o.type == "MESH"]:
        ob.data.transform(ob.matrix_world)
        ob.matrix_world = Matrix()
        if min(v.co.z for v in ob.data.vertices) < WALKWAY_BELOW:
            bpy.data.objects.remove(ob)
            continue
        tag = bpy.data.materials.get("yellow" if ob.name in FLYWHEELS else "steel") or bpy.data.materials.new(
            "yellow" if ob.name in FLYWHEELS else "steel")
        ob.data.materials.clear()
        ob.data.materials.append(tag)
        (wheels if ob.name in FLYWHEELS else body).append(ob)
    hidden = [ob for ob in body if ob not in seen_from_outside(body + wheels)]
    for ob in hidden:
        body.remove(ob)
        bpy.data.objects.remove(ob)
    for ob in wheels + body:
        eq.paint(ob, material)
    # close: the big plates keep their shape; bolts, nuts and small brackets become lumps (their thin CAD faces cannot be reduced)
    far_body = hulls("BodyFar", body, BIG_PART * 2)
    eq.paint(far_body, material)
    lumps = hulls("BodyLumps", body, SMALL_PART, BIG_PART)
    eq.paint(lumps, material)
    eq.reduce(lumps, 4000, cad=True)
    big = [ob for ob in body if (eq.bounds([ob])[1] - eq.bounds([ob])[0]).length >= BIG_PART]
    for ob in body:
        if ob not in big:
            bpy.data.objects.remove(ob)
    body = eq.join("Body", big + [lumps])
    far_wheels = hulls("FlywheelsFar", wheels, 0, colour="yellow")
    eq.paint(far_wheels, material)
    wheels = eq.join("Flywheels", wheels)
    lo, hi = eq.bounds([body, wheels])
    scale = (CRUSHER_HEIGHT - CRUSHER_DECK[2]) / (hi.z - lo.z)
    # the file is in millimetres with the flywheel axle along Y: turn it so the axle runs along X, stand it on the deck in the middle
    centre = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    to_game = (Matrix.Translation((0, 0, CRUSHER_DECK[2])) @ Matrix.Rotation(math.radians(90), 4, "Z") @ Matrix.Scale(scale, 4)
               @ Matrix.Translation(-centre))
    eq.place([body, wheels, far_body, far_wheels], to_game)
    axle = eq.centre_of(wheels)
    axle = Vector((0, axle.y, axle.z))
    root = kit.empty("Crusher")
    for detail in (0, 1):
        deck(material, detail, CRUSHER_DECK).parent = root
    eq.lod_pair("Body", body, 9500 / kit.triangles(body), 1.0, (0, 0, 0), root, cad=True)
    eq.lod_pair("Flywheels", wheels, 900 / kit.triangles(wheels), 1.0, tuple(axle), root, cad=True)
    # far: the lumps (solid discs for the flywheels) take the place of the reduced copies
    for name, lump, target, pivot in (("Body", far_body, 1700, Vector()), ("Flywheels", far_wheels, 200, axle)):
        eq.reduce(lump, target, cad=True)
        lump.data.transform(Matrix.Translation(-pivot))
        far = bpy.data.objects[name + "_LOD1"]
        old = far.data
        far.data = lump.data
        bpy.data.objects.remove(lump)
        bpy.data.meshes.remove(old)
    return root


def report(name):
    bpy.context.view_layer.update()
    close = [o for o in bpy.data.objects if o.type == "MESH" and not o.name.endswith("_LOD1")]
    distant = [o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith("_LOD1")]
    lo, hi = eq.bounds(close)
    print("MODEL %s  close %d  far %d  size %.2f x %.2f x %.2f m" % (
        name, sum(map(kit.triangles, close)), sum(map(kit.triangles, distant)), *(hi - lo)))


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    gold_plant(*args[:2])
    report("GoldPlant.fbx")
    kit.export_fbx(os.path.join(OUT, "GoldPlant.fbx"), bpy.data.objects["GoldPlant"])
    if len(args) > 2:
        root = crusher(args[2])
        report("Crusher.fbx")
        kit.export_fbx(os.path.join(OUT, "Crusher.fbx"), root)


def lift_molten(molten, furnace):
    """The furnace's flat top sits just over the molten surface and hides it: the surface is raised 2 cm above that top,
    so it shows while the plant works (the game hides it otherwise)."""
    top = max(v.co.z for v in molten.data.vertices)
    surface = [v.co for v in molten.data.vertices if v.co.z > top - 0.01]
    centre = sum(surface, Vector()) / len(surface)
    reach = max(math.hypot(c.x - centre.x, c.y - centre.y) for c in surface) + 0.05
    # the top is a few big triangles with their corners on the rim, so it is found by its faces' middles, not its corners
    inside = [max(furnace.data.vertices[k].co.z for k in f.vertices) for f in furnace.data.polygons
              if math.hypot(f.center.x - centre.x, f.center.y - centre.y) < reach and top - 0.1 < f.center.z < top + 0.3]
    cover = max(inside) if inside else top
    for v in molten.data.vertices:
        if v.co.z > top - 0.01:
            v.co.z = max(top, cover) + 0.02
    if os.environ.get("REDUCE_LOG"):
        print("  molten top %.3f, furnace top over it %.3f, radius %.2f" % (top, cover, reach))


def gold_plant(near_path, far_path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    near = shell(near_path)
    far = shell(far_path)
    material = eq.shared_material()
    molten = split_molten(near)
    lift_molten(molten, near)
    for ob in (near, far, molten):
        eq.paint(ob, material)

    root = kit.empty("GoldPlant")
    for detail in (0, 1):
        deck(material, detail).parent = root
    foot = Vector((-0.2, 0, DECK[2]))
    furnace = kit.empty("Furnace", at=foot, parent=root)
    for ob, name in ((near, "Furnace_LOD0"), (far, "Furnace_LOD1"), (molten, "Molten")):
        ob.name = name
        ob.data.transform(Matrix.Translation(-foot))
        ob.parent = furnace


main()
