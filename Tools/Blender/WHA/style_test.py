# Lamina de estilo A0 (Docs/ARTE_REWORK_PLAN.md): un rincon de taller renderizado en variantes para elegir el look.
# Uso: blender.exe -b -P Tools/Blender/WHA/style_test.py -- <raiz_del_repo> [salida_png]
# Variantes (misma camara, misma escena):
#   v0_actual     colores planos + bandas cel (como se ve hoy el juego)
#   v1_texturas   + texturas de detalle proyectadas (triplanar) + AO + bisel
#   v2_tinta      + contorno de tinta (casco invertido) en props
#   v3_taller     + luz de taller (ventana calida, vela, sombras violetas)
import bpy, bmesh, math, os, sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = argv[0] if argv else os.getcwd()
OUT = argv[1] if len(argv) > 1 else os.path.join(ROOT, "Docs", "Referencias", "WHA", "render", "estilo")
TEX = os.path.join(ROOT, "Assets", "_Project", "Art", "Textures", "Detail")
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def hexc(h, a=1.0):
    c = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(x ** 2.2 for x in c) + (a,)          # sRGB -> lineal


# ---------------------------------------------------------------- materiales toon
VARIANT = {"detail": 0.0, "ao": 0.0, "warm": 0.0}
MATS = []                                               # (material, nodos que cambian por variante)
IMAGES = {}


def img(name):
    if name not in IMAGES:
        IMAGES[name] = bpy.data.images.load(os.path.join(TEX, f"tex_detail_{name}.png"))
        IMAGES[name].colorspace_settings.name = "Non-Color"
    return IMAGES[name]


def sock(sockets, name, kind=None):
    for s in sockets:
        if s.name == name and (kind is None or s.type == kind):
            return s
    raise KeyError(name)


def mix(nt, blend, a=None, b=None, fac=1.0):
    m = nt.nodes.new("ShaderNodeMix"); m.data_type = 'RGBA'; m.blend_type = blend
    m.inputs[0].default_value = fac
    if a is not None:
        nt.links.new(a, sock(m.inputs, "A", 'RGBA')) if not isinstance(a, tuple) else None
        if isinstance(a, tuple): sock(m.inputs, "A", 'RGBA').default_value = a
    if b is not None:
        if isinstance(b, tuple): sock(m.inputs, "B", 'RGBA').default_value = b
        else: nt.links.new(b, sock(m.inputs, "B", 'RGBA'))
    return m, sock(m.outputs, "Result", 'RGBA')


def toon(name, color, detail=None, scale=1.0, strength=1.0, emit=0.0):
    """Base * detalle * AO -> difuso -> ShaderToRGB -> 3 bandas con sombra violeta."""
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    base = hexc(color)
    # detalle triplanar en espacio de mundo
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1 / scale,) * 3
    nt.links.new(geo.outputs["Position"], mp.inputs["Vector"])
    det_mix = None
    col = None
    if detail:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = img(detail); t.projection = 'BOX'; t.projection_blend = 0.3
        nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
        det_mix, col = mix(nt, 'MULTIPLY', base, t.outputs["Color"], 0.0)
        det_mix.inputs[0].default_value = 0.0
    else:
        rgb = nt.nodes.new("ShaderNodeRGB"); rgb.outputs[0].default_value = base; col = rgb.outputs[0]
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value = 0.35
    ao_mix, col2 = mix(nt, 'MULTIPLY', col, ao.outputs["AO"], 0.0)
    nt.links.new(col, ao.inputs["Color"])
    diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
    s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    nt.links.new(diff.outputs["BSDF"], s2r.inputs["Shader"])
    ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.interpolation = 'CONSTANT'
    e = ramp.color_ramp.elements
    e[0].position = 0.0; e[0].color = (0.0, 0.0, 0.0, 1)
    e[1].position = 0.30; e[1].color = (1, 1, 1, 1)
    mid = e.new(0.08); mid.color = (0.5, 0.5, 0.5, 1)
    nt.links.new(s2r.outputs["Color"], ramp.inputs["Fac"])
    # sombra = base * tinte violeta ; luz = base (+ color de la luz en v3)
    shadow_m, shadow = mix(nt, 'MULTIPLY', col2, hexc("9C94B8"), 1.0)
    warm_m, lit = mix(nt, 'MULTIPLY', col2, s2r.outputs["Color"], 0.0)
    band_m, final = mix(nt, 'MIX', shadow, lit, 1.0)
    nt.links.new(ramp.outputs["Color"], band_m.inputs[0])
    em = nt.nodes.new("ShaderNodeEmission"); nt.links.new(final, em.inputs["Color"])
    if emit > 0:
        add = nt.nodes.new("ShaderNodeEmission"); add.inputs["Color"].default_value = base; add.inputs["Strength"].default_value = emit
        sh = nt.nodes.new("ShaderNodeAddShader"); nt.links.new(em.outputs[0], sh.inputs[0]); nt.links.new(add.outputs[0], sh.inputs[1])
        nt.links.new(sh.outputs[0], out.inputs["Surface"])
    else:
        nt.links.new(em.outputs[0], out.inputs["Surface"])
    MATS.append((m, det_mix, ao_mix, warm_m, shadow_m, strength))
    return m


def apply_variant():
    for m, det, ao, warm, shadow, strength in MATS:
        if det: det.inputs[0].default_value = VARIANT["detail"] * strength
        ao.inputs[0].default_value = VARIANT["ao"]
        warm.inputs[0].default_value = VARIANT["warm"] * 0.55
        sock(shadow.inputs, "B", 'RGBA').default_value = hexc("8A7FB0") if VARIANT["warm"] else hexc("9C94B8")


INK = bpy.data.materials.new("Ink"); INK.use_nodes = True
INK.use_backface_culling = True
_n = INK.node_tree.nodes; _n.clear()
_e = _n.new("ShaderNodeEmission"); _e.inputs["Color"].default_value = hexc("1E2433")
_o = _n.new("ShaderNodeOutputMaterial"); INK.node_tree.links.new(_e.outputs[0], _o.inputs["Surface"])

M = {
    "wood": toon("Wood", "8F6138", "wood", 0.6),
    "wood_dark": toon("WoodDark", "5C3B24", "wood", 0.6),
    "wood_light": toon("WoodLight", "AD804D", "wood", 0.5),
    "raw": toon("RawWood", "D8B98A", "rawwood", 0.4),
    "floor": toon("Floor", "9C7A55", "planks", 2.4),
    "plaster": toon("Plaster", "F2E6C4", "plaster", 2.0),
    "stone": toon("Stone", "A89C88", "stone", 1.6),
    "iron": toon("Iron", "4A4744", "metal", 0.4),
    "brass": toon("Brass", "DBA83F", "metal", 0.3, 0.6),
    "glass": toon("Glass", "9EDBF2", None),
    "ink": toon("InkLiquid", "1E2433", None),
    "paper": toon("Paper", "FBF7EE", "paper", 0.3),
    "cover": toon("Cover", "3D66B3", "cloth", 0.25),
    "rug": toon("Rug", "B83D47", "cloth", 0.6),
    "rug_b": toon("RugBorder", "DBA83F", "cloth", 0.6),
    "candle": toon("Candle", "F5EBD3", None),
    "flame": toon("Flame", "E07A3C", None, emit=6.0),
    "window": toon("Window", "F5EBD3", None, emit=2.5),
}

PROPS = []                                              # reciben contorno


# ---------------------------------------------------------------- geometria
def box(name, size, loc, m, rot=(0, 0, 0), prop=True, bevel=0.006):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.active_object; o.name = name; o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    o.data.materials.append(m)
    if bevel:
        b = o.modifiers.new("Bevel", 'BEVEL'); b.width = bevel; b.segments = 1; b.harden_normals = True
    if prop: PROPS.append(o)
    return o


def cyl(name, r, h, loc, m, v=10, rot=(0, 0, 0), r2=None, prop=True):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=v, radius=r, depth=h, location=loc, rotation=rot)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=v, radius1=r, radius2=r2, depth=h, location=loc, rotation=rot)
    o = bpy.context.active_object; o.name = name; o.data.materials.append(m)
    if prop: PROPS.append(o)
    return o


# sala: piso, pared con zocalo de piedra y revoque, viga, ventana
box("Floor", (6, 6, 0.1), (0, 0, -0.05), M["floor"], prop=False, bevel=0)
box("WallBase", (6, 0.3, 0.8), (0, 1.6, 0.4), M["stone"], prop=False, bevel=0.02)
box("Wall", (6, 0.2, 2.6), (0, 1.65, 2.1), M["plaster"], prop=False, bevel=0)
box("WallL", (0.2, 6, 3.4), (-2.2, 0, 1.7), M["plaster"], prop=False, bevel=0)
box("BaseL", (0.3, 6, 0.8), (-2.15, 0, 0.4), M["stone"], prop=False, bevel=0.02)
box("Beam", (6, 0.25, 0.22), (0, 1.45, 3.0), M["wood_dark"], bevel=0.01)
box("Post", (0.22, 0.22, 3.0), (-1.95, 1.4, 1.5), M["wood_dark"], bevel=0.01)
for fx, fz, sx_, sz_ in ((0.9, 2.45, 1.1, 0.1), (0.9, 1.35, 1.1, 0.1), (0.4, 1.9, 0.1, 1.2), (1.4, 1.9, 0.1, 1.2)):
    box("WinFrame", (sx_, 0.14, sz_), (fx, 1.5, fz), M["wood_dark"], bevel=0.01)
box("WinGlass", (0.9, 0.05, 1.0), (0.9, 1.5, 1.9), M["window"], prop=False, bevel=0)
box("WinBarV", (0.05, 0.13, 1.0), (0.9, 1.49, 1.9), M["wood_dark"], bevel=0)
box("WinBarH", (0.9, 0.13, 0.05), (0.9, 1.49, 1.9), M["wood_dark"], bevel=0)
box("Sill", (1.3, 0.25, 0.06), (0.9, 1.42, 1.28), M["wood"], bevel=0.008)
# alfombra
box("Rug", (2.4, 1.6, 0.012), (0.2, -0.1, 0.006), M["rug"], prop=False, bevel=0)
box("RugB", (2.55, 1.75, 0.008), (0.2, -0.1, 0.004), M["rug_b"], prop=False, bevel=0)

# mesa de trabajo (piezas separables: tablas, patas, faldon, travesano)
TOP_Z = 0.78
for i, dx in enumerate((-0.42, -0.14, 0.14, 0.42)):
    box(f"Table_Top_{i}", (0.27, 0.8, 0.05), (dx, 0.6, TOP_Z), M["wood_light"], bevel=0.008)
for sx in (-0.5, 0.5):
    for sy in (0.28, 0.92):
        box("Table_Leg", (0.07, 0.07, TOP_Z - 0.03), (sx, sy, (TOP_Z - 0.03) / 2), M["wood"], bevel=0.006)
    box("Table_Rail", (0.05, 0.6, 0.1), (sx, 0.6, TOP_Z - 0.08), M["wood"])
for ry in (0.28, 0.92):                               # faldon delantero y trasero, pegado bajo las tablas
    box("Table_Apron", (1.0, 0.04, 0.1), (0, ry, TOP_Z - 0.08), M["wood"])
box("Table_Drawer", (0.4, 0.04, 0.1), (0.15, 0.2, TOP_Z - 0.08), M["wood_dark"])
cyl("Table_Knob", 0.015, 0.03, (0.15, 0.175, TOP_Z - 0.08), M["brass"], 8, rot=(math.pi / 2, 0, 0))

# objetos sobre la mesa: libro, tintero, pluma, vela
box("Book_Cover", (0.32, 0.24, 0.045), (-0.25, 0.55, TOP_Z + 0.048), M["cover"], rot=(0, 0, 0.25))
box("Book_Pages", (0.30, 0.22, 0.035), (-0.245, 0.55, TOP_Z + 0.048), M["paper"], rot=(0, 0, 0.25), bevel=0)
box("Sheet", (0.21, 0.29, 0.004), (0.12, 0.5, TOP_Z + 0.028), M["paper"], rot=(0, 0, -0.12), prop=False, bevel=0)
cyl("Ink_Glass", 0.045, 0.07, (0.36, 0.7, TOP_Z + 0.06), M["glass"], 8)
cyl("Ink_Liquid", 0.04, 0.05, (0.36, 0.7, TOP_Z + 0.055), M["ink"], 8, prop=False)
cyl("Ink_Neck", 0.025, 0.02, (0.36, 0.7, TOP_Z + 0.105), M["brass"], 8)
from mathutils import Euler
pen_rot = (0, math.radians(84), math.radians(25))
pen_dir = Vector((0, 0, 1)); pen_dir.rotate(Euler(pen_rot))
pen0 = Vector((0.12, 0.6, TOP_Z + 0.012))          # extremo trasero del mango
def along(t): return tuple(pen0 + pen_dir * t)
cyl("Pen_Handle", 0.009, 0.16, along(0.08), M["wood_dark"], 8, rot=pen_rot, r2=0.006)
cyl("Pen_Ferrule", 0.0085, 0.03, along(0.175), M["brass"], 8, rot=pen_rot, r2=0.0065)
cyl("Pen_Nib", 0.0065, 0.035, along(0.2075), M["iron"], 6, rot=pen_rot, r2=0.0005)
cyl("Candle", 0.025, 0.12, (-0.43, 0.85, TOP_Z + 0.085), M["candle"], 10)
cyl("Candle_Dish", 0.05, 0.012, (-0.43, 0.85, TOP_Z + 0.03), M["brass"], 12)
cyl("Flame", 0.012, 0.04, (-0.43, 0.85, TOP_Z + 0.165), M["flame"], 8, r2=0.0, prop=False)

# silla (respaldo de travesanos)
CX, CY, SZ = 0.0, -0.05, 0.45
box("Chair_Seat", (0.42, 0.4, 0.04), (CX, CY, SZ), M["wood"])
for sx in (-0.18, 0.18):
    for sy in (-0.17, 0.17):
        h = SZ if sy < 0 else 0.95
        box("Chair_Leg", (0.04, 0.04, h), (CX + sx, CY + sy * -1, h / 2), M["wood"])
for z in (0.62, 0.75, 0.88):
    box("Chair_Slat", (0.36, 0.025, 0.05), (CX, CY - 0.17, z), M["wood_light"])
bpy.context.view_layer.objects.active = None

# barril (duelas + aros)
bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=0.28, depth=0.8, location=(-1.4, 0.9, 0.4))
bar = bpy.context.active_object; bar.name = "Barrel"
bm = bmesh.new(); bm.from_mesh(bar.data)
bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) > 0.1], cuts=3)
for v in bm.verts:
    v.co.x *= 1 + 0.16 * (1 - (v.co.z / 0.4) ** 2); v.co.y *= 1 + 0.16 * (1 - (v.co.z / 0.4) ** 2)
bm.to_mesh(bar.data); bm.free(); bar.data.materials.append(M["wood"]); PROPS.append(bar)
for z in (0.12, 0.68):
    cyl("Barrel_Ring", 0.3, 0.04, (-1.4, 0.9, z), M["iron"], 14)

# taburete roto: patas sueltas y asiento partido con la cara interna de madera cruda
def chunk(name, size, loc, rot, raw_axis):
    o = box(name, size, loc, M["wood"], rot=rot)
    o.data.materials.append(M["raw"])
    for p in o.data.polygons:
        if p.normal.x * raw_axis > 0.9: p.material_index = 1
    return o
chunk("Stool_Chunk_A", (0.16, 0.32, 0.04), (1.25, -0.55, 0.02), (0, 0, 0.5), 1)
chunk("Stool_Chunk_B", (0.15, 0.30, 0.04), (1.55, -0.38, 0.06), (0.35, 0.1, math.pi - 0.5), -1)
box("Stool_Leg_A", (0.04, 0.04, 0.42), (1.05, -0.2, 0.02), M["wood"], rot=(math.pi / 2, 0, 0.9))
box("Stool_Leg_B", (0.04, 0.04, 0.42), (1.6, -0.75, 0.02), M["wood"], rot=(math.pi / 2, 0, -0.4))
box("Stool_Leg_C", (0.04, 0.04, 0.42), (1.35, -0.85, 0.15), M["wood"], rot=(1.1, 0.2, 0.2))

# contorno de tinta: casco invertido por solidify en los props
for o in PROPS:
    o.data.materials.append(INK)
    s = o.modifiers.new("Ink", 'SOLIDIFY')
    s.thickness = -0.006; s.offset = 1.0; s.use_flip_normals = True; s.use_rim = False
    s.material_offset = len(o.data.materials) - 1
    s.show_render = False

# ---------------------------------------------------------------- luz, mundo, camara
for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
    try:
        scene.render.engine = eng; break
    except Exception:
        pass
scene.render.resolution_x, scene.render.resolution_y = 1280, 800
try: scene.eevee.taa_render_samples = 32
except Exception: pass
scene.view_settings.view_transform = 'Standard'
world = bpy.data.worlds.new("W"); scene.world = world; world.use_nodes = True
bg = world.node_tree.nodes["Background"]

sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN')); scene.collection.objects.link(sun)
sun.rotation_euler = (math.radians(50), 0, math.radians(-35)); sun.data.angle = math.radians(3)
win = bpy.data.objects.new("WinLight", bpy.data.lights.new("WinLight", 'SPOT')); scene.collection.objects.link(win)
win.data.spot_size = math.radians(75); win.data.spot_blend = 1.0; win.location = (0.9, 1.35, 1.9)
win.rotation_euler = (Vector((0.4, -0.5, 0.0)) - win.location).to_track_quat('-Z', 'Y').to_euler()
cand = bpy.data.objects.new("CandleLight", bpy.data.lights.new("CandleLight", 'POINT')); scene.collection.objects.link(cand)
cand.location = (-0.43, 0.82, TOP_Z + 0.2); cand.data.shadow_soft_size = 0.02
cand.data.use_custom_distance = True; cand.data.cutoff_distance = 0.9   # que no pinte un disco en la pared


def lighting(warm):
    if warm:
        bg.inputs[0].default_value = hexc("A496B4"); bg.inputs[1].default_value = 0.7
        sun.data.color = hexc("FFCC85")[:3]; sun.data.energy = 3.8
        win.data.color = hexc("FFC27A")[:3]; win.data.energy = 0   # el foco recortado por las bandas deja un disco duro: en Unity sera un haz falso
        cand.data.color = hexc("FF9A4A")[:3]; cand.data.energy = 5
    else:
        bg.inputs[0].default_value = (0.75, 0.78, 0.85, 1); bg.inputs[1].default_value = 0.7
        sun.data.color = (1, 1, 1); sun.data.energy = 3.0
        win.data.energy = 0; cand.data.energy = 0


cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam); scene.camera = cam


def aim(loc, target, lens):
    cam.location = Vector(loc); cam.data.lens = lens
    cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()


SHOTS = {
    "rincon": ((1.9, -2.3, 1.6), (-0.15, 0.55, 0.75), 30),      # vista de jugador parado
    "mano": ((0.55, 0.15, 1.15), (0.25, 0.62, 0.8), 38),         # lo que se ve de cerca en VR (pluma, tintero)
    "roto": ((2.2, -1.3, 0.9), (1.35, -0.55, 0.05), 40),         # taburete roto: piezas y cara interna
}

VARIANTS = [
    ("v0_actual", dict(detail=0, ao=0, warm=0), False, False, False),
    ("v1_texturas", dict(detail=1, ao=1, warm=0), True, False, False),
    ("v2_tinta", dict(detail=1, ao=1, warm=0), True, True, False),
    ("v3_taller", dict(detail=1, ao=1, warm=1), True, True, True),
]

for vname, vals, bevel, ink, warm in VARIANTS:
    VARIANT.update(vals); apply_variant(); lighting(warm)
    for o in bpy.data.objects:
        for md in o.modifiers:
            if md.type == 'BEVEL': md.show_render = bevel
            if md.name == "Ink": md.show_render = ink
    for sname, (loc, tgt, lens) in SHOTS.items():
        aim(loc, tgt, lens)
        scene.render.filepath = os.path.join(OUT, f"{sname}_{vname}.png")
        bpy.ops.render.render(write_still=True)
        print("render", sname, vname)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "Tools", "Blender", "WHA", "style_test.blend"))
