sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy = 3.2
sun.data.angle = 0.02
sun.rotation_euler = (math.radians(48), 0, math.radians(-32))
scene.collection.objects.link(sun)
world = bpy.data.worlds.new("World")
world.use_nodes = True
bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
bg.inputs[0].default_value = (0.80, 0.87, 0.86, 1)
bg.inputs[1].default_value = 1.0
scene.world = world
scene.render.engine = "BLENDER_EEVEE"
scene.eevee.taa_render_samples = 24
scene.view_settings.view_transform = "Standard"
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
scene.collection.objects.link(cam)
scene.camera = cam


def shot(yaw, pitch, center, height, size):
    a, p = math.radians(yaw), math.radians(pitch)
    d = Vector((math.sin(a) * math.cos(p), -math.cos(a) * math.cos(p), math.sin(p)))
    cam.data.lens = 85
    cam.data.sensor_fit = "VERTICAL"
    cam.data.sensor_height = 24
    dist = height / 2 / math.tan(math.atan(12 / 85))
    cam.location = Vector(center) + d * dist
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = os.path.join(OUT, "_shot.png")
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(scene.render.filepath)
    px = np.empty(size[0] * size[1] * 4, np.float32)
    im.pixels.foreach_get(px)
    bpy.data.images.remove(im)
    return px.reshape(size[1], size[0], 4)


def sheet(name, shots):
    if MODE != "all" and name not in MODE.split(","):
        return
    px = np.concatenate([shot(*s) for s in shots], 1)
    im = bpy.data.images.new(name, px.shape[1], px.shape[0])
    im.pixels.foreach_set(px.ravel())
    im.filepath_raw = os.path.join(OUT, name + ".png")
    im.file_format = "PNG"
    im.save()


FC = (0, 0, 1.005)
sheet("view_face", [(0, 0, FC, 0.36, (620, 640)), (35, 0, FC, 0.36, (620, 640)), (90, 0, FC, 0.36, (620, 640))])
sheet("view_head", [(180, 0, FC, 0.40, (460, 480)), (140, 10, FC, 0.40, (460, 480)), (-40, 25, FC, 0.40, (460, 480)), (-20, -20, FC, 0.40, (460, 480))])
BC = (0, 0, 0.60)
sheet("view_body", [(a, 3, BC, 1.36, (470, 880)) for a in (0, 40, 90, 180)])
sheet("view_close", [(0, 5, (0, 0, 0.74), 0.36, (620, 640)), (50, 10, (0.08, 0, 0.56), 0.34, (620, 640)), (60, 5, (0.21, 0, 0.56), 0.16, (620, 640))])
sheet("view_close2", [(30, 20, (0.02, 0, 0.12), 0.34, (620, 640)), (150, 15, (0, 0, 0.74), 0.42, (620, 640)), (35, 12, (0.06, -0.06, 1.06), 0.16, (620, 640))])
for bone, x, y, z in (("LeftUpperArm", 0, 22, 0), ("LeftLowerArm", -18, 0, 0), ("RightUpperArm", -35, 75, 0), ("RightLowerArm", -40, 70, 0),
                      ("RightHand", 0, 0, 0), ("Head", 4, 8, 0), ("LeftUpperLeg", -25, 0, 0), ("LeftLowerLeg", 45, 0, 0), ("Chest", 0, -3, 0)):
    rig.turn(arm, bone, x, y, z)
bpy.context.view_layer.update()
sheet("view_pose", [(a, 3, BC, 1.36, (560, 880)) for a in (0, 35, -60)])
