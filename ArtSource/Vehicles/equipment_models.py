"""Equipment models (STEP 118): the bought dump truck and excavator made ready for the game.
(구매한 덤프트럭·굴착기 모델을 게임용으로 다듬는다: 크기·방향·움직이는 부분·삼각형 수·공용 재질)

Run:  blender -b --factory-startup --python ArtSource/Vehicles/equipment_models.py -- <Mining_Truck.fbx> <Hydraulic_Mining_Shovel.fbx>

The bought files stay outside the project (licence: no redistribution); only the finished FBX files go into Assets.
Every part is painted on the shared building trim sheet (M_BuildingTrim): yellow paint, dark rubber and glass, steel, lamps.
Moving parts hang under an empty at their hinge or axle, so the game only turns that empty:
  DumpTruck: Body, Bed (tips up round its back hinge; Load, the ore heap, rides in it), WheelFL/WheelFR/WheelRL/WheelRR (roll round X).
  Excavator: Tracks, Upper (turns round Y) > Boom > Stick > Bucket (each bends round X).
Each part has a close version (_LOD0) and a far version (_LOD1). Blender front = -Y, which becomes +Z (forward) in Unity.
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

import kit  # noqa: E402

BUILDINGS = os.path.join(ROOT, "Assets", "_Game", "Art", "Models", "Buildings")
OUT = os.path.join(ROOT, "Assets", "_Game", "Art", "Models", "Vehicles")

# the source materials, by name piece, and the trim sheet place they are painted with
PAINT = [("molten", "glow"),   # first: the furnace's molten metal material also has "steel" in its name
         ("yellow", "yellow"), ("emission", "glow"), ("bulb", "glow"), ("polished", "steel"), ("mirror", "steel"),
         ("steel", "steel"), ("elements", "steel"), ("inside", "steel"), ("fl_glass", "steel"),
         # the gold plant's furnace (Processing/processing_models.py)
         ("orange", "yellow"), ("chrome", "steel"), ("structural", "steel"), ("rust", "steel"), ("brick", "steel"),
         # the truck's ore load
         ("ore", "stone")]


def place_for(material_name):
    name = material_name.lower()
    return next((place for key, place in PAINT if key in name), "dark")


def shared_material():
    paths = {}
    for kind in ("BaseColor", "Normal", "MetallicSmoothness"):
        paths[kind] = bpy.data.images.load(os.path.join(BUILDINGS, "T_BuildingTrim_%s.png" % kind)).filepath_raw
    return kit.trim_material("M_BuildingTrim", paths)


def load(path):
    """Imports the file, applies every move/turn/scale into the meshes and returns the meshes by name."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    meshes = {}
    for ob in [o for o in bpy.data.objects if o.type == "MESH"]:
        ob.data = ob.data.copy()
        ob.data.transform(ob.matrix_world)
        ob.parent = None
        ob.matrix_world = Matrix()
        meshes[ob.name] = ob
    for ob in [o for o in bpy.data.objects if o.type != "MESH"]:
        bpy.data.objects.remove(ob)
    bpy.context.view_layer.update()
    return meshes


def paint(ob, material):
    """Puts every face on its trim sheet place (by its old material), then gives the part the one shared material."""
    places = [place_for(s.material.name if s.material else "") for s in ob.material_slots] or ["dark"]
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    uv = bm.loops.layers.uv.verify()
    for face in bm.faces:
        place = places[min(face.material_index, len(places) - 1)]
        for loop in face.loops:
            p = loop.vert.co
            if place in ("steel", "stone"):
                v0, v1 = kit.strip_range(place)
                loop[uv].uv = ((p.x + p.y) * 0.25 % 1.0, v0 + (v1 - v0) * (0.5 + 0.4 * math.sin(p.z * 3.1)))
            else:
                u0, v0, u1, v1 = kit.cell_rect(place)
                loop[uv].uv = (u0 + (u1 - u0) * (0.5 + 0.4 * math.sin(p.x * 2.3 + p.z)),
                               v0 + (v1 - v0) * (0.5 + 0.4 * math.sin(p.y * 2.9 - p.z)))
        face.material_index = 0
    bm.to_mesh(ob.data)
    bm.free()
    while len(ob.data.uv_layers) > 1:
        ob.data.uv_layers.remove(ob.data.uv_layers[-1] if ob.data.uv_layers[-1] != ob.data.uv_layers.active else ob.data.uv_layers[0])
    ob.data.materials.clear()
    ob.data.materials.append(material)


def join(name, parts):
    parts = [p for p in parts if p is not None]
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name + "_source"
    return ob


def place(meshes, matrix):
    for ob in meshes:
        ob.data.transform(matrix)


def drop_small(ob, size):
    """Removes loose pieces smaller than size (bolts, handles, thin rails) — they cost triangles but are not seen from far."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    seen, gone = set(), []
    for start in bm.verts:
        if start in seen:
            continue
        piece, stack = [], [start]
        seen.add(start)
        while stack:
            v = stack.pop()
            piece.append(v)
            for e in v.link_edges:
                w = e.other_vert(v)
                if w not in seen:
                    seen.add(w)
                    stack.append(w)
        lo = Vector([min(v.co[i] for v in piece) for i in range(3)])
        hi = Vector([max(v.co[i] for v in piece) for i in range(3)])
        if (hi - lo).length < size:
            gone.extend(piece)
    bmesh.ops.delete(bm, geom=gone, context="VERTS")
    bm.to_mesh(ob.data)
    bm.free()


def bake(ob, *modifiers):
    """Applies the given (type, settings) modifiers without the operator (which needs a window)."""
    for kind, settings in modifiers:
        m = ob.modifiers.new(kind.lower(), kind)
        for key, value in settings.items():
            setattr(m, key, value)
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    done = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    ob.modifiers.clear()
    old = ob.data
    ob.data = done
    bpy.data.meshes.remove(old)


def pieces(ob):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    seen, count = set(), 0
    for start in bm.verts:
        if start in seen:
            continue
        count += 1
        stack = [start]
        seen.add(start)
        while stack:
            v = stack.pop()
            for e in v.link_edges:
                w = e.other_vert(v)
                if w not in seen:
                    seen.add(w)
                    stack.append(w)
    bm.free()
    return count


def reduce(ob, target, small=0.0, cad=False):
    """Drops tiny loose pieces, welds split corners and collapses edges until about target triangles are left.
    cad: a model from a CAD file (many flat faces cut in thin strips) — flat areas are merged first, which keeps the shape."""
    if small:
        drop_small(ob, small)
    weld = 0.002 if cad else 0.0001
    bake(ob, ("WELD", {"merge_threshold": weld}))
    if cad:
        bake(ob, ("DECIMATE", {"decimate_type": "DISSOLVE", "angle_limit": math.radians(4)}), ("TRIANGULATE", {}))
    now = kit.triangles(ob)
    if now > target:
        bake(ob, ("DECIMATE", {"ratio": target / now}))
    if os.environ.get("REDUCE_LOG"):
        print("  reduce %s: target %d, after weld/merge %d, now %d, %d loose pieces" % (ob.name, target, now, kit.triangles(ob), pieces(ob)))


def lod_pair(name, ob, near_ratio, far_ratio, pivot, parent, cad=False):
    """Hangs a close and a far copy of ob under a new empty at pivot (world point)."""
    holder = kit.empty(name, at=pivot, parent=None)
    holder.matrix_world = Matrix.Translation(pivot)
    far = ob.copy()
    far.data = ob.data.copy()
    bpy.context.collection.objects.link(far)
    before = kit.triangles(ob)
    reduce(ob, near_ratio * before, small=0.04, cad=cad)
    reduce(far, far_ratio * before, small=0.25, cad=cad)
    print("PART %-8s %6d -> close %6d, far %6d" % (name, before, kit.triangles(ob), kit.triangles(far)))
    for part, suffix in ((ob, "_LOD0"), (far, "_LOD1")):
        part.name = name + suffix
        part.data.transform(Matrix.Translation(-Vector(pivot)))
        part.parent = holder
        part.matrix_parent_inverse = Matrix()
        part.location = (0, 0, 0)
    if parent is not None:
        world = Vector(pivot)
        holder.parent = parent
        holder.matrix_parent_inverse = Matrix()
        holder.location = world - parent.matrix_world.translation
    return holder


def bounds(obs):
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in obs for v in o.data.vertices]
    return (Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)]))


def centre_of(ob, keep=lambda p: True):
    pts = [v.co for v in ob.data.vertices if keep(v.co)]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    return (lo + hi) / 2


def keep_side(ob, side):
    """The file's left front wheel part also holds a second copy of the right one; only the points on one side stay."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.x * side < 0], context="VERTS")
    bm.to_mesh(ob.data)
    bm.free()


def truck(path):
    """Mining_Truck: front (cab, single wheels) at -Y; width 3.2 m so it stays inside a 4 m lane."""
    m = load(path)
    material = shared_material()
    keep_side(m["Mining_Truck_11"], -1)
    for ob in m.values():
        paint(ob, material)
    wheels = {"FL": m["Mining_Truck_11"], "FR": m["Mining_Truck_7"], "RL": m["Mining_Truck_8"], "RR": m["Mining_Truck_12"]}
    bed = m["Mining_Truck_1"]
    body = join("Body", [ob for ob in m.values() if ob not in wheels.values() and ob is not bed])
    everything = [body, bed, *wheels.values()]
    lo, hi = bounds(everything)
    scale = 3.2 / (hi.x - lo.x)
    centre = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    place(everything, Matrix.Scale(scale, 4) @ Matrix.Translation(-centre))
    total = sum(kit.triangles(o) for o in everything)
    near, far = 11500 / total, 4500 / total

    root = kit.empty("DumpTruck")
    body_holder = lod_pair("Body", body, near, far, (0, 0, 0), root)
    centres = {key: centre_of(ob, lambda p, s=(-1 if key.endswith("L") else 1): p.x * s > 0) for key, ob in wheels.items()}
    # the bed tips round a hinge on the frame just behind the back axle (its tail hangs out further back)
    blo, bhi = bounds([bed])
    hinge = (0, centres["RL"].y + 0.75, blo.z + 0.05)
    heap = ore_load(bed, hinge, None, material)
    bed_holder = lod_pair("Bed", bed, near, far, hinge, root)
    heap.parent = bed_holder
    heap.matrix_parent_inverse = Matrix()
    heap.location = (0, 0, 0)
    for key, ob in wheels.items():
        lod_pair("Wheel" + key, ob, near * 1.7, far, tuple(centres[key]), root)   # round tyres need more points than flat panels
    return root, body_holder


def ore_load(bed, pivot, parent, material):
    """The ore heap in the bed: a mound laid on the bed floor (found by looking down into the bed), peaking a little above the side walls.
    Shown by the game only while the truck carries ore.
    Measured on the bed: its front 27 % is the roof over the cab, its open floor runs to 94 % of its length, the side walls' tops at 10 % of its width."""
    tree = BVHTree.FromPolygons([v.co.copy() for v in bed.data.vertices], [list(f.vertices) for f in bed.data.polygons])
    lo, hi = bounds([bed])
    front, back, side = 0.28, 0.93, 0.13

    def down(fx, fy):
        hit = tree.ray_cast(Vector((lo.x + (hi.x - lo.x) * fx, lo.y + (hi.y - lo.y) * fy, hi.z + 1)), Vector((0, 0, -1)), 20)[0]
        return hit.z if hit is not None else lo.z

    rim = down(0.1, (front + back) / 2)
    holder = kit.empty("Load", parent=None)
    holder.parent = parent
    holder.matrix_parent_inverse = Matrix()
    holder.location = (0, 0, 0)
    for suffix, nx, ny in (("_LOD0", 12, 16), ("_LOD1", 5, 7)):
        bm = bmesh.new()
        grid = []
        for j in range(ny + 1):
            row = []
            for i in range(nx + 1):
                u, v = i / nx * 2 - 1, j / ny * 2 - 1
                fx, fy = side + (1 - 2 * side) * (u + 1) / 2, front + (back - front) * (v + 1) / 2
                x, y = lo.x + (hi.x - lo.x) * fx, lo.y + (hi.y - lo.y) * fy
                floor = down(fx, fy)
                shape = (1 - u * u) * (1 - v * v)
                z = floor + 0.03 + max(0.0, rim + 0.2 - floor) * shape
                row.append(bm.verts.new(Vector((x, y, z)) - Vector(pivot)))
            grid.append(row)
        for j in range(ny):
            for i in range(nx):
                a, b, c, d = grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]
                bm.faces.new((a, b, c)) if (i + j) % 2 else bm.faces.new((a, b, d))
                bm.faces.new((a, c, d)) if (i + j) % 2 else bm.faces.new((b, c, d))
        bm.normal_update()
        for f in bm.faces:
            if f.normal.z < 0:
                f.normal_flip()
        mesh = bpy.data.meshes.new("Load" + suffix)
        bm.to_mesh(mesh)
        bm.free()
        ob = bpy.data.objects.new("Load" + suffix, mesh)
        bpy.context.scene.collection.objects.link(ob)
        mesh.materials.append(bpy.data.materials.get("ore") or bpy.data.materials.new("ore"))
        paint(ob, material)
        ob.parent = holder
    return holder


def excavator(path):
    """Hydraulic_Mining_Shovel: bucket at -X in the file; turned so it digs towards -Y, 3.6 m high."""
    m = load(path)
    material = shared_material()
    for ob in m.values():
        paint(ob, material)
    n = lambda k: m.get("HMS_" + k)
    groups = {
        "Tracks": ["Tracks", "Base"],
        "Upper": ["Body", "Cabin", "Cabin_Platform", "Fence", "Ladders", "Exhaust_Filter", "Vent_Bars", "Lights", "Extinguishers", "Arm_Pivot"],
        "Boom": ["Arm", "Lift_Cylinders", "Arm_Cylinders", "Cables"],
        "Stick": ["Arm_Tip", "Bucket_Cylinders"],
        "Bucket": ["Bucket"],
    }
    # hinges measured on a side view of the file (x, z in the file's metres); y = 0.15 is the arm's middle
    slew, boom_foot, stick_pin, bucket_pin = Vector((1.4, 0, 1.1)), Vector((0.7, 0.15, 2.3)), Vector((-3.73, 0.15, 3.6)), Vector((-3.62, 0.15, 1.5))
    joined = {g: join(g, [n(k) for k in keys]) for g, keys in groups.items()}
    everything = list(joined.values())
    lo, hi = bounds(everything)
    scale = 3.6 / (hi.z - lo.z)
    to_game = Matrix.Scale(scale, 4) @ Matrix.Rotation(math.radians(90), 4, "Z") @ Matrix.Translation(-Vector((slew.x, slew.y, lo.z)))
    place(everything, to_game)
    slew, boom_foot, stick_pin, bucket_pin = (to_game @ p for p in (slew, boom_foot, stick_pin, bucket_pin))
    total = sum(kit.triangles(o) for o in everything)
    near, far = 12000 / total, 4500 / total

    root = kit.empty("Excavator")
    lod_pair("Tracks", joined["Tracks"], near, far, (0, 0, 0), root)
    upper = lod_pair("Upper", joined["Upper"], near, far, (0, 0, slew.z), root)
    boom = lod_pair("Boom", joined["Boom"], near, far, tuple(boom_foot), upper)
    stick = lod_pair("Stick", joined["Stick"], near, far, tuple(stick_pin), boom)
    lod_pair("Bucket", joined["Bucket"], near, far, tuple(bucket_pin), stick)
    return root, upper


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    for file_name, make, source in (("DumpTruck.fbx", truck, args[0]), ("Excavator.fbx", excavator, args[1])):
        root, _ = make(source)
        bpy.context.view_layer.update()
        close = [o for o in bpy.data.objects if o.name.endswith("_LOD0")]
        far = [o for o in bpy.data.objects if o.name.endswith("_LOD1")]
        lo, hi = bounds(close)
        print("MODEL %s  close %d  far %d  size %.2f x %.2f x %.2f m" % (
            file_name, sum(map(kit.triangles, close)), sum(map(kit.triangles, far)), *(hi - lo)))
        kit.export_fbx(os.path.join(OUT, file_name), root)


if __name__ == "__main__":
    main()
