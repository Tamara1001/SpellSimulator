"""Lamina de manos (actual arriba, propuesta abajo): palma, dorso, puno y agarrando la pluma. Cycles por CPU.
  blender -b -P Tools/Blender/Avatar/lamina_manos.py -- <raiz> <salida.png> [muestras] [px por celda] [jugador]
Con 'jugador': como la ve quien juega en PC (muneca y giro de Pluma.asset, manga larga), actual a la izquierda y propuesta a la derecha."""
import os
import sys

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mano_juego as mj  # noqa: E402

arg = sys.argv[sys.argv.index('--') + 1:]
RAIZ, SALIDA = arg[0], arg[1]
MUESTRAS, PX = int(arg[2]) if len(arg) > 2 else 24, int(arg[3]) if len(arg) > 3 else 420
VR = os.path.join(RAIZ, 'Assets/_Project/Resources/VR')
PLUMA = os.path.join(RAIZ, 'Assets/_Project/Art/Models/WHA/Escritura/SM_Pluma_Fina.fbx')
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene


def lin(c):
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)


def material(nombre, color, emis=None, rug=.75):
    m = bpy.data.materials.new(nombre)
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*lin(color), 1)
    b.inputs['Roughness'].default_value = rug
    if emis:
        b.inputs['Emission Color'].default_value = (*lin(emis), 1)
        b.inputs['Emission Strength'].default_value = 1
    return m


PIEL = material('piel', (222 / 255, 170 / 255, 128 / 255), (.16, .06, .05), .62)
MANGA = material('manga', (.843, .765, .62), None, .9)
NEGRO = material('texto', (.12, .1, .14))
TINTA = bpy.data.materials.new('tinta')     # contorno: casco agrandado que solo se ve por dentro
nt = TINTA.node_tree
nt.nodes.clear()
g, mix = nt.nodes.new('ShaderNodeNewGeometry'), nt.nodes.new('ShaderNodeMixShader')
tr, em, sal = nt.nodes.new('ShaderNodeBsdfTransparent'), nt.nodes.new('ShaderNodeEmission'), nt.nodes.new('ShaderNodeOutputMaterial')
em.inputs['Color'].default_value = (*lin((.15, .11, .2)), 1)
nt.links.new(g.outputs['Backfacing'], mix.inputs[0])
nt.links.new(tr.outputs[0], mix.inputs[1])
nt.links.new(em.outputs[0], mix.inputs[2])
nt.links.new(mix.outputs[0], sal.inputs[0])
colores = {}


def objeto(V, F, M, mat, suave=True, contorno=.0009, colores_cara=None):
    me = bpy.data.meshes.new('p')
    me.from_pydata([M @ v for v in V], [], F)
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    if colores_cara:
        for p, c in zip(me.polygons, colores_cara):
            k = tuple(round(x, 2) for x in c[:3])
            if k not in colores:
                m = colores[k] = bpy.data.materials.new('c')
                m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*c[:3], 1)
                m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .6
            if me.materials.find(colores[k].name) < 0:
                me.materials.append(colores[k])
            p.material_index = me.materials.find(colores[k].name)
    else:
        me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = suave
    o = bpy.data.objects.new('p', me)
    sc.collection.objects.link(o)
    if contorno:
        h = me.copy()
        for v, n in zip(h.vertices, [x.vector.copy() for x in me.vertex_normals]):
            v.co += n * contorno
        h.materials.clear()
        h.materials.append(TINTA)
        for p in h.polygons:
            p.material_index = 0
        c = bpy.data.objects.new('t', h)
        c.visible_shadow = c.visible_diffuse = c.visible_glossy = False
        sc.collection.objects.link(c)


def texto(s, x, z, tam=.011, izq=False):
    c = bpy.data.curves.new('t', 'FONT')
    c.body, c.size, c.align_x = s, tam, 'LEFT' if izq else 'CENTER'
    c.materials.append(NEGRO)
    o = bpy.data.objects.new('t', c)
    o.location, o.rotation_euler = (x, -1.4, z), (1.5708, 0, 0)
    sc.collection.objects.link(o)


CW, CH = .235, .295
JUGADOR = len(arg) > 4 and arg[4] == 'jugador'
ABIERTA, PUNO = (0,) * 5, (1,) * 5
CASOS = [('Palma', ABIERTA, 0, 0), ('Dorso', ABIERTA, 180, 0), ('Puño', PUNO, 40, 12), ('Con la pluma', mj.PLUMA['cierre'], 65, 18),
         ('Con la pluma, por el dorso', mj.PLUMA['cierre'], 200, 25)]
MODELOS = (('Actual', 'FPS_Arms_VR.fbx'), ('Propuesta', 'FPS_Arms_VR_Cartoon.fbx'))
for fila, (nombre, fbx) in enumerate(MODELOS):
    md = mj.Modelo(os.path.join(VR, fbx))
    md.arm.hide_render = md.mesh.hide_render = True
    w, R = md.palma('R')
    if JUGADOR:
        # de la palma (ejes de Unity) al marco de la cabeza: pcWristPosition / pcWristEuler de Pluma.asset
        G = mj.euler_unity(20.438255, 341.37213, 142.52034) @ R.transposed()
        o = Vector((.13, -.15, .4))
        ej = [mj.de_unity(o + G @ (mj.a_unity(v) - w)) for v in ((0, 0, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1))]
        M = Matrix.Translation((fila * 5, 0, 0)) @ Matrix([[ej[c + 1][k] - ej[0][k] for c in range(3)] + [ej[0][k]] for k in range(3)] + [[0, 0, 0, 1]])
        mano, manga = md.mano('R', mj.PLUMA['cierre'], .2)
        objeto(*mano, M, PIEL)
        objeto(*manga, M, MANGA)
        for V, F, C in mj.pluma(PLUMA, w, R):
            objeto(V, F, M, None, False, .0006, C)
        continue
    for col, (etq, cierre, giro, alza) in enumerate(CASOS):
        # marco de la palma llevado a la lamina: nudillos arriba, palma hacia la camara (-Y)
        f, n = mj.de_unity(R.col[2]), mj.de_unity(R.col[1])
        base = Matrix((f.cross(n), n, f)).to_4x4()        # a (derecha, palma, arriba)
        base = Matrix.Rotation(3.14159265, 4, 'Z') @ base  # palma a -Y
        M = (Matrix.Translation((col * CW, -.5 * fila, -fila * CH - .06)) @ Matrix.Rotation(-alza * .0174533, 4, 'X')
             @ Matrix.Rotation(giro * .0174533, 4, 'Z') @ base @ Matrix.Translation(-mj.de_unity(w)))
        mano, manga = md.mano('R', cierre)
        objeto(*mano, M, PIEL)
        objeto(*manga, M, MANGA)
        if 'pluma' in etq:
            for V, F, C in mj.pluma(PLUMA, w, R):
                objeto(V, F, M, None, False, .0006, C)
        if fila == 0:
            texto(etq, col * CW, CH * .5 + .004)
    texto(f'{nombre} ({md.tris} triángulos el par)', -CW * .47, -fila * CH - CH * .5 + .012, izq=True)

n = len(CASOS)
cam = bpy.data.cameras.new('c')
cam.clip_end, cam.clip_start = 10, .02
if not JUGADOR:
    cam.type, cam.ortho_scale = 'ORTHO', CW * n
co = bpy.data.objects.new('c', cam)
sc.collection.objects.link(co)
co.location, co.rotation_euler, sc.camera = (CW * (n - 1) / 2, -2, -CH * .5 + .012), (1.5708, 0, 0), co
sol = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN'))
sol.data.energy, sol.data.angle, sol.rotation_euler = 3.0, .03, (.75, -.35, .2)
sc.collection.objects.link(sol)
sc.world = bpy.data.worlds.new('w')
sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.70, .72, .80, 1)
sc.world.node_tree.nodes['Background'].inputs[1].default_value = .62
sc.render.engine, sc.cycles.device, sc.cycles.samples = 'CYCLES', 'CPU', MUESTRAS
sc.cycles.use_denoising, sc.cycles.max_bounces, sc.cycles.transparent_max_bounces = True, 2, 8
sc.render.threads_mode, sc.render.threads = 'FIXED', 3
sc.render.resolution_x, sc.render.resolution_y = PX * n, int(PX * (CH * 2 + .03) / CW)
sc.view_settings.view_transform = 'Standard'
if not JUGADOR:
    sc.render.filepath = SALIDA
    bpy.ops.render.render(write_still=True)
else:
    import numpy as np
    cam.sensor_fit, cam.angle = 'VERTICAL', 1.0472      # 60 grados de alto, como la camara de PC
    lado = int(PX * 3.4)                                # solo se dibuja el rincon donde esta la mano
    sc.render.resolution_x = sc.render.resolution_y = lado
    sc.render.use_border = sc.render.use_crop_to_border = True
    sc.render.border_min_x, sc.render.border_max_x, sc.render.border_min_y, sc.render.border_max_y = .42, 1, 0, .42
    mitades = []
    for i in range(2):
        co.location, co.rotation_euler = (i * 5, 0, 0), (1.5708, 0, 0)
        # en ejes de Unity +Z es adelante: en Blender, -Y
        co.rotation_euler = (1.5708, 0, 3.14159265) if mj.de_unity((0, 0, 1)).y < 0 else co.rotation_euler
        sc.render.filepath = SALIDA[:-4] + f'_{i}.png'
        bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(sc.render.filepath)
        mitades.append(np.array(im.pixels[:]).reshape(im.size[1], im.size[0], 4))
        os.remove(sc.render.filepath)
    juntas = np.concatenate(mitades, 1).astype(np.float32)
    im = bpy.data.images.new('j', juntas.shape[1], juntas.shape[0])
    im.pixels.foreach_set(juntas.ravel())
    im.filepath_raw, im.file_format = SALIDA, 'PNG'
    im.save()
