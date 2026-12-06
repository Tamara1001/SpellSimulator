# Convierte texturas fotograficas CC0 (Poly Haven, Tools/Art/source/polyhaven) en texturas de detalle estilizadas:
# gris, sin la luz de la foto (se divide por un desenfoque grande), suavizado "pintado" y normalizado al mismo rango
# que las procedurales (gen_detail_textures.finish). Todo con desenfoques periodicos: sigue siendo tileable.
# Uso: python Tools/Art/stylize_photo_textures.py <carpeta_salida>
import argparse
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

sys.path.insert(0, os.path.dirname(__file__))
from gen_detail_textures import finish  # noqa: E402

SRC = os.path.join(os.path.dirname(__file__), "source", "polyhaven")
N = 512

# nombre de salida -> (asset de Poly Haven, media, desvio, rotar 90 para que la veta vaya en Y)
RECIPES = {
    "wood": ("fine_grained_wood", 0.84, 0.08, False),
    "planks": ("oak_wood_planks", 0.83, 0.09, True),
    "planks_b": ("plank_flooring_02", 0.83, 0.09, True),
    "stone": ("castle_brick_01", 0.85, 0.09, False),
    "stone_b": ("plaster_stone_wall_01", 0.85, 0.09, False),
    "plaster": ("white_plaster_rough_01", 0.88, 0.06, False),
    "plaster_b": ("clay_plaster", 0.88, 0.06, False),
    "cloth": ("rough_linen", 0.87, 0.06, False),
    "rawwood": ("rough_wood", 0.89, 0.08, False),
    "metal": ("metal_plate", 0.86, 0.06, False),
}


def blur_periodic(v, sigma):
    n = v.shape[0]
    f = np.fft.fftfreq(n)
    g = np.exp(-2 * (np.pi * sigma) ** 2 * (f[:, None] ** 2 + f[None, :] ** 2))
    return np.real(np.fft.ifft2(np.fft.fft2(v) * g))


def median_periodic(v, size=5):
    pad = size
    tiled = np.pad(v, pad, mode="wrap")
    img = Image.fromarray(np.uint8(np.clip(tiled, 0, 1) * 255), "L").filter(ImageFilter.MedianFilter(size))
    return (np.asarray(img, dtype=np.float64) / 255.0)[pad:-pad, pad:-pad]


def stylize(path, mean, spread, rotate):
    im = Image.open(path).convert("L").resize((N, N), Image.LANCZOS)
    if rotate:
        im = im.rotate(90)
    v = np.asarray(im, dtype=np.float64) / 255.0
    v = v / (blur_periodic(v, 40) + 1e-3)          # saca la luz/sombra grande de la foto
    v = (v - v.min()) / (v.max() - v.min() + 1e-9)
    v = median_periodic(v, 5)                      # borra el ruido fotografico, deja las formas
    v = 0.7 * v + 0.3 * blur_periodic(v, 1.5)
    return finish(v, mean=mean, spread=spread)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("out")
    out = ap.parse_args().out
    os.makedirs(out, exist_ok=True)
    for name, (asset, mean, spread, rot) in RECIPES.items():
        src = os.path.join(SRC, f"{asset}_diff_1k.jpg")
        if not os.path.exists(src):
            print(f"falta {src}")
            continue
        v = stylize(src, mean, spread, rot)
        Image.fromarray(np.uint8(v * 255), "L").save(os.path.join(out, f"tex_detail_{name}.png"))
        print(f"tex_detail_{name}.png <- {asset}: media={v.mean():.3f}")


if __name__ == "__main__":
    main()
