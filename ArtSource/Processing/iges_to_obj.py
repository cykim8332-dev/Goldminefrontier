import sys, time, os
import Part, MeshPart
src, dst = os.environ["IGES_IN"], os.environ["OBJ_OUT"]
t = time.time()
shape = Part.Shape(); shape.read(src)
print("READ", round(time.time()-t), "s solids", len(shape.Solids), "shells", len(shape.Shells), "faces", len(shape.Faces), "bbox", shape.BoundBox, flush=True)
parts = shape.Solids or shape.Shells or [shape]
vbase = 1; tris = 0
with open(dst, "w") as f:
    for i, s in enumerate(parts):
        b = s.BoundBox
        defl = max(0.5, b.DiagonalLength * 0.01)
        m = MeshPart.meshFromShape(Shape=s, LinearDeflection=defl, AngularDeflection=0.6, Relative=False)
        pts, faces = m.Topology
        f.write("o part_%d\n" % i)
        for p in pts: f.write("v %.3f %.3f %.3f\n" % (p.x, p.y, p.z))
        for a, b2, c in faces: f.write("f %d %d %d\n" % (a+vbase, b2+vbase, c+vbase))
        vbase += len(pts); tris += len(faces)
print("DONE", round(time.time()-t), "s parts", len(parts), "triangles", tris, flush=True)
