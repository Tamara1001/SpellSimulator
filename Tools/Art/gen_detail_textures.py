# Genera las texturas de detalle del rework de arte (Docs/ARTE_REWORK_PLAN.md, seccion 3.1).
# Grises tileables que multiplican el color de la paleta: el detalle solo oscurece un poco (media ~0.85).
# Uso: python Tools/Art/gen_detail_textures.py <carpeta_salida>
# Solo numpy + PIL. Semillas fijas: el resultado es reproducible.
import argparse
import os

import numpy as np
from PIL import Image

N = 512


def periodic_noise(rng, sx, sy=None, n=N):
    """Ruido periodico (tileable) filtrado en frecuencia. sx/sy = longitud de onda aprox en px por eje."""
    sy = sx if sy is None else sy
    white = rng.standard_normal((n, n))
    fy = np.fft.fftfreq(n)[:, None]
    fx = np.fft.fftfreq(n)[None, :]
    filt = np.exp(-((fx * sx) ** 2 + (fy * sy) ** 2) * 4.0)
    out = np.real(np.fft.ifft2(np.fft.fft2(white) * filt))
    out -= out.mean()
    return out / (out.std() + 1e-9)


def fbm(rng, base, octaves=4, aniso=1.0):
    acc = np.zeros((N, N))
    amp, total = 1.0, 0.0
    for i in range(octaves):
        s = base / (2 ** i)
        acc += amp * periodic_noise(rng, s, s * aniso)
        total += amp
        amp *= 0.5
    return acc / total


def coords():
    y, x = np.mgrid[0:N, 0:N].astype(np.float64)
    return x / N, y / N


def warp_sample(img, dx, dy):
    """Muestrea img desplazado (en px), con wrap: sigue siendo tileable."""
    y, x = np.mgrid[0:N, 0:N]
    xs = (x + dx).astype(int) % N
    ys = (y + dy).astype(int) % N
    return img[ys, xs]


def painterly(v, levels=7, mix=0.35):
    q = np.round(v * levels) / levels
    return v * (1 - mix) + q * mix


def finish(v, mean=0.85, spread=0.09, lo=0.55, hi=1.0):
    """Normaliza a la media y desvio pedidos y recorta: controla cuanto oscurece el detalle."""
    v = (v - v.mean()) / (v.std() + 1e-9)
    v = mean + v * spread
    return np.clip(painterly(np.clip(v, lo, hi)), lo, hi)


def wood_grain(rng, rings=9, warp=0.6):
    """Vetas a lo largo de Y: anillos (sin en X) deformados por ruido de baja frecuencia estirado en Y."""
    x, y = coords()
    w = fbm(rng, 160, 3, aniso=4.0) * warp + fbm(rng, 40, 2, aniso=6.0) * 0.08
    phase = rings * (x + w * 0.12)
    ring = 0.5 + 0.5 * np.sin(2 * np.pi * phase)
    lines = np.power(ring, 6.0)                       # lineas finas oscuras (madera tardia)
    fibers = periodic_noise(rng, 2.0, 90.0) * 0.35    # fibras largas en Y
    tone = fbm(rng, 200, 2) * 0.5
    return -lines * 1.4 - ring * 0.4 + fibers + tone


def gen_wood(rng):
    return finish(wood_grain(rng), mean=0.84, spread=0.08)


def gen_planks(rng):
    """4 tablones verticales con juntas, cabezas de tabla y clavos."""
    out = np.zeros((N, N))
    w = N // 4
    for i in range(4):
        g = finish(wood_grain(rng, rings=rng.integers(5, 9)), mean=0.84 + rng.uniform(-0.05, 0.05), spread=0.07)
        out[:, i * w:(i + 1) * w] = g[:, i * w:(i + 1) * w]
        cut = int(rng.integers(40, N - 40))
        out[cut - 1:cut + 2, i * w:(i + 1) * w] = 0.5
        for cy in (cut - 9, cut + 9):
            for cx in (i * w + 16, (i + 1) * w - 16):
                out[cy - 2:cy + 2, cx - 2:cx + 2] = 0.55
    for i in range(4):                                # juntas verticales (con wrap en el borde 0)
        x0 = i * w
        out[:, (x0 - 1) % N] = 0.5
        out[:, x0] = 0.48
        out[:, x0 + 1] = 0.6
    return out


def voronoi(rng, cells, jitter=0.85):
    """F1, F2 e id de celda con distancias toroidales."""
    g = int(np.sqrt(cells))
    pts = []
    for j in range(g):
        for i in range(g):
            pts.append(((i + 0.5 + rng.uniform(-0.5, 0.5) * jitter) / g, (j + 0.5 + rng.uniform(-0.5, 0.5) * jitter) / g))
    pts = np.array(pts)
    x, y = coords()
    f1 = np.full((N, N), 9.0)
    f2 = np.full((N, N), 9.0)
    idx = np.zeros((N, N), dtype=int)
    for k, (px, py) in enumerate(pts):
        dx = np.abs(x - px); dx = np.minimum(dx, 1 - dx)
        dy = np.abs(y - py); dy = np.minimum(dy, 1 - dy)
        d = np.sqrt(dx * dx + dy * dy)
        closer = d < f1
        f2 = np.where(closer, f1, np.minimum(f2, d))
        idx = np.where(closer, k, idx)
        f1 = np.where(closer, d, f1)
    return f1, f2, idx, len(pts)


def gen_stone(rng):
    f1, f2, idx, n = voronoi(rng, 16, 0.9)
    edge = (f2 - f1) * N                              # distancia al borde en px
    shade = rng.uniform(-1, 1, n)[idx] * 0.9
    body = fbm(rng, 90, 3) * 0.6 + shade
    bevel = np.clip(edge / 14.0, 0, 1)                # borde redondeado: mas oscuro cerca de la junta
    v = body + bevel * 1.2
    v = finish(v, mean=0.86, spread=0.08)
    mortar = np.clip((edge - 2.0) / 2.5, 0, 1)
    return v * mortar + 0.55 * (1 - mortar)


def gen_plaster(rng):
    v = fbm(rng, 220, 3) * 1.0 + periodic_noise(rng, 3) * 0.25
    stains = np.clip(periodic_noise(rng, 60) - 1.6, 0, None) * 2.5
    return finish(v - stains, mean=0.88, spread=0.06)


def gen_cloth(rng):
    x, y = coords()
    threads = 64
    warp_t = 0.5 + 0.5 * np.sin(2 * np.pi * threads * x)
    weft_t = 0.5 + 0.5 * np.sin(2 * np.pi * threads * y)
    checker = np.sign(np.sin(np.pi * threads * x) * np.sin(np.pi * threads * y))
    weave = np.where(checker > 0, warp_t, weft_t)
    v = weave * 0.8 + fbm(rng, 150, 2) * 0.8 + periodic_noise(rng, 2.0, 40) * 0.2
    return finish(v, mean=0.87, spread=0.06)


def gen_paper(rng):
    v = fbm(rng, 120, 3) * 0.6 + periodic_noise(rng, 1.5) * 0.25
    for _ in range(3):                                 # fibras sueltas en direcciones varias
        a, b = rng.uniform(1.5, 3), rng.uniform(25, 60)
        v += periodic_noise(rng, a, b) * 0.12 + periodic_noise(rng, b, a) * 0.12
    return finish(v, mean=0.92, spread=0.035, lo=0.75)


def gen_rawwood(rng):
    """Interior de una pieza rota: fibras largas claras con astillas oscuras."""
    fibers = periodic_noise(rng, 1.5, 120) * 1.0 + periodic_noise(rng, 4, 200) * 0.6
    splinters = np.clip(periodic_noise(rng, 3, 60) - 1.8, 0, None) * 3.0
    return finish(fibers - splinters, mean=0.9, spread=0.07)


def gen_metal(rng):
    f1, _, _, _ = voronoi(rng, 81, 1.0)
    dimples = 1 - np.clip(f1 * 9 * 1.0, 0, 1) ** 2
    v = -dimples * 0.6 + fbm(rng, 100, 2) * 0.6 + periodic_noise(rng, 1.5) * 0.15
    return finish(v, mean=0.86, spread=0.05)


PALETTE = [
    ["8F6138", "5C3B24", "AD804D", "C9A06A", "6E4A2E", "3E2A1C", "D8B98A", "9C7A55"],   # maderas
    ["F2E6C4", "E8D9B5", "BFB5A3", "8E8A80", "6B675F", "4A4744", "D9CBB0", "A89C88"],   # piedra / revoque
    ["DBA83F", "B8862F", "7A7A80", "2E2E33", "B83D47", "3D66B3", "6E8F6A", "7A5C9E"],   # metales / acentos
    ["1E2433", "2D4A6B", "FBF7EE", "F5EBD3", "5E8A4A", "3F6B3A", "9BB86A", "E07A3C"],   # tinta / papel / naturaleza
]


def gen_palette_atlas():
    """8x4 casillas de 32x64 con degrade vertical (+15% arriba, -15% abajo)."""
    img = np.zeros((256, 256, 3))
    grad = np.linspace(1.15, 0.85, 64)
    for r, row in enumerate(PALETTE):
        for c, hx in enumerate(row):
            rgb = np.array([int(hx[i:i + 2], 16) for i in (0, 2, 4)]) / 255.0
            img[r * 64:(r + 1) * 64, c * 32:(c + 1) * 32, :] = np.clip(rgb[None, :] * grad[:, None], 0, 1)[:, None, :]
    return img


def save_l(path, v):
    Image.fromarray(np.uint8(np.clip(v, 0, 1) * 255), "L").save(path)
    print(f"{os.path.basename(path)}: media={v.mean():.3f} min={v.min():.3f} max={v.max():.3f}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("out")
    out = ap.parse_args().out
    os.makedirs(out, exist_ok=True)
    gens = {"wood": gen_wood, "planks": gen_planks, "stone": gen_stone, "plaster": gen_plaster,
            "cloth": gen_cloth, "paper": gen_paper, "rawwood": gen_rawwood, "metal": gen_metal}
    for seed, (name, fn) in enumerate(gens.items()):
        save_l(os.path.join(out, f"tex_detail_{name}.png"), fn(np.random.default_rng(100 + seed)))
    pal = gen_palette_atlas()
    Image.fromarray(np.uint8(pal * 255), "RGB").save(os.path.join(out, "tex_palette_atlas.png"))
    print("tex_palette_atlas.png: 8x4 casillas")


if __name__ == "__main__":
    main()
