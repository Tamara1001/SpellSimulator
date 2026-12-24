# Portada de itch de Glyph Atelier

| Archivo | Uso en itch |
|---|---|
| `GlyphAtelier_Portada_Animada_630x500.gif` | Edit game → **Cover image**. El primer cuadro es la portada completa. |
| `GlyphAtelier_Portada_630x500.png` | La misma portada, fija. |

## Rehacerla

Hace falta Node.js (probado con la 26). Desde `Docs/Itch/_script/`:

```
npm ci
node portada_gif.cjs
```

Usa `Docs/Capturas/arte_a1c_exterior_lejos.png` (la torre) y los logos de `Assets/_Project`. Los colores, los tiempos y las chispas se cambian en `portada_gif.cjs`. itch acepta portadas de hasta 3 MB.
