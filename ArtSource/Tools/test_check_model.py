"""Proves that check_model.py really catches mistakes: breaks the gold vault in eleven ways and checks each one (STEP 112).
(검사 도구 시험: 금 창고를 일부러 열한 가지로 망가뜨려 모두 실패로 잡는지 확인)
Run: blender -b --factory-startup --python ArtSource/Tools/test_check_model.py -- <empty temp folder>
"""
import os
import shutil
import subprocess
import sys

import bmesh
import bpy
from mathutils import Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import kit  # noqa: E402

TEMP = sys.argv[sys.argv.index("--") + 1]
MODELS = os.path.join(HERE, "..", "..", "Assets", "_Game", "Art", "Models", "Buildings")


def mesh_edit(change):
    ob = bpy.data.objects["GoldVault_LOD0"]
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.faces.ensure_lookup_table()
    change(bm)
    bm.to_mesh(ob.data)
    bm.free()


def root():
    return bpy.data.objects["GoldVault"]


def transform_all(matrix):
    for ob in root().children_recursive:
        if ob.type == "MESH":
            local = ob.matrix_world.inverted() @ matrix @ ob.matrix_world
            ob.data.transform(local)


def extra_materials():
    ob = bpy.data.objects["GoldVault_LOD0"]
    for i in range(3):
        ob.data.materials.append(bpy.data.materials.new("extra%d" % i))
        ob.data.polygons[i].material_index = i + 1


def flip_piece(bm):
    seen, stack = {bm.faces[0]}, [bm.faces[0]]
    while stack:
        for e in stack.pop().edges:
            for g in e.link_faces:
                if g not in seen:
                    seen.add(g)
                    stack.append(g)
    bmesh.ops.reverse_faces(bm, faces=list(seen))


def many_triangles(bm):
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)


def empty_uv():
    for value in bpy.data.objects["GoldVault_LOD0"].data.uv_layers[0].data:
        value.uv = (0, 0)


CASES = [
    ("empty texture coordinates", "texture coordinates", empty_uv),
    ("two sets of coordinates", "texture coordinates", lambda: bpy.data.objects["GoldVault_LOD0"].data.uv_layers.new(name="second")),
    ("good model", "", lambda: None),
    ("too big", "size in metres", lambda: transform_all(Matrix.Scale(1.5, 4))),
    ("floating", "stands on the ground", lambda: transform_all(Matrix.Translation((0, 0, 0.3)))),
    ("pivot at the corner", "pivot in the middle", lambda: transform_all(Matrix.Translation((2, 2, 0)))),
    ("turned around", "front looks the right way", lambda: transform_all(Matrix.Rotation(3.14159, 4, "Z"))),
    ("hole", "no holes", lambda: mesh_edit(lambda bm: bmesh.ops.delete(bm, geom=bm.faces[:2], context="FACES"))),
    ("inside-out piece", "no inside-out pieces", lambda: mesh_edit(flip_piece)),
    ("too many triangles", "close triangles", lambda: mesh_edit(many_triangles)),
    ("too many materials", "materials", extra_materials),
    ("no far version", "far version triangles", lambda: [bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o.name.endswith("_LOD1")]),
]
bad = 0
for i, (title, expected, change) in enumerate(CASES):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, "..", "Buildings", "GoldVault.blend"))
    bpy.context.view_layer.update()
    change()
    folder = os.path.join(TEMP, "case%d" % i)
    os.makedirs(folder, exist_ok=True)
    shutil.copy(os.path.join(MODELS, "T_BuildingTrim_BaseColor.png"), folder)
    path = os.path.join(folder, "model.fbx")
    kit.export_fbx(path, root())
    run = subprocess.run([bpy.app.binary_path, "-b", "--factory-startup", "--python", os.path.join(HERE, "check_model.py"), "--",
                          path, "building", "--size", "4", "4", "4", "--front", "GoldVault_Door"], capture_output=True, text=True)
    failed = [line[6:40].strip() for line in run.stdout.splitlines() if line.startswith("FAIL")]
    ok = (run.returncode == 0 and not failed) if not expected else (run.returncode == 1 and any(f.startswith(expected) for f in failed))
    bad += not ok
    print("%s  %-22s -> %s" % ("CAUGHT" if ok and expected else "OK" if ok else "MISSED", title, failed or "all passed"))
print("RESULT: %d of %d cases right" % (len(CASES) - bad, len(CASES)))
sys.stdout.flush()
os._exit(1 if bad else 0)
