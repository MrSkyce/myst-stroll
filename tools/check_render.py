"""Blender: import the exported island and render check views. args: gltf outdir"""
import bpy, sys, time, mathutils
src, out = sys.argv[sys.argv.index("--") + 1:][:2]
t = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src); print("IMPORT %.0fs objects %d" % (time.time() - t, len(bpy.data.objects)), flush=True)
lo = [1e9] * 3; hi = [-1e9] * 3; big = []
for o in bpy.data.objects:
    if o.type != "MESH": continue
    c = [o.matrix_world @ mathutils.Vector(v) for v in o.bound_box]
    for i in range(3): lo[i] = min(lo[i], *(v[i] for v in c)); hi[i] = max(hi[i], *(v[i] for v in c))
    d = max(max(v[i] for v in c) - min(v[i] for v in c) for i in range(3))
    if d > 150: big.append((round(d), o.name, [m.name for m in o.data.materials][:2])); o.hide_render = True
bpy.ops.wm.save_as_mainfile(filepath=out + "/check.blend", compress=False)
print("BOUNDS", [round(x) for x in lo], [round(x) for x in hi]); print("BIG (hidden in check)", sorted(big, reverse=True)[:25], flush=True)
s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.device = "CPU"; s.cycles.samples = 12; s.cycles.use_denoising = True
s.cycles.max_bounces = 3; s.cycles.transparent_max_bounces = 12; s.render.resolution_x, s.render.resolution_y = 960, 540; s.view_settings.view_transform = "Standard"
w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.6, .75, .95, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .8
L = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); L.data.energy = 3; L.rotation_euler = (.7, .3, .5); s.collection.objects.link(L)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); s.collection.objects.link(cam); s.camera = cam; cam.data.clip_end = 2000
u = lambda x, y, z: mathutils.Vector((-x, -z, y))
for n, a, b in (("aerial_a", (75, 50, 75), (0, 0, 0)), ("aerial_b", (-75, 50, -75), (0, 0, 0)), ("start", (0.13, -4.3, 17.3), (0, -1, -6)), ("sea", (45, -3, 45), (0, 2, 0))):
    cam.location = u(*a); cam.rotation_euler = (u(*b) - u(*a)).to_track_quat("-Z", "Y").to_euler()
    s.render.filepath = "%s/%s.png" % (out, n); t = time.time(); bpy.ops.render.render(write_still=True); print("RENDER", n, "%.0fs" % (time.time() - t), flush=True)
