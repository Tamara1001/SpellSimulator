"""Cuanto entra la pluma en la mano (pose Pluma.asset): distancia (mm) de cada tramo del cuerpo de la pluma a la piel, ya descontado su
radio. Negativo = la piel la tapa. Compara la mano actual con la propuesta.
  blender -b -P Tools/Blender/Avatar/medir_agarre.py -- <raiz>"""
import os
import sys

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mano_juego as mj  # noqa: E402

RAIZ = sys.argv[sys.argv.index('--') + 1]
RADIO = .0045
for f in ('FPS_Arms_VR.fbx', 'FPS_Arms_VR_Cartoon.fbx'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m = mj.Modelo(os.path.join(RAIZ, 'Assets/_Project/Resources/VR', f))
    w, R = m.palma('R')
    (V, T), _ = m.mano('R', mj.PLUMA['cierre'])
    arbol = BVHTree.FromPolygons(V, T)
    giro, o = R @ mj.euler_unity(*mj.PLUMA['euler']), w + R @ Vector(mj.PLUMA['pos'])
    fila = []
    for i in range(-9, 11):
        p = mj.de_unity(o + giro @ Vector((0, i * .01, 0)))
        q, n, _, d = arbol.find_nearest(p)
        fila.append('%+.0f' % (((p - q).dot(n) > 0 and d or -d) * 1000 - RADIO * 1000))
    print(f'{f}: manga {m.radio * 1000:.1f} mm, {len(T)} triangulos sin el brazo; pluma cada 1 cm desde la punta (mm):', ' '.join(fila))
