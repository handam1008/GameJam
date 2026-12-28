import math
import os
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import head
import outfit
import rig
import textures

args = sys.argv[sys.argv.index("--") + 1:]
OUT = args[0]
MODE = args[1] if len(args) > 1 else "all"
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def image(name, px):
    h, w = px.shape[:2]
    img = bpy.data.images.new(name, w, h)
    rgba = np.ones((h, w, 4), np.float32)
    rgba[..., :3] = np.clip(px, 0, 255) / 255
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = os.path.join(OUT, name + ".png")
    img.file_format = "PNG"
    img.save()
    return img


def toon(name, img, shade=(0.84, 0.72, 0.80), flat=False):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    tex = n.new("ShaderNodeTexImage")
    tex.image = img
    out = n.new("ShaderNodeOutputMaterial")
    emit = n.new("ShaderNodeEmission")
    l.new(emit.outputs[0], out.inputs[0])
    if flat:
        l.new(tex.outputs[0], emit.inputs[0])
        return m
    dif = n.new("ShaderNodeBsdfDiffuse")
    dif.inputs[0].default_value = (1, 1, 1, 1)
    rgb = n.new("ShaderNodeShaderToRGB")
    ramp = n.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.30
    ramp.color_ramp.elements[1].position = 0.42
    ramp.color_ramp.elements[0].color = (*shade, 1)
    mul = n.new("ShaderNodeMix")
    mul.data_type = "RGBA"
    mul.blend_type = "MULTIPLY"
    mul.inputs[0].default_value = 1
    l.new(dif.outputs[0], rgb.inputs[0])
    l.new(rgb.outputs[0], ramp.inputs[0])
    l.new(ramp.outputs[0], mul.inputs[6])
    l.new(tex.outputs[0], mul.inputs[7])
    l.new(mul.outputs[2], emit.inputs[0])
    return m


line = bpy.data.materials.new("Outline")
line.use_nodes = True
nodes, links = line.node_tree.nodes, line.node_tree.links
nodes.clear()
o, e = nodes.new("ShaderNodeOutputMaterial"), nodes.new("ShaderNodeEmission")
e.inputs[0].default_value = (0.16, 0.065, 0.05, 1)
links.new(e.outputs[0], o.inputs[0])
line.use_backface_culling = True

MATS = {
    "Outfit": toon("SnailGirl_Outfit", image("SnailGirl_Outfit", textures.atlas())),
    "Face": toon("SnailGirl_Face", image("SnailGirl_Face", textures.face()), (0.96, 0.80, 0.80)),
    "Hair": toon("SnailGirl_Hair", image("SnailGirl_Hair", textures.hair()), (0.93, 0.74, 0.58)),
    "Eyes": toon("SnailGirl_Eyes", image("SnailGirl_Eyes", textures.eyes()), flat=True)}
MATS["Lining"] = toon("SnailGirl_Lining", bpy.data.images["SnailGirl_Outfit"])
MATS["Lines"] = toon("SnailGirl_Lines", bpy.data.images["SnailGirl_Outfit"], flat=True)


def mesh_object(name, parts, mat, outline=0.0):
    verts, faces, uvs, normals, inner = [], [], [], [], []
    keys, weights, base = {}, {}, 0
    total = sum(len(p.v) for p in parts)
    for p in parts:
        verts.append(p.v)
        for f, c in zip(p.f, p.color):
            faces.append(tuple(i + base for i in f))
            inner.append(int(c.endswith("*")))
            for i in f:
                uvs.append(p.uv[i] if p.uv is not None else (textures.column(c.rstrip("*")), 0.03 + 0.94 * p.g[i]))
        for k, w in p.w.items():
            weights.setdefault(k, np.zeros(total))[base:base + len(p.v)] = w
        for k, s in p.keys.items():
            keys.setdefault(k, []).append((base, s))
        normals.append(p.normals)
        base += len(p.v)
    verts = np.concatenate(verts)
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts.tolist(), [], faces)
    me.materials.append(mat)
    if any(inner):
        me.materials.append(MATS["Lining"])
        me.polygons.foreach_set("material_index", inner)
    uv = me.uv_layers.new(name="UVMap")
    uv.data.foreach_set("uv", np.asarray(uvs, np.float32).ravel())
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.validate()
    if normals[0] is not None and len(parts) == 1:
        me.normals_split_custom_set_from_vertices(normals[0].tolist())
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    for k, w in weights.items():
        g = ob.vertex_groups.new(name=k)
        for i in np.nonzero(w > 0.004)[0]:
            g.add([int(i)], float(w[i]), "REPLACE")
    if keys:
        ob.shape_key_add(name="Basis")
        for k, items in keys.items():
            sk = ob.shape_key_add(name=k)
            co = verts.copy()
            for b, s in items:
                co[b:b + len(s)] = s
            sk.data.foreach_set("co", co.astype(np.float32).ravel())
            sk.value = 0
    if outline:
        slots = len(me.materials)
        for _ in range(slots):
            me.materials.append(line)
        so = ob.modifiers.new("Outline", "SOLIDIFY")
        so.thickness = outline
        so.offset = 1
        so.use_flip_normals = True
        so.material_offset = slots
        so.use_rim = False
    print(name, "tris", sum(len(f) - 2 for f in faces))
    return ob


def both(parts):
    return parts + [p.mirrored() for p in parts]


def eyes():
    left = head.eye()
    right = left.mirrored()
    right.uv = left.uv.copy()
    right.uv[:, 0] = 0.25 - (left.uv[:, 0] - 0.75)
    return [left, right]


objects = [
    mesh_object("Face", [head.head()], MATS["Face"], 0.0010),
    mesh_object("Eyes", eyes(), MATS["Eyes"]),
    mesh_object("FaceLines", both(head.eye_lines()) + head.mouth(), MATS["Lines"]),
    mesh_object("Hair", head.hair(), MATS["Hair"], 0.0012)]

objects.append(mesh_object("Outfit", outfit.parts(), MATS["Outfit"], 0.0011))
arm = rig.build(objects, scene)
rig.export(objects, arm, os.path.join(OUT, "SnailGirl.fbx"))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "SnailGirl.blend"))

exec(open(os.path.join(HERE, "render.py"), encoding="utf-8").read())
