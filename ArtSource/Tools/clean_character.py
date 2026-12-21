"""Turns a character file from the AI service into a light game model (STEP 112). The original file is not changed.
(AI가 만든 캐릭터 파일을 게임용으로 다듬는다: 틈 메우기·삼각형 줄이기·먼 모양·키 맞추기·텍스처 1024)

Run:  blender -b --factory-startup --python ArtSource/Tools/clean_character.py -- <in.glb> <output folder> <Name> [height in metres]
Makes <Name>.fbx (with <Name>_LOD0 and <Name>_LOD1 on one skeleton), <Name>.blend and T_<Name>_BaseColor/Normal.png.
"""
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform, closest_point_on_tri

source, out, name = sys.argv[sys.argv.index("--") + 1:][:3]
rest = sys.argv[sys.argv.index("--") + 4:]
HEIGHT = float(rest[0]) if rest else 1.75
NEAR, FAR, PIXELS = 7800, 2000, 1024           # ART_GUIDE.md section 4
os.makedirs(out, exist_ok=True)


def count(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def pieces(bm, sheets=False):
    """Connected groups of faces; with sheets=True a group ends where more than two faces meet."""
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
                for g in () if sheets and len(e.link_faces) > 2 else e.link_faces:
                    if g not in seen:
                        seen.add(g)
                        stack.append(g)
        yield piece


def closed_sheets(bm):
    sheets = [set(p) for p in pieces(bm, True)]
    return [p for p in sheets if all(sum(f in p for f in e.link_faces) % 2 == 0 for g in p for e in g.edges)]


def open_edges(bm):
    return [e for e in bm.edges if len(e.link_faces) == 1]


class Original:
    """The untouched surface, to look up which part of the texture belongs to a place."""

    def __init__(self, ob):
        self.bm = bmesh.new()
        self.bm.from_mesh(ob.data)
        bmesh.ops.triangulate(self.bm, faces=self.bm.faces)
        self.bm.faces.ensure_lookup_table()
        self.uv = self.bm.loops.layers.uv.active
        self.tree = BVHTree.FromBMesh(self.bm)

    def paint(self, face, uv):
        index = self.tree.find_nearest(face.calc_center_median())[2]
        loops = self.bm.faces[index].loops
        a, b, c = (l.vert.co for l in loops)
        for l in face.loops:
            on = closest_point_on_tri(l.vert.co, a, b, c)
            l[uv].uv = barycentric_transform(on, a, b, c, *(k[self.uv].uv.to_3d() for k in loops)).to_2d()


def fill(bm, original):
    """Closes the holes; new faces get the texture the original has at that place."""
    uv = bm.loops.layers.uv.active
    old = set(bm.faces)
    bmesh.ops.holes_fill(bm, edges=open_edges(bm), sides=0)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if f not in old and len(f.verts) > 3])
    new = [f for f in bm.faces if f not in old]
    todo = set(new)
    while todo:
        ready = [(f, g) for f in todo for g in [next((g for e in f.edges for g in e.link_faces if g not in todo), None)] if g]
        if not ready:
            break
        for f, g in ready:
            original.paint(f, uv)
            # same way round as the neighbour
            edge = next(e for e in f.edges if g in e.link_faces)
            if next(l for l in edge.link_loops if l.face is f).vert is next(l for l in edge.link_loops if l.face is g).vert:
                f.normal_flip()
            todo.discard(f)
    return len(new)


def cap(bm, original):
    """Closes the rings fill() cannot (they run along an edge that already has faces, e.g. inside a helmet) with a fan of triangles."""
    uv, weights = bm.loops.layers.uv.active, bm.verts.layers.deform.active
    rest, made = {e for e in bm.edges if len(e.link_faces) % 2}, 0
    while rest:
        first = next((e for e in rest if len(e.link_faces) == 1), None)
        if not first:
            break
        rest.discard(first)
        there = first.link_loops[0]
        ring = [there.link_loop_next.vert, there.vert]            # against the neighbour's direction, so both face the same way
        while ring[-1] is not ring[0]:
            step = next((e for e in ring[-1].link_edges if e in rest), None)
            if not step:
                break
            rest.discard(step)
            ring.append(step.other_vert(ring[-1]))
        if ring[-1] is not ring[0] or len(ring) < 4:
            continue
        middle = bm.verts.new(sum((v.co for v in ring[1:]), Vector()) / (len(ring) - 1))
        if weights:
            for group, weight in ring[0][weights].items():
                middle[weights][group] = weight
        for a, b in zip(ring, ring[1:]):
            face = bm.faces.new((a, b, middle))
            face.material_index = there.face.material_index
            face.normal_update()
            original.paint(face, uv)
            made += 1
    return made


def drop_flaps(bm):
    """Removes loose flaps: faces that hang on an edge which already has its two proper faces, and are open on another side."""
    for _ in range(20):
        flaps = {f for e in bm.edges if len(e.link_faces) > 2 for f in e.link_faces if any(len(o.link_faces) == 1 for o in f.edges)}
        if not flaps:
            break
        bmesh.ops.delete(bm, geom=list(flaps), context="FACES")


def repair(ob, original):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    before, filled = len(open_edges(bm)), 0
    for piece in [p for p in pieces(bm) if len(p) < 12]:          # loose crumbs left by the generator
        bmesh.ops.delete(bm, geom=piece, context="FACES")
    drop_flaps(bm)
    # weld only the edges of the cracks, so fine shapes such as fingers stay as they are
    for distance in (0.0005, 0.001, 0.002, 0.004):
        bmesh.ops.remove_doubles(bm, verts=list({v for e in open_edges(bm) for v in e.verts}), dist=distance)
    for turn in range(24):
        drop_flaps(bm)
        if any(len(e.link_faces) > 2 for e in bm.edges):          # tiny folds stuck to the surface
            folds = [f for p in pieces(bm, True) if len(p) < 6 for f in p]
            bmesh.ops.delete(bm, geom=folds, context="FACES")
        if not open_edges(bm):
            break
        filled += fill(bm, original)
        rest = [e for e in open_edges(bm) if e.calc_length() < (0.02 if turn < 12 else 0.08)]
        if rest:                                                  # what cannot be filled is pulled together
            bmesh.ops.collapse(bm, edges=[min(rest, key=lambda e: e.calc_length())], uvs=False)
        bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges)
    filled += cap(bm, original)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    for piece in [p for p in pieces(bm) if len(p) < 12]:
        bmesh.ops.delete(bm, geom=piece, context="FACES")
    # the generator already points every face outwards; recalculating turns some the wrong way at touching parts
    # (whole parts first, then closed parts that only touch another one along an edge)
    for piece in list(pieces(bm)) + closed_sheets(bm):
        piece = list(piece)
        centre = piece[0].verts[0].co.copy()
        if sum((f.verts[0].co - centre).dot((f.verts[1].co - centre).cross(f.verts[2].co - centre)) for f in piece) < 0:
            bmesh.ops.reverse_faces(bm, faces=piece)
    print("CLEAN open edges %d -> %d, filled with %d triangles" % (before, len(open_edges(bm)), filled))
    bm.to_mesh(ob.data)
    bm.free()


def reduce_to(ob, triangles):
    bpy.context.view_layer.objects.active = ob
    for _ in range(3):
        if count(ob) <= triangles:
            break
        mod = ob.modifiers.new("less", "DECIMATE")
        mod.ratio = triangles / count(ob) * 0.995
        mod.use_collapse_triangulate = True
        bpy.ops.object.modifier_move_to_index(modifier="less", index=0)
        bpy.ops.object.modifier_apply(modifier="less")


bpy.ops.wm.read_factory_settings(use_empty=True)
(bpy.ops.import_scene.fbx if source.lower().endswith(".fbx") else bpy.ops.import_scene.gltf)(filepath=source)
arm = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)
if arm:
    shapes = {b.custom_shape for b in arm.pose.bones if b.custom_shape}
    for b in arm.pose.bones:
        b.custom_shape = None
    for o in shapes:
        bpy.data.objects.remove(o)
body = max((o for o in bpy.data.objects if o.type == "MESH"), key=count)
if arm:                                                           # end bones that move nothing only cost time in the game
    moving = {body.vertex_groups[g.group].name for v in body.data.vertices for g in v.groups if g.weight > 0}
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for b in [b for b in arm.data.edit_bones if not b.children and b.name not in moving]:
        arm.data.edit_bones.remove(b)
    bpy.ops.object.mode_set(mode="OBJECT")
bpy.context.view_layer.update()

# real height, feet on the ground, middle at 0
points = [body.matrix_world @ v.co for v in body.data.vertices]
lo = [min(p[i] for p in points) for i in range(3)]
hi = [max(p[i] for p in points) for i in range(3)]
fit = Matrix.Scale(HEIGHT / (hi[2] - lo[2]), 4) @ Matrix.Translation((-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2]))
world, arm_world = body.matrix_world.copy(), arm.matrix_world.copy() if arm else None
body.parent = None
body.data.transform(fit @ world)
body.matrix_world = Matrix.Identity(4)
if arm:
    arm.parent = None
    arm.data.transform(fit @ arm_world)
    arm.matrix_world = Matrix.Identity(4)
    arm.name = name
for o in list(bpy.data.objects):
    if o not in (body, arm):
        bpy.data.objects.remove(o)

body.name = body.data.name = name + "_LOD0"
print("CLEAN triangles at the start", count(body))
original = Original(body)
repair(body, original)
reduce_to(body, NEAR)
repair(body, original)                                    # reducing can open a small crack again
far = body.copy()
far.data = body.data.copy()
far.name = far.data.name = name + "_LOD1"
bpy.context.scene.collection.objects.link(far)
reduce_to(far, FAR)
repair(far, original)
for o in (body, far):
    o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
    if arm:
        o.parent = arm
        o.matrix_parent_inverse = Matrix.Identity(4)

mat = body.data.materials[0]
mat.name = "M_" + name
for node in [n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image]:
    kind = "Normal" if "normal" in node.image.name.lower() else "BaseColor" if "color" in node.image.name.lower() else None
    if not kind:
        continue
    im = node.image
    im.scale(PIXELS, PIXELS)
    im.filepath_raw = os.path.join(out, "T_%s_%s.png" % (name, kind))
    im.file_format = "PNG"
    im.save()
    im.name = "T_%s_%s" % (name, kind)
print("CLEAN triangles near %d, far %d, bones %d" % (count(body), count(far), len(arm.data.bones) if arm else 0))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, name + ".blend"))
# Z-up to Y-up is done here, as in kit.export_fbx, so the model looks along +Z in Unity with rotation 0
y_up = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))
for data in [body.data, far.data] + ([arm.data] if arm else []):
    data.transform(y_up)
for o in [arm] if arm else [body, far]:
    o.matrix_basis = y_up.inverted()
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), object_types={"ARMATURE", "MESH"}, add_leaf_bones=False,
                         bake_anim=False, mesh_smooth_type="FACE", path_mode="STRIP", apply_unit_scale=True,
                         apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=False)
