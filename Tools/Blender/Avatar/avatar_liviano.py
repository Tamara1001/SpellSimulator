"""Cuerpo del jugador en una sola malla: rehace Resources/Avatar/AvatarLiviano.fbx a partir de GenericAvatar.fbx.

  blender -b --addons io_scene_fbx -P Tools/Blender/Avatar/avatar_liviano.py -- <raiz del repo>

Une las 14 piezas (cada una rigida a un hueso) en una malla con pesos y deja aparte solo la cara, que usa su textura. Los colores pasan a
una paleta de 16 casillas: cada cara apunta con su UV a la casilla de su material; el orden es el de AvatarPalette.cs. Huesos, anclajes y
nombres son los del original (se comprueba al final).
"""
import os
import sys

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_crudo as crudo  # noqa: E402

RAIZ = sys.argv[sys.argv.index('--') + 1]
ORIGEN = os.path.join(RAIZ, 'Assets/_Project/Art/Avatars/GenericAvatar.fbx')
SALIDA = os.path.join(RAIZ, 'Assets/_Project/Resources/Avatar/AvatarLiviano.fbx')
CASILLAS = 16
# Mismo orden que AvatarPalette.Cells. La tela interior del sombrero (Hat + Tunic) no cambia con la tunica: casilla propia.
ORDEN = ['Masculine_Skin', 'Masculine_Tunic', 'Masculine_Cuff', 'Masculine_Cape', 'Masculine_Hat', 'Masculine_Lining',
         'Masculine_Leather', 'Masculine_Boots', 'Masculine_Trim', 'Hat/Masculine_Tunic']


def abrir(ruta):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=ruta)
    bpy.context.view_layer.update()
    return next(o for o in bpy.data.objects if o.type == 'ARMATURE')


def nodos(arm):
    """Posicion y giro de cada hueso y ancla (para comparar)."""
    d = {b.name: arm.matrix_world @ b.matrix_local for b in arm.data.bones}
    d.update({o.name: o.matrix_world.copy() for o in bpy.data.objects if o.type in ('EMPTY', 'MESH')})
    return d


arm = abrir(ORIGEN)
antes = nodos(arm)
piezas = [o for o in bpy.data.objects if o.type == 'MESH']
tris0 = sum(len(p.vertices) - 2 for o in piezas for p in o.data.polygons)
ranuras0 = sum(len(o.material_slots) for o in piezas)
# lado mayor de HandShell: PlayerAvatar.HandLength lo lee del ancla HandTip
LARGO_MANO = max(next(o for o in piezas if o.name.startswith('HandShell_R')).dimensions)
cara = next(o for o in piezas if o.material_slots[0].material.name == 'Avatar_Face')
paleta = bpy.data.materials.new('Avatar_Paleta')
cuerpo = [o for o in piezas if o is not cara]
for o in cuerpo:
    parte = o.name.split(' · ')[0]
    if o.data.shape_keys:                       # morph Grip: no lo usa ningun script
        o.shape_key_clear()
    hueso = o.parent_bone if o.parent_type == 'BONE' else None
    mw = o.matrix_world.copy()
    o.parent = None
    o.matrix_world = mw
    if hueso:
        o.vertex_groups.new(name=hueso).add(range(len(o.data.vertices)), 1, 'REPLACE')
    uv = o.data.uv_layers.new(name='UVMap')
    for p in o.data.polygons:
        n = o.material_slots[p.material_index].material.name
        i = ORDEN.index('Hat/' + n if parte == 'Hat' and n == 'Masculine_Tunic' else n)
        for l in p.loop_indices:
            uv.data[l].uv = ((i + .5) / CASILLAS, .5)
        p.material_index = 0
    o.data.materials.clear()
    o.data.materials.append(paleta)
    for m in list(o.modifiers):
        o.modifiers.remove(m)
bpy.ops.object.select_all(action='DESELECT')
for o in cuerpo:
    o.select_set(True)
tunica = next(o for o in cuerpo if o.name.startswith('Tunic'))
bpy.context.view_layer.objects.active = tunica
bpy.ops.object.join()
tunica.name = tunica.data.name = 'Body · Masculine'
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
for v in tunica.data.vertices:
    assert len([g for g in v.groups if g.weight > 0]) == 1, 'cada vertice va a un solo hueso'
tunica.parent = arm
tunica.matrix_parent_inverse = arm.matrix_world.inverted()
m = tunica.modifiers.new('Armature', 'ARMATURE')
m.object = arm
# ancla con el largo de la mano (la malla ya no la trae separada)
for s in 'LR':
    b = arm.data.bones['Hand_' + s]
    e = bpy.data.objects.new(f'HandTip_{s} · Masculine', None)
    bpy.context.scene.collection.objects.link(e)
    e.parent, e.parent_type, e.parent_bone = arm, 'BONE', b.name
    e.matrix_world = Matrix.Translation(arm.matrix_world @ (b.head_local + (b.tail_local - b.head_local).normalized() * LARGO_MANO))
bpy.context.view_layer.update()
os.makedirs(os.path.dirname(SALIDA), exist_ok=True)
bpy.ops.export_scene.fbx(filepath=SALIDA, object_types={'ARMATURE', 'EMPTY', 'MESH'}, apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=False,
                         add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False, mesh_smooth_type='OFF')

# el exportador guarda la carpeta de esta PC (SrcSaveFile y texturas): el repo es publico, queda solo el nombre del archivo
nodos_fbx, version = crudo.abrir(SALIDA)


def sin_carpetas(n):
    for v in n.valores:
        if isinstance(v[1], bytes) and (b':\\' in v[1] or b':/' in v[1]):
            v[1] = v[1].replace(b'\\', b'/').rsplit(b'/', 1)[1]
    for h in n.hijos:
        sin_carpetas(h)


for n in nodos_fbx:
    sin_carpetas(n)
crudo.guardar(SALIDA, nodos_fbx, version)

# ---------------------------------------------------------------- comprobacion sobre el archivo exportado
arm = abrir(SALIDA)
ahora = nodos(arm)
peor, faltan = 0, []
for n, M in antes.items():
    if n not in ahora:
        faltan.append(n)
        continue
    peor = max(peor, max(abs(a - b) for x, y in zip(M, ahora[n]) for a, b in zip(x, y)))
mallas = [o for o in bpy.data.objects if o.type == 'MESH']
tris1 = sum(len(p.vertices) - 2 for o in mallas for p in o.data.polygons)
print(f'antes: {len(piezas)} mallas, {ranuras0} materiales, {tris0} triangulos; despues: {len(mallas)} mallas, '
      f'{sum(len(o.material_slots) for o in mallas)} materiales, {tris1} triangulos')
print(f'mayor diferencia en huesos y anclas: {peor:.2e}; nodos que ya no estan: {sorted(x.split(" · ")[0] for x in faltan)}')
assert peor < 1e-4 and tris0 == tris1
