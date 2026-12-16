"""Renders a model from several sides into one folder (STEP 112). Pictures only, nothing is changed.
Run: blender -b <file.blend> --python ArtSource/Tools/preview.py -- <output folder> [size in metres]
(모델을 여러 방향에서 찍는다)
"""
import math
import os
import sys

import bpy
from mathutils import Euler, Vector

args = sys.argv[sys.argv.index("--") + 1:]
out, size = args[0], float(args[1]) if len(args) > 1 else 4.0
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 48
scene.cycles.use_denoising = True
scene.render.resolution_x, scene.render.resolution_y = 900, 700
scene.view_settings.view_transform = "Standard"

world = bpy.data.worlds.new("w")
world.use_nodes = True
nodes = world.node_tree.nodes
sky = next((n for n in nodes if n.type == "BACKGROUND"), None) or nodes.new("ShaderNodeBackground")
sky.inputs[0].default_value = (0.55, 0.68, 0.85, 1)
sky.inputs[1].default_value = 0.7
end = next((n for n in nodes if n.type == "OUTPUT_WORLD"), None) or nodes.new("ShaderNodeOutputWorld")
world.node_tree.links.new(sky.outputs[0], end.inputs[0])
scene.world = world
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
sun.data.energy, sun.data.color, sun.data.angle = 3.5, (1.0, 0.9, 0.76), 0.02
sun.rotation_euler = Euler((math.radians(48), 0, math.radians(-35)))
scene.collection.objects.link(sun)
bpy.ops.mesh.primitive_plane_add(size=80)
ground = bpy.data.materials.new("ground")
ground.use_nodes = True
g = next(n for n in ground.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
g.inputs["Base Color"].default_value = (0.147, 0.091, 0.058, 1)
g.inputs["Roughness"].default_value = 0.9
bpy.context.object.data.materials.append(ground)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
cam.data.angle = math.radians(35)
scene.collection.objects.link(cam)
scene.camera = cam


def show(level):
    for ob in bpy.data.objects:
        if "_LOD" in ob.name:
            ob.hide_render = not ob.name.endswith("_LOD%d" % level)


def shot(name, yaw, pitch, distance, height=0.42):
    target = Vector((0, 0, size * height))
    a, b = math.radians(yaw), math.radians(pitch)
    cam.location = target + Vector((math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), math.sin(b))) * size * distance
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(out, name + ".png")
    bpy.ops.render.render(write_still=True)


show(0)
shot("1_game_angle", 35, 50, 2.9)
shot("2_front", 0, 8, 2.6)
shot("3_side_back", 145, 35, 2.8)
pivot = bpy.data.objects.get("DoorPivot")
if pivot:
    pivot.rotation_euler.z = math.radians(-105)
    shot("4_door_open", 35, 25, 2.7)
    pivot.rotation_euler.z = 0
show(1)
shot("5_far_version", 35, 50, 2.9)
