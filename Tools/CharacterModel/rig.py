import math

import bpy
from mathutils import Euler, Vector

import skeleton as sk


def build(objects, scene):
    data = bpy.data.armatures.new("Armature")
    arm = bpy.data.objects.new("SnailGirl", data)
    scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (h, t, _) in sk.BONES.items():
        b = data.edit_bones.new(name)
        b.head, b.tail = h, t
    for name, (_, _, p) in sk.BONES.items():
        if p:
            data.edit_bones[name].parent = data.edit_bones[p]
    bpy.ops.object.mode_set(mode="OBJECT")
    for ob in objects:
        ob.parent = arm
        mod = ob.modifiers.new("Armature", "ARMATURE")
        mod.object = arm
        ob.modifiers.move(len(ob.modifiers) - 1, 0)
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    return arm


def export(objects, arm, path):
    shown = []
    for ob in objects:
        for m in ob.modifiers:
            if m.type == "SOLIDIFY":
                m.show_viewport = m.show_render = False
                shown.append((m, m.material_offset))
        slots = ob.data.materials
        while slots[len(slots) - 1].name == "Outline":
            slots.pop(index=len(slots) - 1)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objects + [arm]:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False,
                             bake_anim=False, use_mesh_modifiers=False, mesh_smooth_type="OFF", apply_scale_options="FBX_SCALE_ALL",
                             use_armature_deform_only=False)
    for m, count in shown:
        m.show_viewport = m.show_render = True
        for _ in range(count):
            m.id_data.data.materials.append(bpy.data.materials["Outline"])


def turn(arm, bone, x=0, y=0, z=0):
    pb = arm.pose.bones[bone]
    rest = arm.data.bones[bone].matrix_local.to_3x3()
    rot = Euler([math.radians(a) for a in (x, y, z)]).to_matrix()
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = (rest.inverted() @ rot @ rest).to_quaternion()
