"""Rehace los pelos 7 y 9 del catalogo: cambia solo la malla de los FBX (nodo, ejes y nombre quedan iguales, asi el catalogo no se toca).

  blender -b --addons io_scene_fbx -P Tools/Blender/Avatar/pelos_7_9.py -- <raiz> [carpeta de salida]

7: corto, abierto a los costados: tres mechones por lado en vez de las dos "alas" macizas, flequillo en punta y nuca despeinada.
9: melena corta con flequillo: sigue la forma del craneo (antes un casco cuadrado de tapa plana), puntas hacia adentro y mechones marcados.
Medidas en el espacio de HairMount: -Y es la cara, +Z arriba, el craneo tiene 15 cm de radio y el ala del sombrero cae en z = 0.10.
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_crudo as crudo  # noqa: E402
from fbx_crudo import Nodo  # noqa: E402

arg = sys.argv[sys.argv.index('--') + 1:]
RAIZ = arg[0]
AV = os.path.join(RAIZ, 'Assets/_Project/Art/Avatars')
SALIDAS = [arg[1]] if len(arg) > 1 else [AV, os.path.join(RAIZ, 'ArtSource/Avatars')]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.fbx_import(filepath=os.path.join(AV, 'GenericAvatar.fbx'))
bpy.context.view_layer.update()
_pieza = lambda n: next(o for o in bpy.data.objects if o.name.startswith(n))  # noqa: E731
_M = _pieza('HairMount').matrix_world.inverted() @ _pieza('HeadShell').matrix_world
CRANEO = BVHTree.FromPolygons([_M @ v.co for v in _pieza('HeadShell').data.vertices],
                              [tuple(p.vertices) for p in _pieza('HeadShell').data.polygons])


def craneo(az, el, aire=0.):
    """Punto a 'aire' metros del craneo. az: 0 = cara, + = hacia +X; el: 90 = coronilla (grados)."""
    a, e = math.radians(az), math.radians(el)
    d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    p, *_ = CRANEO.ray_cast(d * .5, -d)
    return p + d * aire


class Malla:
    def __init__(self):
        self.V, self.T = [], []

    def tira(self, a, b, cerrar=False):
        """Une dos filas de indices del mismo largo."""
        n = len(a)
        for i in range(n if cerrar else n - 1):
            j = (i + 1) % n
            self.T += [(a[i], a[j], b[j]), (a[i], b[j], b[i])]

    def fila(self, puntos):
        i = len(self.V)
        self.V += [Vector(p) for p in puntos]
        return list(range(i, len(self.V)))

    def mechon(self, camino, ancho, grueso, giro=0.):
        """Mechon: seccion de 6 lados barrida por el camino (se suaviza), afinada hasta la punta. ancho/grueso: medios, por punto."""
        P = [Vector(p) for p in camino]
        filas = []
        for k in range(len(P) - 1):
            tan = (P[min(k + 1, len(P) - 1)] - P[max(k - 1, 0)]).normalized()
            fuera = Vector((P[k].x, P[k].y, 0)) + Vector((0, 0, .02))
            fuera = (fuera - tan * fuera.dot(tan)).normalized()
            lado = tan.cross(fuera)
            c, s = math.cos(math.radians(giro)), math.sin(math.radians(giro))
            fuera, lado = fuera * c + lado * s, lado * c - fuera * s
            w, g = ancho[k], grueso[k]
            filas.append(self.fila([P[k] + lado * x * w + fuera * y * g
                                    for x, y in ((-1, 0), (-.5, .9), (.5, .9), (1, 0), (.5, -.6), (-.5, -.6))]))
        for a, b in zip(filas, filas[1:]):
            self.tira(a, b, True)
        punta = self.fila([P[-1]])[0]
        a = filas[-1]
        self.T += [(a[i], a[(i + 1) % 6], punta) for i in range(6)]
        a = filas[0]
        self.T += [(a[0], a[i + 1], a[i]) for i in range(1, 5)]

    def casco(self, columnas, filas):
        """Cascara cerrada arriba. columnas: azimuts; filas(az) -> [(punto afuera)] del borde de la coronilla al borde, mismo largo."""
        polo = self.fila([craneo(0, 90, .012)])[0]
        cols = [self.fila(filas(a)) for a in columnas]
        n = len(cols)
        for i in range(n):
            a, b = cols[i], cols[(i + 1) % n]
            self.T.append((polo, a[0], b[0]))
            self.tira(a, b)
        return cols

    def terminar(self, nombre, angulo=52):
        """Saca caras degeneradas, orienta hacia afuera cada pieza suelta y calcula normales suaves con corte por angulo."""
        import bmesh
        bm = bmesh.new()
        vs = [bm.verts.new(v) for v in self.V]
        for t in self.T:
            if len(set(t)) == 3 and (self.V[t[1]] - self.V[t[0]]).cross(self.V[t[2]] - self.V[t[0]]).length > 1e-8:
                bm.faces.new([vs[i] for i in t])
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
        bm.verts.index_update()
        bm.faces.ensure_lookup_table()
        V = np.array([v.co for v in bm.verts])
        T = np.array([[v.index for v in f.verts] for f in bm.faces])
        N = np.zeros((len(T), 3, 3))
        tope = math.cos(math.radians(angulo))
        for f in bm.faces:
            for k, v in enumerate(f.verts):
                s = Vector()
                for g in v.link_faces:
                    if g.normal.dot(f.normal) >= tope:
                        s += g.normal * next(l for l in g.loops if l.vert == v).calc_angle()
                N[f.index, k] = s.normalized()
        abiertos = sum(1 for e in bm.edges if len(e.link_faces) != 2)
        print(f'{nombre}: {len(T)} triangulos, {len(V)} vertices, bordes abiertos {abiertos}, '
              f'x {V[:, 0].min():.3f}..{V[:, 0].max():.3f}, y {V[:, 1].min():.3f}..{V[:, 1].max():.3f}, z {V[:, 2].min():.3f}..{V[:, 2].max():.3f}')
        return V, T, N


def tapado(V, T, borde, nombre):
    """Que el craneo no asome: mirando desde afuera, hasta 5 grados arriba del borde, lo primero que se ve es pelo."""
    pelo = BVHTree.FromPolygons([Vector(v) for v in V], [tuple(int(i) for i in t) for t in T])
    asoma = [(az, el) for az in range(0, 360, 3) for el in range(math.ceil(borde(az)) + 5, 90, 3)
             for d in [craneo(az, el).normalized()]
             if (lambda h: h is None or h.length < craneo(az, el).length)(pelo.ray_cast(d * .5, -d)[0])]
    print(f'{nombre}: el craneo asoma en {len(asoma)} direcciones {asoma[:6]}')
    assert not asoma


def suave(x, a, b):
    t = min(1, max(0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def espejar(f):
    """Llama f(lado) para la derecha y la izquierda."""
    for s in (1, -1):
        f(s)


def pelo9():
    m = Malla()
    FRENTE = 50                                     # medio ancho de la abertura de la cara, en grados
    atras = [FRENTE + (360 - 2 * FRENTE) * i / 22 for i in range(23)]
    cols = [-34, -17, 0, 17, 34, FRENTE - 1] + atras + [360 - FRENTE + 1]

    def radio(az, z):
        """Radio de la cortina a esa altura: craneo arriba, casi recta al costado y las puntas hacia adentro."""
        i = (az - FRENTE) / (360 - 2 * FRENTE) * 22
        surco = -.0055 * (round(i) % 2) * suave(-z, -.05, .05)          # mechones: una columna de cada dos, hundida
        r = .170 + .004 * suave(-z, -.02, .06) - .034 * suave(-z, .075, .13) + surco
        return r * (1 - .07 * abs(math.cos(math.radians(az))))         # el craneo es mas angosto de adelante a atras

    def corte(az):
        """Hasta donde baja: mas largo adelante que en la nuca, con las puntas ondeadas."""
        i = round((az - FRENTE) / (360 - 2 * FRENTE) * 22)
        return -.128 + .016 * suave(min(az, 360 - az), 70, 175) + (.008 if i % 2 else 0)

    def filas(az):
        cabeza = [craneo(az, e, t) for e, t in ((70, .013), (48, .016), (32, .017))]
        if min(az % 360, 360 - az % 360) < FRENTE:                      # frente: termina bajo el ala, detras del flequillo
            return cabeza + [craneo(az, 32, -.004)] * 8
        s, c = math.sin(math.radians(az)), -math.cos(math.radians(az))
        h = corte(az)
        zs = [.03, -.045, (h - .045) / 2, h]
        fuera = [Vector((s * radio(az, z), c * radio(az, z), z)) for z in zs]
        dentro = [Vector((p.x, p.y, 0)) * (1 - .016 / Vector((p.x, p.y)).length) + Vector((0, 0, p.z + dz))
                  for p, dz in ((fuera[3], .003), (fuera[2], 0), (fuera[1], 0))]
        return cabeza + fuera + dentro + [craneo(az, 10, -.004)]
    m.casco(cols, filas)
    # flequillo: cinco mechones anchos que salen de abajo del ala y se apoyan en la frente
    for az, w, z, corre in ((-41, .030, .012, -3), (41, .030, .012, 3), (-21, .034, .028, -2), (21, .034, .026, 2), (0, .034, .031, 1)):
        m.mechon([craneo(az * .8, 50, .010), craneo(az * .95, 38, .021), craneo(az, 30, .024), craneo(az + corre * .5, 22 + z * 100, .020),
                  craneo(az + corre, 15 + z * 200, .011)], [w * .85, w, w, w * .72], [.010, .013, .012, .009])
    malla = m.terminar('Pelo9')
    tapado(*malla[:2], lambda az: 30 if min(az, 360 - az) < FRENTE + 3 else -25, 'Pelo9')
    return malla


def pelo7():
    m = Malla()
    cols = [360 * i / 24 for i in range(24)]

    def borde(az):
        """Altura (elevacion) donde termina: alto en la frente, baja por la patilla y cubre la nuca, con puntas."""
        a = min(az, 360 - az)
        e = 34 - 40 * suave(a, 42, 75) - 33 * suave(a, 95, 155)
        return e - (6 if round(az / 15) % 2 else -2) * suave(a, 50, 80)

    def filas(az):
        b = borde(az)
        surco = -.005 * (round(az / 15) % 2 == 0)
        return [craneo(az, 68, .015), craneo(az, 68 + (b - 68) * .3, .019 + surco * .5), craneo(az, 68 + (b - 68) * .55, .021 + surco * .7),
                craneo(az, 68 + (b - 68) * .8, .021 + surco),
                craneo(az, b, .011), craneo(az, b + 3, -.004)]
    m.casco(cols, filas)

    def lado(s):
        # tres mechones por costado, de mayor a menor hacia la cara: salen de la sien, se abren y la punta sube apenas
        for az, el, largo, cae, w in ((120, 20, .098, .060, .046), (93, 13, .086, .068, .042), (69, 8, .052, .060, .029)):
            a = math.radians(az)
            afuera = Vector((s * math.sin(a), -math.cos(a), 0))
            p0, p1 = craneo(s * az, el + 24, .004), craneo(s * az, el, .016)
            atras = Vector((0, .012, 0))
            p2 = p1 + afuera * largo * .42 + Vector((0, 0, -cae * .55)) + atras * .5
            p3 = p1 + afuera * largo * .80 + Vector((0, 0, -cae * .92)) + atras
            p4 = p1 + afuera * largo + Vector((0, 0, -cae * .80)) + atras * 1.6
            m.mechon([p0, p1, p2, p3, p4], [w * .8, w, w * .88, w * .52], [.013, .020, .018, .011])
        # nuca: dos puntas que se abren
        for az, w in ((163, .032), (136, .031)):
            p1 = craneo(s * az, -20, .010)
            d = Vector((p1.x, p1.y, 0)).normalized()
            m.mechon([craneo(s * az, 4, .008), p1, p1 + d * .008 + Vector((0, 0, -.034)), p1 + d * .026 + Vector((0, 0, -.062))],
                     [w, w, w * .72], [.012, .015, .012])
        # flequillo: puntas a los costados de la del medio
        for az, el, w, corre in ((20, 13, .027, 6), (42, 4, .026, 5)):
            m.mechon([craneo(s * az * .7, 50, .010), craneo(s * az * .9, 33, .022), craneo(s * az, (33 + el) / 2, .022), craneo(s * (az + corre), el - 1, .010)],
                     [w * .8, w, w * .72], [.010, .013, .010])
    espejar(lado)
    m.mechon([craneo(0, 50, .010), craneo(-1, 33, .024), craneo(-2, 21, .024), craneo(-5, 7, .011)], [.022, .027, .019], [.010, .013, .010])
    malla = m.terminar('Pelo7')
    # entre columnas el borde va en linea recta: se toma la mas alta de las vecinas
    tapado(*malla[:2], lambda az: max(borde(az // 15 * 15), borde((az // 15 + 1) * 15 % 360)), 'Pelo7')
    return malla


def arreglo(id, datos, tipo):
    return Nodo(id, [[tipo, datos]])


def guardar(n, V, T, N):
    nodos, version = crudo.abrir(os.path.join(AV, f'Pelo{n}.fbx'))
    geo = next(x for x in nodos if x.id == b'Objects').hijo(b'Geometry')
    idx = T.astype(np.int32).copy()
    idx[:, 2] = ~idx[:, 2]
    nueva = [arreglo(b'Vertices', V.astype(np.float64).ravel(), 'd'), arreglo(b'PolygonVertexIndex', idx.ravel(), 'i')]
    normales = Nodo(b'LayerElementNormal', [['I', 0]], [
        Nodo(b'Version', [['I', 101]]), Nodo(b'Name', [['S', b'']]), Nodo(b'MappingInformationType', [['S', b'ByPolygonVertex']]),
        Nodo(b'ReferenceInformationType', [['S', b'Direct']]), arreglo(b'Normals', N.astype(np.float64).ravel(), 'd')])
    # se conservan las propiedades, el material y la descripcion de capas
    geo.hijos = [h for h in geo.hijos if h.id in (b'Properties70', b'GeometryVersion')] + nueva + [normales] + \
                [h for h in geo.hijos if h.id in (b'LayerElementMaterial', b'Layer')]
    for s in SALIDAS:
        crudo.guardar(os.path.join(s, f'Pelo{n}.fbx'), nodos, version)


guardar(7, *pelo7())
guardar(9, *pelo9())
