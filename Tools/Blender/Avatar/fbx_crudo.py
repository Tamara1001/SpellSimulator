"""Leer y escribir un FBX binario nodo por nodo (con el lector y el escritor que trae Blender), para cambiar SOLO la malla y dejar
huesos, pose de reposo y clips byte a byte iguales. Correr Blender con --addons io_scene_fbx."""
import io_scene_fbx.parse_fbx as leer
import io_scene_fbx.encode_bin as esc
import io_scene_fbx.data_types as T

ESCALAR = {T.INT8: 'add_int8', T.INT16: 'add_int16', T.BOOL: 'add_bool', T.CHAR: 'add_char', T.INT32: 'add_int32', T.FLOAT32: 'add_float32',
           T.FLOAT64: 'add_float64', T.INT64: 'add_int64', T.BYTES: 'add_bytes', T.STRING: 'add_string',
           T.INT32_ARRAY: 'add_int32_array', T.FLOAT32_ARRAY: 'add_float32_array', T.FLOAT64_ARRAY: 'add_float64_array',
           T.INT64_ARRAY: 'add_int64_array', T.BOOL_ARRAY: 'add_bool_array', T.BYTE_ARRAY: 'add_byte_array'}


class Nodo:
    """Nodo editable: id (bytes), valores (lista de [tipo, valor]) e hijos."""

    def __init__(self, id, valores=(), hijos=()):
        self.id, self.valores, self.hijos = id, [list(v) for v in valores], list(hijos)

    def hijo(self, id):
        return next((h for h in self.hijos if h.id == id), None)

    def todos(self, id):
        return [h for h in self.hijos if h.id == id]


def abrir(ruta):
    raiz, version = leer.parse(ruta)

    def copiar(e):
        return Nodo(e.id, [(t, v) for t, v in zip(e.props_type, e.props)], [copiar(h) for h in e.elems if h is not None])
    return [copiar(e) for e in raiz.elems if e is not None], version


def guardar(ruta, nodos, version):
    raiz = esc.FBXElem(b'')

    def pasar(padre, n):
        e = esc.FBXElem(n.id)
        padre.elems.append(e)
        for t, v in n.valores:
            getattr(e, ESCALAR[t if isinstance(t, int) else ord(t)])(v)
        for h in n.hijos:
            pasar(e, h)
    for n in nodos:
        pasar(raiz, n)
    esc.write(ruta, raiz, version)
