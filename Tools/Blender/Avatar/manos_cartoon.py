"""Manos con el estilo del juego: rehace FPS_Arms_VR_Cartoon.fbx.

  blender -b --addons io_scene_fbx -P Tools/Blender/Avatar/manos_cartoon.py -- <raiz del repo> [triangulos por mano]

Parte de FPS_Arms_VR.fbx (esqueleto, pose de reposo y clip VR_Grip_Reference de mrgyarmati, CC BY 4.0) y cambia SOLO la malla: huesos y clip
quedan iguales porque se copian nodo por nodo. La malla es nueva: una superficie implicita (capsulas alrededor de cada falange, unidas
suave) convertida en triangulos. Los dedos son mas gruesos hacia el dorso y los costados; la cara que toca los objetos queda donde estaba.
"""
import os
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_crudo as crudo  # noqa: E402
from fbx_crudo import Nodo  # noqa: E402

arg = sys.argv[sys.argv.index('--') + 1:]
RAIZ = arg[0]
TRIS = int(arg[1]) if len(arg) > 1 else 2200
VR = os.path.join(RAIZ, 'Assets/_Project/Resources/VR')
ORIGEN, SALIDA = os.path.join(VR, 'FPS_Arms_VR.fbx'), os.path.join(VR, 'FPS_Arms_VR_Cartoon.fbx')

# Radio (m) de cada dedo en: nudillo, 2.a junta, 3.a junta y yema. Los actuales van de ~0,0110 a ~0,0080.
DEDOS = {
    'thumb': (0.0126, 0.0112, 0.0112, 0.0106),
    'f_index': (0.0122, 0.0118, 0.0112, 0.0105),
    'f_middle': (0.0128, 0.0122, 0.0115, 0.0107),
    'f_ring': (0.0120, 0.0116, 0.0109, 0.0102),
    'f_pinky': (0.0106, 0.0102, 0.0097, 0.0092),
}
DORSO = 0.0014          # el eje de los dedos se corre hacia el dorso: lo que engorda no entra en lo agarrado
PASO = 0.0015           # grilla de la superficie (despues cada vertice se apoya en la superficie exacta)
LARGO_ANTEBRAZO = 0.24  # hasta casi el codo; en el juego se corta en la muneca


def unit(v):
    return v / np.linalg.norm(v)


def suave(a, b, k):
    """Union suave de dos distancias."""
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def cono(P, a, b, ra, rb):
    """Distancia a una capsula de radio variable y parametro 0..1 a lo largo."""
    ab = b - a
    t = np.clip(((P - a) @ ab) / (ab @ ab), 0, 1)
    d = np.linalg.norm(P - a - t[:, None] * ab, axis=1)
    return d - (ra + (rb - ra) * t)


class Mano:
    def __init__(self, B, lado, cerrada):
        self.lado = lado
        self.B = B = {k[:-2]: v for k, v in B.items() if k.endswith('.' + lado)}
        self.w = w = B['hand']
        self.fw = unit((B['f_index.01'] + B['f_pinky.01']) / 2 - w)
        n = unit(np.cross(B['f_index.01'] - B['f_pinky.01'], self.fw))
        self.n = n if (cerrada - B['tip_index']) @ n > 0 else -n    # hacia donde mira la palma
        self.s = np.cross(self.fw, self.n)
        if (B['f_index.01'] - w) @ self.s < 0:
            self.s = -self.s                                        # hacia el indice y el pulgar
        self.cadenas = {}
        for d in DEDOS:
            tip = 'tip_' + d.replace('f_', '')
            J = [B[f'{d}.0{i}'] for i in (1, 2, 3)] + [B[tip]]
            self.cadenas[d] = J
        self.arm = unit(B['forearm'] - w)

    def dedo(self, P, d):
        J, R = self.cadenas[d], DEDOS[d]
        off = -self.n * (DORSO if d != 'thumb' else 0)
        ej = unit(J[3] - J[2])
        fin = J[3] - ej * (R[3] - 0.0015)
        pts = [J[0] + off * 0.5, J[1] + off, J[2] + off, fin + off]
        D = cono(P, pts[0], pts[1], R[0], R[1])
        for i in (1, 2):
            D = suave(D, cono(P, pts[i], pts[i + 1], R[i], R[i + 1]), 0.003)
        return D

    def palma(self, P):
        B, w, n, s, fw = self.B, self.w, self.n, self.s, self.fw
        D = None
        for d, r in (('f_index', .0142), ('f_middle', .0148), ('f_ring', .0142), ('f_pinky', .0128)):
            k = B[d + '.01']
            a = w + fw * .016 + s * (((k - w) @ s) * .36) - n * .001
            c = cono(P, a, k - fw * .004 - n * .001, .0120, r)
            D = c if D is None else suave(D, c, .010)
        # eminencia del pulgar y almohadilla del menique
        t1, t2 = B['thumb.01'], B['thumb.02']
        D = suave(D, cono(P, w + fw * .030 + s * .011 + n * .003, t2 - (t2 - t1) * .15, .0135, .0120), .010)
        pk = B['f_pinky.01']
        D = suave(D, cono(P, w + fw * .030 - s * .010 + n * .003, pk - fw * .022 + n * .003, .0125, .0120), .010)
        return D

    def brazo(self, P):
        """Muneca fina y casi redonda: tiene que entrar en la manga (VrFloatingHands)."""
        w, s, a = self.w, self.s, self.arm
        D = None
        for q in (-1, 1):
            c = cono(P, w + self.fw * .010 + s * (.0050 * q), w + a * .05 + s * (.0080 * q), .0125, .0165)
            c = suave(c, cono(P, w + a * .05 + s * (.0080 * q), w + a * LARGO_ANTEBRAZO + s * (.012 * q), .0165, .032), .01)
            D = c if D is None else suave(D, c, .012)
        return D

    def sdf(self, P):
        D = suave(self.palma(P), self.brazo(P), .010)
        dedos = None
        for d in DEDOS:
            if d == 'thumb':
                continue
            c = self.dedo(P, d)
            dedos = c if dedos is None else suave(dedos, c, .0028)
        D = suave(D, dedos, .008)
        return suave(D, self.dedo(P, 'thumb'), .012)

    # ---------------------------------------------------------------- pesos
    def pesos(self, P):
        """Peso por hueso (max. 4). La palma va rigida con la mano; cada junta reparte en una franja corta."""
        B, w = self.B, self.w
        W = {}

        def suma(h, v):
            W[h] = W.get(h, 0) + v
        nombres = list(DEDOS)
        dist = np.stack([self.dedo(P, d) for d in nombres] + [self.palma(P)])
        g = np.exp(-np.maximum(dist - dist.min(0), 0) / .0022)
        g /= g.sum(0)
        resto = np.zeros(len(P))
        for i, d in enumerate(nombres):
            J = self.cadenas[d]
            ej0 = unit(J[1] - J[0])
            banda = .012 if d == 'thumb' else .008
            x = np.clip(((P - J[0]) @ ej0 + banda * (.45 if d != 'thumb' else .9)) / (2 * banda), 0, 1)
            x = x * x * (3 - 2 * x)
            # cuanto es del dedo: por cercania y por haber pasado el nudillo
            m = g[i] / np.maximum(g[i] + g[-1] * (1 - x), 1e-9) * x if d != 'thumb' else g[i] * x
            m = m * (g[i] / np.maximum(g[:-1].max(0), 1e-9)) ** .5
            libre = 1 - resto
            m = np.minimum(m, libre)
            resto += m
            # reparto entre falanges
            c = []
            for j in (1, 2):
                eje = unit(unit(J[j] - J[j - 1]) + unit(J[j + 1] - J[j]))
                b = .0062
                y = np.clip(((P - J[j]) @ eje + b) / (2 * b), 0, 1)
                c.append(y * y * (3 - 2 * y))
            suma(f'{d}.01', m * (1 - c[0]))
            suma(f'{d}.02', m * c[0] * (1 - c[1]))
            suma(f'{d}.03', m * c[0] * c[1])
        # muneca: la mano se separa del antebrazo en una franja de 2,4 cm, 8 mm hacia el codo (ahi se corta y lo tapa la manga)
        y = np.clip(((P - w) @ unit(self.fw - self.arm) + .020) / .024, 0, 1)
        y = y * y * (3 - 2 * y)
        suma('hand', (1 - resto) * y)
        suma('forearm', (1 - resto) * (1 - y))
        nom = list(W)
        M = np.stack([W[h] for h in nom], 1)
        corte = np.sort(M, 1)[:, -4][:, None]
        M = np.where((M < corte) | (M < .02), 0, M)
        M /= M.sum(1, keepdims=True)
        return [f'{h}.{self.lado}' for h in nom], M

    # ---------------------------------------------------------------- superficie
    def malla(self):
        ejes = np.stack([self.s, self.n, unit(self.fw - self.arm)])
        ejes[0] = unit(ejes[0] - ejes[2] * (ejes[0] @ ejes[2]))
        ejes[1] = np.cross(ejes[2], ejes[0])
        pts = np.array([p for J in self.cadenas.values() for p in J] + [self.w, self.w + self.arm * LARGO_ANTEBRAZO])
        loc = (pts - self.w) @ ejes.T
        lo, hi = loc.min(0) - .042, loc.max(0) + .042
        n = np.ceil((hi - lo) / PASO).astype(int) + 1
        ex = [lo[i] + PASO * np.arange(n[i]) for i in range(3)]
        F = np.empty(n, np.float32)
        yz = np.stack(np.meshgrid(ex[1], ex[2], indexing='ij'), -1).reshape(-1, 2)
        for i in range(0, n[0], 8):
            xs = ex[0][i:i + 8]
            G = np.concatenate([np.column_stack([np.full(len(yz), x), yz]) for x in xs])
            F[i:i + 8] = self.sdf(self.w + G @ ejes).reshape(len(xs), n[1], n[2])
        V, Q = redes(F, lo, PASO)
        V = self.w + V @ ejes
        return self.apoyar(V, 2), Q

    def normal(self, V, e=.0006):
        N = np.stack([self.sdf(V + np.eye(3)[i] * e) - self.sdf(V - np.eye(3)[i] * e) for i in range(3)], 1)
        return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)

    def apoyar(self, V, veces):
        for _ in range(veces):
            V = V - self.normal(V) * self.sdf(V)[:, None]
        return V


def redes(F, lo, h):
    """Superficie de nivel 0 de la grilla (surface nets): un vertice por celda cruzada y un cuadrado por arista cruzada."""
    s = F < 0
    c = np.zeros(np.array(F.shape) - 1, np.int8)
    for i in (0, 1):
        for j in (0, 1):
            for k in (0, 1):
                c += s[i:F.shape[0] - 1 + i, j:F.shape[1] - 1 + j, k:F.shape[2] - 1 + k]
    act = np.argwhere((c > 0) & (c < 8))
    idx = np.full(c.shape, -1, np.int64)
    idx[tuple(act.T)] = np.arange(len(act))
    suma, cant = np.zeros((len(act), 3)), np.zeros(len(act))
    esq = [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]
    for a in esq:
        for b in esq:
            if sum(abs(p - q) for p, q in zip(a, b)) != 1 or a > b:
                continue
            fa, fb = F[tuple((act + a).T)], F[tuple((act + b).T)]
            m = (fa < 0) != (fb < 0)
            t = (fa[m] / (fa[m] - fb[m]))[:, None]
            suma[m] += np.array(a) + t * (np.array(b) - np.array(a))
            cant[m] += 1
    V = lo + h * (act + suma / cant[:, None])
    Q = []
    for e in range(3):
        u, v = (e + 1) % 3, (e + 2) % 3
        corte = [slice(None)] * 3
        corte[e] = slice(0, -1)
        otro = list(corte)
        otro[e] = slice(1, None)
        cr = np.argwhere(s[tuple(corte)] != s[tuple(otro)])
        cr = cr[(cr[:, u] > 0) & (cr[:, v] > 0) & (cr[:, u] < F.shape[u] - 1) & (cr[:, v] < F.shape[v] - 1)]
        du, dv = np.eye(3, dtype=int)[u], np.eye(3, dtype=int)[v]
        q = np.stack([idx[tuple(p.T)] for p in (cr, cr - du, cr - du - dv, cr - dv)], 1)
        dentro = s[tuple(cr.T)]
        q[~dentro] = q[~dentro][:, ::-1]
        Q.append(q)
    return V, np.concatenate(Q)


def simplificar(V, Q, tris):
    me = bpy.data.meshes.new('m')
    me.from_pydata(V.tolist(), [], Q.tolist())
    o = bpy.data.objects.new('m', me)
    bpy.context.scene.collection.objects.link(o)
    d = o.modifiers.new('d', 'DECIMATE')
    d.ratio = tris / (2 * len(Q))
    d.use_collapse_triangulate = True
    bpy.context.view_layer.update()
    ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    V = np.array([v.co for v in ev.vertices])
    T = np.array([p.vertices for p in ev.polygons])
    bpy.data.objects.remove(o)
    return V, T


def pliegues(V, T, N):
    """Por cara, cuanto mira hacia donde miran sus vertices: 1 = igual, menos de 0 = dada vuelta."""
    f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    f /= np.maximum(np.linalg.norm(f, axis=1, keepdims=True), 1e-12)
    return (f * N[T].sum(1)).sum(1) / np.maximum(np.linalg.norm(N[T].sum(1), axis=1), 1e-9)


def desplegar(m, V, T, veces=60):
    """Al reducir quedan caras plegadas (se ven como tajitos): sus vertices van al promedio de sus vecinos y se apoyan de nuevo."""
    vec = [set() for _ in V]
    for a, b, c in T:
        vec[a] |= {b, c}
        vec[b] |= {a, c}
        vec[c] |= {a, b}
    mejor, cual = V, 1e9
    for _ in range(veces):
        q = pliegues(V, T, m.normal(V))
        malas = q < .35
        if malas.sum() < cual:
            mejor, cual = V, malas.sum()
        if not malas.any():
            break
        i = np.unique(T[malas])
        P = np.array([V[list(vec[k])].mean(0) for k in i])
        P = V[i] + .6 * (P - V[i])
        W = V.copy()
        W[i] = P - np.clip(m.sdf(P), -.0008, .0008)[:, None] * m.normal(P)
        V = W
    return mejor


# ------------------------------------------------------------------ esqueleto, tal como lo ve la malla del FBX
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.fbx_import(filepath=ORIGEN)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
mal = next(o for o in bpy.data.objects if o.type == 'MESH')
a_malla = mal.matrix_world.inverted() @ arm.matrix_world
B = {b.name: np.array(a_malla @ b.head_local) for b in arm.data.bones}
viejos = np.array([v.co for v in mal.data.vertices])
acc = bpy.data.actions[0]
bpy.context.scene.frame_set(int(acc.frame_range[1]))
cerr = {s: np.array(a_malla @ arm.pose.bones[f'tip_index.{s}'].head) for s in 'LR'}

VV, TT, NN, PESOS = [], [], [], {}
base = 0
for lado in 'RL':
    m = Mano(B, lado, cerr[lado])
    if lado == 'R':
        V, Q = m.malla()
        V, T = simplificar(V, Q, TRIS)
        V = m.apoyar(V, 3)
    else:
        # la izquierda es el espejo de la derecha: cada vertice acompana a sus huesos (difieren hasta 1,6 mm) y se apoya en su superficie
        nom, M = der.pesos(VV[0])
        espejo = np.array([-1, 1, 1])
        corre = np.stack([B[h[:-1] + 'L'] - B[h] * espejo for h in nom])
        V, T = m.apoyar(VV[0] * espejo + M @ corre, 3), TT[0]
    der = m
    N = m.normal(V)
    # sentido de las caras: hacia afuera
    f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    if ((f * N[T].sum(1)).sum(1) > 0).mean() < .5:
        T = T[:, ::-1]
    V = desplegar(m, V, T)
    N = m.normal(V)
    print(f'mano {lado}: pliegues que quedan: {(pliegues(V, T, N) < .2).sum()}, peor cara {pliegues(V, T, N).min():.2f}')
    nom, M = m.pesos(V)
    for j, h in enumerate(nom):
        i = np.nonzero(M[:, j])[0]
        if len(i):
            PESOS[h] = (i + base, M[i, j])
    print(f'mano {lado}: {len(T)} triangulos, {len(V)} vertices')
    VV.append(V); NN.append(N); TT.append(T + base)
    base += len(V)
V, N, T = np.concatenate(VV), np.concatenate(NN), np.concatenate(TT)

# ------------------------------------------------------------------ cambiar la malla dentro del FBX
nodos, version = crudo.abrir(ORIGEN)
obj = next(n for n in nodos if n.id == b'Objects')
con = next(n for n in nodos if n.id == b'Connections')
geo = obj.hijo(b'Geometry')
fv = np.array(geo.hijo(b'Vertices').valores[0][1]).reshape(-1, 3)
assert np.abs(fv - viejos).max() < 1e-5, 'el FBX no guarda los vertices en el espacio esperado'


def arreglo(id, datos, tipo):
    return Nodo(id, [[tipo, datos]])


def capa(id, nombre, hijos):
    return Nodo(id, [['I', 0]], [Nodo(b'Version', [['I', 101]]), Nodo(b'Name', [['S', nombre]])] + hijos)


indices = T.astype(np.int32).copy()
indices[:, 2] = ~indices[:, 2]
quedan = [h for h in geo.hijos if h.id in (b'Properties70', b'GeometryVersion')]
geo.hijos = quedan + [
    arreglo(b'Vertices', V.astype(np.float64).ravel(), 'd'),
    arreglo(b'PolygonVertexIndex', indices.ravel(), 'i'),
    capa(b'LayerElementNormal', b'', [Nodo(b'MappingInformationType', [['S', b'ByPolygonVertex']]),
                                      Nodo(b'ReferenceInformationType', [['S', b'Direct']]),
                                      arreglo(b'Normals', N[T.ravel()].astype(np.float64).ravel(), 'd')]),
    capa(b'LayerElementMaterial', b'', [Nodo(b'MappingInformationType', [['S', b'AllSame']]),
                                        Nodo(b'ReferenceInformationType', [['S', b'IndexToDirect']]),
                                        arreglo(b'Materials', np.zeros(1, np.int32), 'i')]),
    Nodo(b'Layer', [['I', 0]], [Nodo(b'Version', [['I', 100]])] + [
        Nodo(b'LayerElement', [], [Nodo(b'Type', [['S', t]]), Nodo(b'TypedIndex', [['I', 0]])])
        for t in (b'LayerElementNormal', b'LayerElementMaterial')]),
]
# un solo material
mats = obj.todos(b'Material')
fuera = {m.valores[0][1] for m in mats[1:]}
mats[0].valores[1][1] = b'Manos_Piel\x00\x01Material'
obj.hijos = [h for h in obj.hijos if not (h.id == b'Material' and h.valores[0][1] in fuera)]
con.hijos = [c for c in con.hijos if c.valores[1][1] not in fuera and c.valores[2][1] not in fuera]
defs = next(n for n in nodos if n.id == b'Definitions')
for t in defs.todos(b'ObjectType'):
    if t.valores[0][1] == b'Material':
        t.hijo(b'Count').valores[0][1] = 1
defs.hijo(b'Count').valores[0][1] -= len(fuera)
# pesos por hueso; los huesos sin piel quedan con su cluster vacio (Unity los sigue listando)
for d in obj.todos(b'Deformer'):
    if d.valores[2][1] != b'Cluster':
        continue
    hueso = d.valores[1][1].split(b'\x00\x01')[0].decode()
    i, w = PESOS.pop(hueso, (np.zeros(0, np.int32), np.zeros(0)))
    d.hijos = [h for h in d.hijos if h.id not in (b'Indexes', b'Weights')]
    pos = next(k for k, h in enumerate(d.hijos) if h.id == b'Transform')
    if len(i):
        d.hijos[pos:pos] = [arreglo(b'Indexes', i.astype(np.int32), 'i'), arreglo(b'Weights', w.astype(np.float64), 'd')]
assert not PESOS, f'huesos sin cluster en el FBX: {list(PESOS)}'
crudo.guardar(SALIDA, nodos, version)


def huella(ruta):
    """Todo lo que no es la malla: huesos (nombre, posicion, giro, escala), pose de enlace, curvas del clip y matrices de cada cluster."""
    raiz = next(n for n in crudo.abrir(ruta)[0] if n.id == b'Objects')
    h = {}

    def texto(n):
        return (n.id, [(k, v.tobytes() if hasattr(v, 'tobytes') else v) for k, v in n.valores],
                [texto(x) for x in n.hijos if x.id not in (b'Indexes', b'Weights')])
    for n in raiz.hijos:
        if n.id in (b'Model', b'Pose', b'AnimationStack', b'AnimationLayer', b'AnimationCurveNode', b'AnimationCurve', b'Deformer'):
            h[n.valores[0][1]] = texto(n)
    return h


a, b = huella(ORIGEN), huella(SALIDA)
assert a == b, 'cambio algo que no es la malla'
print(f'huesos, pose de reposo y clip identicos ({len(a)} objetos del FBX comparados)')
print('OK', SALIDA, len(T), 'triangulos', os.path.getsize(SALIDA) // 1024, 'KB')
