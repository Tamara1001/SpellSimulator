# Arboles CC0 (Quaternius, Tools/Blender/Trees) en version liviana para el mapa (arte-mapa5).
# Tronco y ramas del modelo original, reducidos (Decimate); las hojas (tarjetas con alfa, que no se pueden hornear a color de
# vertice) se cambian por copas de bloques facetados (icosaedros deformados) en los racimos de hojas del original.
# Materiales: Bark y Leaves_0/1/2 (TreeBuilder les pone el color). Origen en el pie del tronco.
# Uso: blender -b -P arboles_cc0_lite.py -- <carpeta Trees> <carpeta salida> [render.png]
import bpy, bmesh, sys, os, math, random, mathutils
args = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT = args[0], args[1]
PNG = args[2] if len(args) > 2 else None
# modelo: (tris del tronco, racimos de copa)
TREES = {"CommonTree_1": (170, 6), "CommonTree_3": (150, 5), "CommonTree_5": (150, 5), "TwistedTree_1": (300, 9), "TwistedTree_3": (300, 9)}
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

def mat(name, col):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = col; m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = col
    m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
    return m
BARK = mat("Bark", (0.36 ** 2.2, 0.24 ** 2.2, 0.16 ** 2.2, 1))
LEAVES = [mat("Leaves_%d" % i, tuple(c ** 2.2 for c in g) + (1,)) for i, g in enumerate([(0.27, 0.5, 0.2), (0.33, 0.56, 0.22), (0.22, 0.44, 0.19)])]

def kmeans(pts, k, rng):
    cs = rng.sample(pts, k)
    for _ in range(25):
        groups = [[] for _ in cs]
        for p in pts: groups[min(range(len(cs)), key=lambda i: (p - cs[i]).length_squared)].append(p)
        cs = [sum(g, mathutils.Vector()) / len(g) if g else cs[i] for i, g in enumerate(groups)]
    return cs, groups

results, x = [], 0.0
for name, (bark_tris, k) in TREES.items():
    rng = random.Random(name)
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(SRC, name + ".fbx"))
    src = [o for o in bpy.data.objects if o not in before and o.type == 'MESH'][0]
    for o in [o for o in bpy.data.objects if o not in before and o is not src]: bpy.data.objects.remove(o)
    bpy.context.view_layer.objects.active = src; src.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    me = src.data
    leaf_slots = {i for i, m in enumerate(me.materials) if m and m.name.startswith("Leaves")}
    leaf_pts = [src.matrix_world @ p.center for p in me.polygons if p.material_index in leaf_slots]
    # Tronco: borrar las caras de hojas y reducir.
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in leaf_slots], context='FACES')
    bm.to_mesh(me); bm.free()
    me.materials.clear(); me.materials.append(BARK)
    for p in me.polygons: p.material_index = 0
    me.calc_loop_triangles(); t0 = len(me.loop_triangles)
    d = src.modifiers.new("d", 'DECIMATE'); d.ratio = min(1.0, bark_tris / t0); d.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="d")
    zs = [v.co.z for v in me.vertices]; zmin = min(zs)
    foot = [v.co for v in me.vertices if v.co.z < zmin + 0.3]
    base = sum(foot, mathutils.Vector()) / len(foot)
    footr = max(math.hypot(v.x - base.x, v.y - base.y) for v in foot)
    # Copa: un bloque facetado por racimo.
    cs, groups = kmeans(leaf_pts, k, rng)
    bm = bmesh.new()
    for i, (c, g) in enumerate(zip(cs, groups)):
        if not g: continue
        dists = sorted((p - c).length for p in g)
        r = dists[int(len(dists) * 0.8)] + 0.35
        ico = bmesh.ops.create_icosphere(bm, subdivisions=1 if r > 2.2 else 0, radius=1.0)
        sx, sy, sz = r * rng.uniform(0.95, 1.15), r * rng.uniform(0.95, 1.15), r * rng.uniform(0.75, 0.9)
        rot = mathutils.Euler((0, 0, rng.uniform(0, math.tau))).to_matrix()
        for v in ico["verts"]:
            j = 1 + rng.uniform(-0.13, 0.13)
            v.co = c + rot @ mathutils.Vector((v.co.x * sx * j, v.co.y * sy * j, v.co.z * sz * j))
        faces = {f for v in ico["verts"] for f in v.link_faces}
        for f in faces: f.material_index = 1 + i % 3
    crown = bpy.data.meshes.new(name + "_copa"); bm.to_mesh(crown); bm.free()
    co = bpy.data.objects.new(name + "_copa", crown); sc.collection.objects.link(co)
    for m in [BARK] + LEAVES: crown.materials.append(m)
    # Unir, origen al pie del tronco.
    bpy.ops.object.select_all(action='DESELECT'); src.select_set(True); co.select_set(True)
    bpy.context.view_layer.objects.active = src; bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.data.transform(mathutils.Matrix.Translation(-mathutils.Vector((base.x, base.y, zmin))))
    for p in o.data.polygons: p.use_smooth = False
    o.name = o.data.name = name + "_Lite"
    o.data.calc_loop_triangles(); tris = len(o.data.loop_triangles)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
    o.location = (0, 0, 0)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + "_Lite.fbx"), use_selection=True, object_types={'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             mesh_smooth_type='FACE', bake_space_transform=True)
    dims = o.dimensions
    print("LITE %s: tronco %d -> %d, copa %d racimos, total %d tris, alto %.2f m, pie r %.2f" % (name, t0, bark_tris, k, tris, dims.z, footr))
    o.location = (x, 0, 0); x += 10 if "Twisted" in name else 7

if PNG:
    bpy.ops.mesh.primitive_plane_add(size=200)
    g = bpy.context.object; gm = mat("tierra", (0.25, 0.4, 0.12, 1)); g.data.materials.append(gm)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.location = (19, -34, 8); dd = mathutils.Vector((19, 0, 6)) - cam.location
    cam.rotation_euler = dd.to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 30
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN')); sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-30)); sun.data.energy = 3
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.6, 0.7, 0.85, 1)
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 16
    sc.render.resolution_x, sc.render.resolution_y = 1400, 700
    sc.view_settings.view_transform = "Standard"; sc.render.filepath = PNG
    bpy.ops.render.render(write_still=True); print("RENDER_OK")
