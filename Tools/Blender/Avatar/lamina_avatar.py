"""Laminas del avatar con Cycles por CPU, con los colores leidos del C# del juego.

  blender -b -P Tools/Blender/Avatar/lamina_avatar.py -- <raiz> <salida.png> cuerpo [muestras] [px]
      arriba GenericAvatar.fbx (un material por color), abajo AvatarLiviano.fbx (paleta); dice cuanto difieren las dos imagenes
  blender -b -P Tools/Blender/Avatar/lamina_avatar.py -- <raiz> <salida.png> pelos <carpeta con los FBX de antes> [muestras] [px]
      pelos 7 y 9, antes y ahora, sin sombrero y con sombrero
"""
import math
import os
import re
import sys

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

arg = sys.argv[sys.argv.index('--') + 1:]
RAIZ, SALIDA, MODO = arg[:3]
resto = arg[3:]
ANTES = resto.pop(0) if MODO == 'pelos' else None
MUESTRAS, PX = int(resto[0]) if resto else 8, int(resto[1]) if len(resto) > 1 else 260
AV = os.path.join(RAIZ, 'Assets/_Project/Art/Avatars')
LIVIANO = os.path.join(RAIZ, 'Assets/_Project/Resources/Avatar/AvatarLiviano.fbx')
JUG = os.path.join(RAIZ, 'Assets/_Project/Scripts/Player')

cp = open(os.path.join(JUG, 'AvatarPalette.cs'), encoding='utf8').read()
PALETA = {n: [tuple(int(x) / 255 for x in c) for c in re.findall(r'new\((\d+), (\d+), (\d+), 255\)', re.search(n + r' =\s*\{(.*?)\};', cp, re.S)[1])]
          for n in ('HairColors', 'TunicColors', 'CapeColors', 'SkinColors')}
CUFF = float(re.search(r'CuffTone = ([\d.]+)f', cp)[1])
FORRO = float(re.search(r'LiningTone = ([\d.]+)f', cp)[1])
CASILLAS = [(m, o, {'1': 1, 'CuffTone': CUFF, 'LiningTone': FORRO}[t.rstrip('f')], (float(r), float(g), float(b)))
            for m, o, t, r, g, b in re.findall(r'new\("(\w+)", Source\.(\w+), (\w+), ([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)', cp)]


def color(opcion, tono, fabrica, ropa):
    tunica, capa, piel = ropa
    if opcion == 'Skin':
        return PALETA['SkinColors'][piel]
    if opcion == 'Tunic' and tunica:
        return tuple(x * tono for x in PALETA['TunicColors'][tunica])
    if opcion == 'Cape' and capa:
        return tuple(x * tono for x in PALETA['CapeColors'][capa])
    return fabrica


bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
lin = lambda c: tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)  # noqa: E731


def material(nombre, c, rug=.86, metal=0.):
    m = bpy.data.materials.new(nombre)
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value, b.inputs['Roughness'].default_value, b.inputs['Metallic'].default_value = (*lin(c), 1), rug, metal
    return m


def con_textura(nombre, imagen, alfa=False):
    m = material(nombre, (1, 1, 1))
    nt, b = m.node_tree, m.node_tree.nodes['Principled BSDF']
    t = nt.nodes.new('ShaderNodeTexImage')
    t.image, t.interpolation = imagen, 'Linear' if alfa else 'Closest'
    nt.links.new(t.outputs[0], b.inputs['Base Color'])
    if alfa:
        nt.links.new(t.outputs[1], b.inputs['Alpha'])
    return m


def importar(ruta):
    ya = set(bpy.data.objects)
    bpy.ops.wm.fbx_import(filepath=ruta)
    bpy.context.view_layer.update()
    return [o for o in bpy.data.objects if o not in ya]


def cuerpo(ruta, ropa, cara, pelo, color_pelo, lugar, pose=(), solo=None):
    """Monta un cuerpo con su aspecto. ropa: (tunica, capa, piel). pose: (hueso, eje del mundo, grados). Devuelve cuantas mallas y materiales usa."""
    objs = importar(ruta)
    arm = next(o for o in objs if o.type == 'ARMATURE')
    ranuras = 0
    mallas = [o for o in objs if o.type == 'MESH']
    for o in mallas:
        parte = o.name.split(' · ')[0].split('.')[0]
        usados = {p.material_index for p in o.data.polygons}
        ranuras += len(usados)
        for i, s in enumerate(o.material_slots):
            n = s.material.name.split('.')[0]
            if n == 'Avatar_Face':
                png = os.path.join(AV, f'Face{cara}.png' if cara else 'Avatar_Face.png')
                s.material = con_textura('cara', bpy.data.images.load(png, check_existing=True), True)
            elif n == 'Avatar_Paleta':
                im = bpy.data.images.new('paleta', 16, 1)
                px = np.zeros((16, 4), np.float32)
                px[:, 3] = 1
                for k, (_, op, tono, fab) in enumerate(CASILLAS):
                    px[k, :3] = color(op, tono, fab, ropa)
                im.pixels.foreach_set(px.ravel())
                im.pack()
                s.material = con_textura('paleta', im)
            else:       # las reglas por ranura de AvatarAppearance
                filas = [c for c in CASILLAS if c[0] == n]
                fila = filas[-1 if parte == 'Hat' else 0]       # la cinta del sombrero no cambia con la tunica
                brillo = (.572, .246) if n == 'Masculine_Trim' else (.86, 0)
                s.material = material(n, color(*fila[1:], ropa), *brillo)
        if solo and not parte.startswith(solo):
            o.hide_render = True
    monte = next(o for o in objs if o.name.startswith('HairMount'))
    if pelo:
        for h in importar(pelo):
            if h.type == 'MESH':
                h.data.materials.clear()
                h.data.materials.append(material('pelo', PALETA['HairColors'][color_pelo]))
                h.parent, h.matrix_parent_inverse, h.matrix_basis = monte, Matrix(), Matrix()
                mallas.append(h)
                ranuras += 1
    for hueso, eje, grados in pose:
        b = arm.pose.bones[hueso]
        r = (arm.matrix_world @ b.matrix).to_3x3()
        giro = Matrix.Rotation(math.radians(grados), 3, eje)
        b.matrix = Matrix.Translation(b.matrix.translation) @ (arm.matrix_world.to_3x3().inverted() @ giro @ r).to_4x4()
        bpy.context.view_layer.update()
    arm.matrix_world = lugar @ arm.matrix_world
    bpy.context.view_layer.update()
    return len(mallas), ranuras


def texto(s, x, z, tam, centro=True):
    c = bpy.data.curves.new('t', 'FONT')
    c.body, c.size, c.align_x = s, tam, 'CENTER' if centro else 'LEFT'
    c.materials.append(NEGRO)
    o = bpy.data.objects.new('t', c)
    o.location, o.rotation_euler = (x, -3, z), (math.pi / 2, 0, 0)
    sc.collection.objects.link(o)


def girar(x, y, grados):
    return Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(grados), 4, 'Z')


NEGRO = material('texto', (.12, .1, .14))
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
cam.data.type, cam.rotation_euler = 'ORTHO', (math.pi / 2, 0, 0)
sc.collection.objects.link(cam)
sc.camera = cam
sol = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN'))
sol.data.energy, sol.data.angle, sol.rotation_euler = 3, .05, (.8, -.4, .3)
sc.collection.objects.link(sol)
sc.world = bpy.data.worlds.new('w')
sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.72, .74, .82, 1)
sc.world.node_tree.nodes['Background'].inputs[1].default_value = .62
sc.render.engine, sc.cycles.device, sc.cycles.samples = 'CYCLES', 'CPU', MUESTRAS
sc.cycles.use_denoising, sc.cycles.max_bounces, sc.cycles.transparent_max_bounces = True, 2, 8
sc.render.threads_mode, sc.render.threads = 'FIXED', 3
sc.view_settings.view_transform = 'Standard'


def rendir(centro, ancho, alto, columnas):
    """Imagen de una zona de la escena, como arreglo."""
    cam.location = (centro[0], centro[1] - 5, centro[2])
    cam.data.ortho_scale = max(ancho, alto)
    sc.render.resolution_x, sc.render.resolution_y = PX * columnas, round(PX * columnas * alto / ancho)
    sc.render.filepath = SALIDA[:-4] + '_tmp.png'
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(sc.render.filepath)
    a = np.array(im.pixels[:], np.float32).reshape(im.size[1], im.size[0], 4)
    bpy.data.images.remove(im)
    os.remove(sc.render.filepath)
    return a


def guardar(filas):
    a = np.concatenate(filas[::-1], 0)
    im = bpy.data.images.new('j', a.shape[1], a.shape[0])
    im.pixels.foreach_set(a.ravel())
    im.filepath_raw, im.file_format = SALIDA, 'PNG'
    im.save()


if MODO == 'cuerpo':
    # brazos abajo desde la T-pose, y una zancada con un brazo adelante
    BAJOS = [('UpperArm_L', 'Y', 72), ('UpperArm_R', 'Y', -72)]
    PASO = [('Pelvis', 'Z', -8), ('Chest', 'Z', 14), ('Head', 'Z', -10), ('Thigh_L', 'X', -32), ('Shin_L', 'X', 38), ('Thigh_R', 'X', 24), ('Shin_R', 'X', 22),
            ('UpperArm_L', 'Y', 66), ('UpperArm_L', 'X', 34), ('Forearm_L', 'X', -20), ('UpperArm_R', 'Z', 62), ('Forearm_R', 'Z', 24), ('Hand_R', 'X', -30)]
    A, C, D = ((0, 1, 2), 0, 1, 6), ((4, 3, 4), 5, 9, 3), ((9, 5, 0), 9, 7, 7)
    CASOS = [('De fábrica', A, 0, BAJOS), ('Por atrás', A, 180, BAJOS), ('Otra ropa, pelo 9', C, -30, BAJOS), ('Caminando', C, 40, PASO), ('Otra ropa, pelo 7', D, 25, BAJOS),
             ('Pose de reposo', D, 0, [])]
    CW, CH, filas = 1.15, 2.42, []
    ancho = CW * len(CASOS) + .5
    for f, (etq, ruta) in enumerate((('Antes', os.path.join(AV, 'GenericAvatar.fbx')), ('Ahora', LIVIANO))):
        x = 0
        for nombre, (ropa, cara, pelo, cp_), giro, pose in CASOS:
            x += .25 if nombre == 'Pose de reposo' else 0
            n, r = cuerpo(ruta, ropa, cara, os.path.join(AV, f'Pelo{pelo}.fbx'), cp_, girar(x, f * 20, giro), pose)
            x += CW
        texto(f'{etq}: {n} mallas y {r} materiales por jugador', -.5, 0, .1, False)
        t = bpy.context.scene.collection.objects[-1]
        t.location = (-.5, f * 20 - 3, -.17)
        filas.append(rendir((ancho / 2 - CW / 2, f * 20, CH / 2 - .22), ancho, CH, len(CASOS)))
    pie = int(filas[0].shape[0] * .11)              # sin la franja del texto
    d = np.abs(filas[0][pie:, :, :3] - filas[1][pie:, :, :3]).max(2)
    print(f'diferencia entre las dos imagenes (0 a 255): media {d.mean() * 255:.2f}, pixeles con mas de 25: {(d > 25 / 255).mean() * 100:.2f} %')
    guardar(filas)
else:
    DX, filas = .62, []
    VISTAS = [('frente', 0), ('costado', 90), ('atrás', 180), ('tres cuartos', 35)]
    for f, (num, cual, carpeta) in enumerate([(n, c, d) for n in (7, 9) for c, d in (('antes', ANTES), ('ahora', AV))]):
        for j, (sombrero, vista, g) in enumerate([(s, v, g) for s in (False, True) for v, g in VISTAS if not (s and v == 'atrás')]):
            partes = ('HeadShell', 'NeckShell', 'NewFace', 'Mantle') + (('Hat',) if sombrero else ())
            cuerpo(os.path.join(AV, 'GenericAvatar.fbx'), (0, 1, 2), 0, os.path.join(carpeta, f'Pelo{num}.fbx'), 2, girar(j * DX, f * 20, g), (), partes)
        texto(f'Pelo {num}, {cual}', -.29, 0, .045, False)
        sc.collection.objects[-1].location = (-.29, f * 20 - 3, 1.93)
        filas.append(rendir((DX * 3, f * 20, 1.655), DX * 7, .68, 7))
    guardar(filas)
