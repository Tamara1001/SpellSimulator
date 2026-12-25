"""Arma una mano como la muestra el juego, sin abrir Unity: pose abierta y cerrada del clip (VrGripPose), corte en la muneca y manga
(VrFloatingHands) y la pluma en su pose (ToolGripPose 'Pluma'). Lo usan las laminas."""
import math

import bpy
from mathutils import Matrix, Vector

BRAZO = ('forearm', 'upper_arm', 'deltoid', 'clavicle', 'VR_Root', 'VR_Arms')
PERFIL = ((.86, -.22), (.88, -.44), (.92, -.5), (1.04, -.52), (1.12, -.47), (1.1, -.4), (1.02, -.36), (1.15, -.15), (1.3, .15),
          (1.45, .4), (1.3, .48), (.8, .53), (0, .55))
DEDOS = ('thumb', 'f_index', 'f_middle', 'f_ring', 'f_pinky')
PLUMA = {'pos': (.0508, .0245, .0565), 'euler': (302.5, 175.4, 182.5), 'cierre': (.45, .5, .6, .75, .85)}


SOLAPE = .004              # cuanto pasa la boca de la manga del punto del corte mas cercano a los dedos (CuffOverlap)
BOCA, AIRE = .86, 1.05      # radio de la tela de adentro de la boca (primer punto del perfil) y holgura: igual que SleeveFitMath


def ovalo(P):
    """(centro, giro, semiejes de la manga) del ovalo que encierra los puntos 2D. Mismo calculo que SleeveFitMath.Fit."""
    n = len(P)
    mx, my = sum(p[0] for p in P) / n, sum(p[1] for p in P) / n
    xx, yy = sum((p[0] - mx) ** 2 for p in P), sum((p[1] - my) ** 2 for p in P)
    giro = .5 * math.atan2(2 * sum((p[0] - mx) * (p[1] - my) for p in P), xx - yy)
    co, si = math.cos(giro), math.sin(giro)
    Q = [(p[0] * co + p[1] * si, p[1] * co - p[0] * si) for p in P]
    (x0, x1), (y0, y1) = ((min(q[k] for q in Q), max(q[k] for q in Q)) for k in (0, 1))
    cx, cy, a, b = (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2
    k = max(math.hypot((q[0] - cx) / a, (q[1] - cy) / b) for q in Q) * AIRE / BOCA
    return (cx * co - cy * si, cx * si + cy * co), giro, a * k, b * k


def a_unity(v):
    return Vector((-v[0], v[2], -v[1]))


def de_unity(v):
    return Vector((-v[0], -v[2], v[1]))


def mirar(f, up):
    """Quaternion.LookRotation como matriz."""
    f = f.normalized()
    r = up.cross(f).normalized()
    return Matrix((r, f.cross(r), f)).transposed()


def euler_unity(x, y, z):
    x, y, z = (math.radians(a) for a in (x, y, z))
    return Matrix.Rotation(y, 3, 'Y') @ Matrix.Rotation(x, 3, 'X') @ Matrix.Rotation(z, 3, 'Z')


class Modelo:
    def __init__(self, fbx):
        antes = set(bpy.data.objects)
        acc = set(bpy.data.actions)
        bpy.ops.wm.fbx_import(filepath=fbx)
        nuevos = [o for o in bpy.data.objects if o not in antes]
        self.arm = next(o for o in nuevos if o.type == 'ARMATURE')
        self.mesh = next(o for o in nuevos if o.type == 'MESH')
        self.accion = next(a for a in bpy.data.actions if a not in acc)
        self.tris = sum(len(p.vertices) - 2 for p in self.mesh.data.polygons)
        sc = bpy.context.scene
        self.q = []
        for f in self.accion.frame_range:
            sc.frame_set(int(f))
            self.q.append({b.name: b.matrix_basis.copy() for b in self.arm.pose.bones})
        self.arm.animation_data_clear()
        nom = [g.name for g in self.mesh.vertex_groups]
        self.es_brazo = [n.startswith(BRAZO) for n in nom]
        self.nom = nom
        self.pesos = [{g.group: g.weight for g in v.groups} for v in self.mesh.data.vertices]
        self.queda = [sum(w for g, w in p.items() if self.es_brazo[g]) < .5 for p in self.pesos]
        # el peso del brazo pasa a la mano, como WithoutArm
        for v, p in enumerate(self.pesos):
            tot = sum(w for g, w in p.items() if not self.es_brazo[g])
            if not self.queda[v] or tot < 1e-5:
                continue
            for g, w in p.items():
                self.mesh.vertex_groups[g].add([v], 0 if self.es_brazo[g] else w / tot, 'REPLACE')

    def posar(self, cierre):
        """cierre: 0..1 por dedo (pulgar..menique)."""
        for b in self.arm.pose.bones:
            b.matrix_basis = self.q[0][b.name]
            for i, d in enumerate(DEDOS):
                if b.name[:-2] in (f'{d}.01', f'{d}.02', f'{d}.03'):
                    l0, r0, s0 = self.q[0][b.name].decompose()
                    b.matrix_basis = Matrix.LocRotScale(l0, r0.slerp(self.q[1][b.name].to_quaternion(), cierre[i]), s0)
        bpy.context.view_layer.update()

    def hueso(self, n):
        return self.arm.matrix_world @ self.arm.pose.bones[n].head

    def palma(self, lado):
        """Marco de la palma en ejes de Unity: muneca y giro (+Z nudillos, +Y sale de la palma)."""
        self.posar((1,) * 5)
        cer = a_unity(self.hueso('tip_index.' + lado))
        self.posar((0,) * 5)
        h = {k: a_unity(self.hueso(k + '.' + lado)) for k in ('hand', 'f_index.01', 'f_pinky.01', 'tip_index')}
        f = ((h['f_index.01'] + h['f_pinky.01']) / 2 - h['hand']).normalized()
        n = (h['f_index.01'] - h['f_pinky.01']).cross(f).normalized()
        if (cer - h['tip_index']).dot(n) < 0:
            n = -n
        return h['hand'], mirar(f, n)

    def mano(self, lado, cierre, largo_manga=.085):
        """(vertices, triangulos) de la mano cortada y de la manga, en ejes de Blender, con esa pose."""
        self.posar(cierre)
        ev = self.mesh.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        mw = self.mesh.matrix_world
        co = [mw @ v.co for v in ev.vertices]
        otro = '.L' if lado == 'R' else '.R'
        mio = [not self.nom[max(p, key=p.get)].endswith(otro) if p else False for p in self.pesos]
        ev.calc_loop_triangles()
        T, borde = [], set()
        for t in ev.loop_triangles:
            v = list(t.vertices)
            if not all(mio[i] for i in v):
                continue
            k = [self.queda[i] for i in v]
            if all(k):
                T.append(v)
            elif any(k):
                borde |= {i for i, q in zip(v, k) if q and not self.es_brazo[max(self.pesos[i], key=self.pesos[i].get)]}
        usados = sorted({i for t in T for i in t})
        m = {i: j for j, i in enumerate(usados)}
        w, codo = self.hueso('hand.' + lado), self.hueso('forearm.' + lado)
        eje = (codo - w).normalized()
        P = [co[i] for i in borde]
        c = sum(P, Vector()) / len(P)
        c += eje * min((p - c).dot(eje) for p in P)     # a la altura del punto del corte mas cercano a los dedos
        # como SleeveFitMath: ovalo que encierra toda la piel que queda dentro de la manga (medido con la mano abierta)
        if not hasattr(self, 'ovalo'):
            self.ovalo = {}
        u = eje.orthogonal().normalized()
        x = eje.cross(u)
        if lado not in self.ovalo:
            self.posar((0,) * 5)
            e0 = self.mesh.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
            c0 = [mw @ v.co for v in e0.vertices]
            tapada = [c0[i] for i in usados if (c0[i] - c).dot(eje) > -SOLAPE - .002]
            self.ovalo[lado] = ovalo([((p - c).dot(u), (p - c).dot(x)) for p in tapada])
            self.posar(cierre)
        (cx, cy), giro, sx, sy = self.ovalo[lado]
        c = c + u * cx + x * cy
        u, x = u * math.cos(giro) + x * math.sin(giro), x * math.cos(giro) - u * math.sin(giro)
        centro = c + eje * (largo_manga * .5 - SOLAPE)
        S = [centro + (u * math.cos(a) * sx + x * math.sin(a) * sy) * r + eje * largo_manga * h
             for r, h in PERFIL for a in (k * math.tau / 18 for k in range(18))]
        # cuanto asoma la piel: 1 = toca la tela de adentro de la boca
        dentro = [co[i] - centro for i in usados if (co[i] - centro).dot(eje) > -.5 * largo_manga]
        self.asoma = max(math.hypot(p.dot(u) / sx, p.dot(x) / sy) for p in dentro) / BOCA
        self.anchos = sx, sy
        ST = []
        for r in range(len(PERFIL) - 1):
            for k in range(18):
                a, b = r * 18 + k, r * 18 + (k + 1) % 18
                ST.append((a, b, b + 18, a + 18))
        # las normales partidas de la malla (Unity las importa o las calcula)
        return ([co[i] for i in usados], [[m[i] for i in t] for t in T]), (S, ST)


def pluma(fbx, muneca, palma):
    """Piezas de la pluma [(vertices, caras, colores por cara)] en la mano derecha, con la pose de Pluma.asset."""
    antes = set(bpy.data.objects)
    bpy.ops.wm.fbx_import(filepath=fbx)
    R = palma @ euler_unity(*PLUMA['euler'])
    o0 = muneca + palma @ Vector(PLUMA['pos'])
    piezas = []
    for o in [x for x in bpy.data.objects if x not in antes]:
        if o.type == 'MESH' and not o.name.split('.')[0].endswith('_Tinta') and not o.name.startswith(('F_', 'COL_', 'SLOT_')):
            col = o.data.color_attributes[0].data if o.data.color_attributes else None
            V = [de_unity(o0 + R @ a_unity(o.matrix_world @ v.co)) for v in o.data.vertices]
            C = []
            for p in o.data.polygons:
                if col is not None:
                    i = p.loop_start if o.data.color_attributes[0].domain == 'CORNER' else p.vertices[0]
                    C.append(tuple(col[i].color))
                else:
                    mt = o.material_slots[p.material_index].material if o.material_slots else None
                    C.append(tuple(mt.diffuse_color) if mt else (.5, .5, .5, 1))
            piezas.append((V, [list(p.vertices) for p in o.data.polygons], C))
    for o in [x for x in bpy.data.objects if x not in antes]:
        o.hide_render = True
    return piezas
