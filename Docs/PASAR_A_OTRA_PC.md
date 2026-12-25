---
tags: [doc]
---
# Pasar el desarrollo a otra PC

1. Instalar Git, Unity Hub y el Editor **6000.3.14f1** con los módulos Android (OpenJDK, SDK y NDK) y Windows. Para los modelos, Blender; para las herramientas, Node.
2. Clonar el repo y pasar a la rama `pc2` (la última; `main` queda igual en cada entrega).
3. Abrir el proyecto con Unity Hub. La primera vez tarda: arma `Library` de cero.
4. En la primera apertura, correr los tests EditMode y mirar [`handoff_pc2/PC1_PENDIENTE.md`](handoff_pc2/PC1_PENDIENTE.md): ahí está lo que falta probar y si hay que regenerar el mapa.

## Lo que git no lleva (copiar a mano si hace falta)
- `Logs/`: notas y parches de tandas ya integradas. Lo que se reutiliza está en `Tools/Offline` y `Tools/Auditoria`.
- `Assets/_Recovery`: dos copias automáticas de escena del 9/12 (28 MB). Se puede borrar si no falta nada en la escena.
- La clave de firma del APK, si se usa una propia. No subirla nunca: el repo es público.
- Las memorias de Claude (en la carpeta de Claude del usuario de Windows) y los inicios de sesión (GitHub, Unity, itch, Meta).

## Herramientas
| Carpeta | Para qué |
|---|---|
| `Tools/Offline` | Compilar y correr tests puros sin abrir Unity |
| `Tools/Auditoria` | Medir modelos, escena y mallas |
| `Tools/medir_textos.mjs` | Buscar textos que se salen de su cartel |
| `Tools/Promo` | Rehacer el material de itch.io |
| `Tools/Blender`, `Tools/Art`, `Tools/Audio`, `Tools/Icons` | Rehacer los assets |
