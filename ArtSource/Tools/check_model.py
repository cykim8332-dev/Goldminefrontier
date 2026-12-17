"""Checks a finished model file against ART_GUIDE.md before it may go into the game (STEP 112).
(게임에 넣기 전에 모델 파일을 검사한다: 크기·기준점·방향·삼각형 수·재질·텍스처·메시 오류 → 통과/실패)

Run:  blender -b --factory-startup --python ArtSource/Tools/check_model.py -- <model.fbx> <kind> [--size X Y Z] [--front NAME]
      kind: character | vehicle | building | vein | tree | prop
      --size  largest allowed width (X), length (Y) and height (Z) in metres
      --front name of a part that must be on the front side (checks the direction)
      --textures NAME  only check texture files starting with NAME in the model's folder
Exit code 0 = everything passed, 1 = something failed.
"""
import argparse
import os
import sys

import bmesh
import bpy
from mathutils import Vector

# kind: (close triangles low, high, far triangles high, materials, texture pixels)  — ART_GUIDE.md section 4
BUDGET = {
    "character": (5000, 8000, 2400, 1, 1024), "vehicle": (10000, 15000, 4800, 2, 1024),
    "building": (5000, 10000, 2400, 2, 1024), "vein": (1500, 3000, 600, 1, 1024),
    "tree": (300, 800, 120, 1, 512), "prop": (300, 1500, None, 1, 512),
}
results = []


def check(name, ok, detail=""):
    results.append(ok)
    print("%s  %-34s %s" % ("PASS" if ok else "FAIL", name, detail))


def mesh_problems(ob):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)   # the file splits corners that have two normals
    tiny = sum(1 for f in bm.faces if f.calc_area() < 1e-8)
    open_edges = sum(1 for e in bm.edges if len(e.link_faces) == 1)
    loose = sum(1 for v in bm.verts if not v.link_faces)
    # every closed piece must have its faces pointing outwards
    flipped, seen = 0, set()
    for start in bm.faces:
        if start in seen:
            continue
        piece, stack = [], [start]
        seen.add(start)
        while stack:
            f = stack.pop()
            piece.append(f)
            for e in f.edges:
                if len(e.link_faces) != 2:
                    continue          # two pieces that only touch here are still two pieces
                for g in e.link_faces:
                    if g not in seen:
                        seen.add(g)
                        stack.append(g)
        centre = piece[0].verts[0].co.copy()
        volume = sum((f.verts[0].co - centre).dot((f.verts[i].co - centre).cross(f.verts[i + 1].co - centre))
                     for f in piece for i in range(1, len(f.verts) - 1))
        flipped += volume < -1e-9
    bm.free()
    return tiny, open_edges, loose, flipped


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("model")
    ap.add_argument("kind", choices=BUDGET)
    ap.add_argument("--size", nargs=3, type=float)
    ap.add_argument("--front")
    ap.add_argument("--textures", default="")
    a = ap.parse_args(sys.argv[sys.argv.index("--") + 1:])
    low, high, far, materials, pixels = BUDGET[a.kind]

    bpy.ops.wm.read_factory_settings(use_empty=True)
    if a.model.lower().endswith(".fbx"):
        bpy.ops.import_scene.fbx(filepath=a.model)
    else:
        bpy.ops.import_scene.gltf(filepath=a.model)
    bpy.context.view_layer.update()
    print("\nMODEL CHECK  %s  (%s)" % (os.path.basename(a.model), a.kind))

    # Blender adds a small ball to draw bones with; it is not part of the model
    bone_shapes = {b.custom_shape for o in bpy.data.objects if o.type == "ARMATURE" for b in o.pose.bones if b.custom_shape}
    meshes = [o for o in bpy.data.objects if o.type == "MESH" and o not in bone_shapes]
    check("has a mesh", bool(meshes), "%d parts" % len(meshes))
    if not meshes:
        return
    near = [o for o in meshes if "_LOD" not in o.name or o.name.endswith("_LOD0")]
    distant = [o for o in meshes if o.name.endswith("_LOD1")]

    def count(obs):
        return sum(len(p.vertices) - 2 for o in obs for p in o.data.polygons)

    check("close triangles", low <= count(near) <= high, "%d (allowed %d-%d)" % (count(near), low, high))
    if far:
        check("far version triangles", bool(distant) and count(distant) <= far,
              "%d (at most %d)" % (count(distant), far) if distant else "no _LOD1 part")

    points = [o.matrix_world @ v.co for o in near for v in o.data.vertices]
    lo = Vector([min(p[i] for p in points) for i in range(3)])
    hi = Vector([max(p[i] for p in points) for i in range(3)])
    size = hi - lo
    if a.size:
        fits = all(size[i] <= a.size[i] + 0.005 for i in range(3)) and all(size[i] >= a.size[i] * 0.8 for i in range(3))
        check("size in metres", fits, "%.2f x %.2f x %.2f (wanted up to %.2f x %.2f x %.2f, at least 80%%)" % (*size, *a.size))
    check("stands on the ground (z = 0)", abs(lo.z) < 0.01, "lowest point %.3f m" % lo.z)
    mid = (lo + hi) / 2
    check("pivot in the middle", abs(mid.x) < 0.05 and abs(mid.y) < 0.05, "off by %.3f, %.3f m" % (mid.x, mid.y))
    if a.front:
        part = next((o for o in meshes if a.front in o.name), None)
        y = sum((part.matrix_world @ v.co).y for v in part.data.vertices) / len(part.data.vertices) if part else 0
        check("front looks the right way", part is not None and y < -0.1, "%s at y = %.2f" % (a.front, y) if part else "part not found")
    scaled = [o.name for o in bpy.data.objects if any(abs(abs(s) - 1) > 1e-3 for s in o.matrix_world.to_scale())]
    check("scale is 1", not scaled, ", ".join(scaled[:4]))

    used = {s.material.name for o in meshes for s in o.material_slots if s.material}
    check("materials", 1 <= len(used) <= materials, "%d (at most %d)" % (len(used), materials))
    bad_uv = []
    for o in meshes:
        layers = o.data.uv_layers
        if len(layers) != 1:            # Unity reads the first set, which may be an empty one
            bad_uv.append("%s has %d sets" % (o.name, len(layers)))
            continue
        uvs = [tuple(round(c, 4) for c in d.uv) for d in layers[0].data]
        if len(set(uvs)) < len(o.data.polygons) * 0.1:
            bad_uv.append(o.name + " is empty")
    check("texture coordinates (UV)", not bad_uv, ", ".join(bad_uv))

    tiny = open_edges = loose = flipped = 0
    for o in meshes:
        t, e, l, f = mesh_problems(o)
        tiny, open_edges, loose, flipped = tiny + t, open_edges + e, loose + l, flipped + f
    check("no holes", open_edges == 0, "%d open edges" % open_edges)
    check("no broken faces or loose points", tiny == 0 and loose == 0, "%d tiny faces, %d loose points" % (tiny, loose))
    check("no inside-out pieces", flipped == 0, "%d pieces" % flipped)

    folder = os.path.dirname(os.path.abspath(a.model))
    inside = [i for i in bpy.data.images if i.packed_file]      # textures stored in the model file itself
    files = [] if inside else [f for f in os.listdir(folder) if f.lower().endswith((".png", ".jpg", ".tga")) and f.startswith(a.textures)]
    images = [bpy.data.images.load(os.path.join(folder, f)) for f in files] + inside
    big = ["%s %dx%d" % (i.name, *i.size) for i in images if max(i.size) > pixels or any(s & (s - 1) for s in i.size)]
    check("textures", bool(images) and not big, "%d files, at most %d px" % (len(images), pixels) if not big else "; ".join(big))


try:
    main()
    ok = bool(results) and all(results)
except Exception as error:   # a file that cannot be read is a failed file
    print("FAIL  could not be checked:", error)
    ok = False
print("RESULT: %s (%d of %d checks passed)" % ("PASS" if ok else "FAIL", sum(results), len(results)))
sys.stdout.flush()
os._exit(0 if ok else 1)
