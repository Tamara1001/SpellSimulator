# Página de itch de Glyph Atelier

- [PAGINA.md](PAGINA.md): qué poner en cada campo, descripciones para pegar, colores, orden de carga y lo que falta.
- [SUBIR.md](SUBIR.md): subir las builds con butler.

| Archivo | Medida | Uso |
|---|---|---|
| `GlyphAtelier_Portada_Animada_630x500.gif` | 630 × 500 | Cover image. El primer cuadro es la portada completa |
| `portada_630x500.png` | 630 × 500 | La misma portada, fija (copia de `GlyphAtelier_Portada_630x500.png`) |
| `banner_960.png` | 960 × 300 | Encabezado de la página |
| `hero_1920x1080.png` | 1920 × 1080 | Devlog, prensa, tráiler |
| `social_1200x630.png` | 1200 × 630 | Enlaces y redes |
| `logo.png` | 1040 × 800 | Logo transparente |
| `favicon_32/64/256.png` | 32, 64, 256 | Ícono |
| `fondo_pagina.png` | 512 × 512 | Fondo de la página, repetido |
| `fondo_embed.png` | 1280 × 720 | Detrás del juego embebido |
| `capturas/` | 1280 × 720 | Capturas del juego, numeradas en orden |

## Rehacer las imágenes

Hace falta Node.js (probado con la 26). La primera vez, desde `Docs/Itch/_script/`: `npm ci`. Después:

- **La portada**, animada y fija, desde `Docs/Itch/_script/`: `node portada_gif.cjs`. Usa `Docs/Capturas/arte_a1c_exterior_lejos.png` (la torre)
  y los logos de `Assets/_Project`. Los colores, los tiempos y las chispas se cambian en `portada_gif.cjs`. itch acepta portadas de hasta 3 MB.
- **Todo lo demás**, desde la raíz del repo: `node Tools/Promo/armar_itch.cjs`. Una sola pieza: `node Tools/Promo/armar_itch.cjs hero`.
  Las capturas y la foto de base se eligen al principio del script.
