"""Small building kit on top of Blender (STEP 112): boxes, logs, round parts, with UVs on the shared trim sheet.
(건물 조각 만들기 도구: 상자·통나무·둥근 부품을 공용 텍스처에 맞춰 만든다)

Blender is Z up; a model's FRONT looks to -Y here and becomes +Z (forward) in Unity. 1 unit = 1 m, pivot bottom centre.
"""
import math
import os
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

import trim_sheet as ts

PAD = 3  # pixels kept free at strip edges so neighbouring strips do not bleed in


def strip_range(name):
    top, height = ts.STRIPS[name]
    return 1 - (top + height - PAD) / ts.SIZE, 1 - (top + PAD) / ts.SIZE   # v bottom, v top


def cell_rect(name):
    left = ts.CELLS[name]
    top, height = ts.STRIPS["cells"]
    return ((left + PAD) / ts.SIZE, 1 - (top + height - PAD) / ts.SIZE,
            (left + height - PAD) / ts.SIZE, 1 - (top + PAD) / ts.SIZE)


class Part:
    """One mesh object being built. detail 0 = close view, 1 = far view."""

    def __init__(self, name, detail, seed=1):
        self.name, self.detail = name, detail
        self.bm = bmesh.new()
        self.bm.loops.layers.uv.new("UVMap")
        self.random = random.Random(seed)

    def _merge(self, piece, matrix):
        piece.transform(matrix)
        bmesh.ops.recalc_face_normals(piece, faces=piece.faces)
        tmp = bpy.data.meshes.new("tmp")
        piece.to_mesh(tmp)
        piece.free()
        self.bm.from_mesh(tmp)
        bpy.data.meshes.remove(tmp)

    def _project(self, bm, strip, grain=None):
        """Flat projection per face; the texture's long direction follows the face's longest side (or 'grain' axis)."""
        uv = bm.loops.layers.uv.new("UVMap")
        for face in bm.faces:
            axis = max(range(3), key=lambda i: abs(face.normal[i]))
            sides = [i for i in range(3) if i != axis]
            size = {i: max(l.vert.co[i] for l in face.loops) - min(l.vert.co[i] for l in face.loops) for i in sides}
            if strip in ts.CELLS:
                u0, v0, u1, v1 = cell_rect(strip)
                low = {i: min(l.vert.co[i] for l in face.loops) for i in sides}
                for l in face.loops:
                    a, b = ((l.vert.co[i] - low[i]) / max(size[i], 1e-6) for i in sides)
                    l[uv].uv = (u0 + a * (u1 - u0), v0 + b * (v1 - v0))
                continue
            along = grain if grain in sides else max(sides, key=lambda i: size[i])
            across = sides[0] if sides[1] == along else sides[1]
            low = min(l.vert.co[across] for l in face.loops)
            v0, v1 = strip_range(strip)
            want = size[across] / ts.TILE_METERS
            scale = min(1.0, (v1 - v0) / max(want, 1e-6)) / ts.TILE_METERS
            start = v0 + self.random.random() * max(0.0, (v1 - v0) - want) if strip not in ("steel_rivet", "stone") else v0
            if strip in ("steel_rivet", "stone") and size[across] > 0.15:
                scale = (v1 - v0) / size[across]      # keep both rivet rows / whole stones
            shift = self.random.random()
            for l in face.loops:
                l[uv].uv = (l.vert.co[along] / ts.TILE_METERS + shift, start + (l.vert.co[across] - low) * scale)

    def box(self, size, at, strip, chamfer=0.02, turn=None, grain=None):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.scale(bm, vec=size, verts=bm.verts)
        if chamfer and self.detail == 0:
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=chamfer, segments=1, affect="EDGES", profile=0.5)
        bm.normal_update()
        self._project(bm, strip, grain)
        self._merge(bm, Matrix.Translation(at) @ (turn.to_4x4() if turn else Matrix()))

    def prism(self, outline, depth, at, strip, turn=None):
        """Flat outline (x, z) pushed along Y."""
        bm = bmesh.new()
        front = [bm.verts.new((x, -depth / 2, z)) for x, z in outline]
        back = [bm.verts.new((x, depth / 2, z)) for x, z in outline]
        bm.faces.new(front)
        bm.faces.new(back[::-1])
        n = len(outline)
        for i in range(n):
            bm.faces.new((front[i], back[i], back[(i + 1) % n], front[(i + 1) % n]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self._project(bm, strip)
        self._merge(bm, Matrix.Translation(at) @ (turn.to_4x4() if turn else Matrix()))

    def lathe(self, profile, sides, at, strip, direction=(1, 0, 0), cap=None, wrap=False):
        """Round part: profile = [(distance along the axis, radius)...]. wrap=True: grain runs along the axis (logs)."""
        bm = bmesh.new()
        uv = bm.loops.layers.uv.new("UVMap")
        v0, v1 = strip_range(strip)
        rings = [[bm.verts.new((x, r * math.cos(2 * math.pi * i / sides), r * math.sin(2 * math.pi * i / sides)))
                  for i in range(sides)] for x, r in profile]
        lengths = [0.0]
        for (xa, ra), (xb, rb) in zip(profile, profile[1:]):
            lengths.append(lengths[-1] + math.hypot(xb - xa, rb - ra))
        total = max(lengths[-1], 1e-6)
        widest = max(r for _, r in profile)
        around = 2 * math.pi * widest / ts.TILE_METERS
        if around > 0.6:
            around = max(1, round(around))      # whole repeats: no visible seam on big rings
        shift = self.random.random()
        turn_v = self.random.random()
        for k in range(len(rings) - 1):
            for i in range(sides):
                j = (i + 1) % sides
                f = bm.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
                corners = ((k, i), (k, i + 1), (k + 1, i + 1), (k + 1, i))
                for l, (kk, ii) in zip(f.loops, corners):
                    if wrap:
                        # up and back down the strip, so the texture has no seam around the log
                        a = abs(((ii / sides) * 2 + turn_v * 2) % 2 - 1) if sides % 2 == 0 else ii / sides
                        l[uv].uv = (profile[kk][0] / ts.TILE_METERS + shift, v0 + a * (v1 - v0))
                    else:
                        l[uv].uv = (ii / sides * around + shift,
                                    v0 + lengths[kk] / total * (v1 - v0))
        for ring in (rings[0], rings[-1]):
            f = bm.faces.new(ring)
            r = max(v.co.yz.length for v in ring)
            if cap in ts.CELLS:
                u0, w0, u1, w1 = cell_rect(cap)
            else:
                (w0, w1), u0 = strip_range(cap or strip), shift
                u1 = u0 + (w1 - w0)
            for l in f.loops:
                l[uv].uv = (u0 + (l.vert.co.y / r * 0.5 + 0.5) * (u1 - u0), w0 + (l.vert.co.z / r * 0.5 + 0.5) * (w1 - w0))
        turn = Vector((1, 0, 0)).rotation_difference(Vector(direction)).to_matrix().to_4x4()
        self._merge(bm, Matrix.Translation(at) @ turn)

    def log(self, length, radius, at, direction):
        n = 12 if self.detail == 0 else 6
        h, c = length / 2, radius * 0.16
        profile = [(-h, radius - c), (-h + c, radius), (h - c, radius), (h, radius - c)] if self.detail == 0 \
            else [(-h, radius), (h, radius)]
        self.lathe(profile, n, at, "log", direction, cap="log_end", wrap=True)

    def wavy_sheet(self, width, length, thickness, waves, depth, matrix, strip="roof"):
        """Corrugated sheet: waves across X, slope runs along Y."""
        bm = bmesh.new()
        uv = bm.loops.layers.uv.new("UVMap")
        v0, v1 = strip_range(strip)
        steps = waves * 4 if self.detail == 0 else 1
        xs = [-width / 2 + width * i / steps for i in range(steps + 1)]
        zs = [depth * math.cos(2 * math.pi * i / 4) if self.detail == 0 else 0.0 for i in range(steps + 1)]
        grid = {(i, s, t): bm.verts.new((xs[i], (s - 0.5) * length, zs[i] + (t - 0.5) * thickness))
                for i in range(steps + 1) for s in (0, 1) for t in (0, 1)}
        quads = []
        for i in range(steps):
            quads += [[(i, 0, 1), (i + 1, 0, 1), (i + 1, 1, 1), (i, 1, 1)], [(i, 0, 0), (i, 1, 0), (i + 1, 1, 0), (i + 1, 0, 0)],
                      [(i, 0, 0), (i + 1, 0, 0), (i + 1, 0, 1), (i, 0, 1)], [(i, 1, 0), (i, 1, 1), (i + 1, 1, 1), (i + 1, 1, 0)]]
        quads += [[(0, 0, 0), (0, 0, 1), (0, 1, 1), (0, 1, 0)], [(steps, 0, 0), (steps, 1, 0), (steps, 1, 1), (steps, 0, 1)]]
        shift = self.random.random()
        for q in quads:
            f = bm.faces.new([grid[k] for k in q])
            for l, k in zip(f.loops, q):
                l[uv].uv = (xs[k[0]] / ts.TILE_METERS + shift + k[2] * 0.01, v0 + k[1] * (v1 - v0))
        self._merge(bm, matrix)

    def finish(self, material, parent=None, pivot=(0, 0, 0)):
        bmesh.ops.triangulate(self.bm, faces=self.bm.faces)
        bmesh.ops.translate(self.bm, vec=-Vector(pivot), verts=self.bm.verts)
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        mesh.materials.append(material)
        mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
        mesh.set_sharp_from_angle(angle=math.radians(35))
        ob = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(ob)
        ob.parent = parent
        return ob


def empty(name, at=(0, 0, 0), parent=None):
    ob = bpy.data.objects.new(name, None)
    ob.empty_display_size = 0.3
    bpy.context.scene.collection.objects.link(ob)
    ob.location = at
    ob.parent = parent
    return ob


def new_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"


def trim_material(name, paths):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    shader = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")

    def image(kind):
        node = nodes.new("ShaderNodeTexImage")
        node.image = next(i for i in bpy.data.images if i.filepath_raw == paths[kind])
        return node

    base, normal, mask = image("BaseColor"), image("Normal"), image("MetallicSmoothness")
    links.new(base.outputs["Color"], shader.inputs["Base Color"])
    bump = nodes.new("ShaderNodeNormalMap")
    links.new(normal.outputs["Color"], bump.inputs["Color"])
    links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    links.new(mask.outputs["Color"], shader.inputs["Metallic"])
    rough = nodes.new("ShaderNodeMath")
    rough.operation = "SUBTRACT"
    rough.inputs[0].default_value = 1.0
    links.new(mask.outputs["Alpha"], rough.inputs[1])
    links.new(rough.outputs[0], shader.inputs["Roughness"])
    return mat


def export_fbx(path, root):
    """Writes the model so that every part arrives in Unity with rotation 0 and scale 1.
    The exporter's own option (bake_space_transform) puts parts of parts (door on a pivot) in the wrong place,
    so the turn from Z-up to Y-up is done here: parts are turned, the root is turned back, the two cancel out in the file."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    tree = [root, *root.children_recursive]
    assert all(ob.matrix_basis.to_3x3() == Matrix.Identity(3) for ob in tree), "parts must have no rotation or scale"
    y_up = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))

    def turn(matrix):
        for ob in tree:
            if ob.type == "MESH":
                ob.data.transform(matrix)
            if ob is not root:
                ob.location = matrix @ ob.location

    turn(y_up)
    root.matrix_basis = y_up.inverted()
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    for ob in [root, *root.children_recursive]:
        ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"EMPTY", "MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=False, mesh_smooth_type="FACE", use_tspace=False, bake_anim=False,
                             add_leaf_bones=False, path_mode="STRIP")
    root.matrix_basis = Matrix()
    turn(y_up.inverted())
    bpy.context.view_layer.update()


def triangles(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons) if ob.type == "MESH" else 0
