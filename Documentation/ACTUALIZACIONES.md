# Actualizaciones automáticas

Cada vez que se abre el juego (versión de Windows), comprueba si hay una versión más nueva en las
**Releases de GitHub** del repositorio
[TakizawaXD/ERYNDOR-El-Ascenso-del-Mortal](https://github.com/TakizawaXD/ERYNDOR-El-Ascenso-del-Mortal/releases).

Si la hay:

1. Aparece el aviso **«¡Nueva versión disponible!  v1.0.0 → v1.1.0»** en el menú principal.
2. El juego descarga la actualización (con barra de progreso) y comprueba que el archivo esté completo.
3. Se cierra, copia los archivos nuevos encima de los viejos y **se vuelve a abrir solo** en la nueva versión.

Las partidas guardadas no se tocan (están en la carpeta de datos del usuario, no en la del juego).
Sin internet, o si algo falla, el juego sigue normal con la versión que tiene.

## Cómo publicar una versión nueva

1. **Subir la versión** en Unity: `Tools → Release → Versión: subir parche / menor / mayor`
   (o a mano en *Project Settings → Player → Version*, siempre con formato `1.2.3`).
2. **Compilar**: `Tools → Release → Compilar Windows (.exe + zip para GitHub)`.
   Genera:
   - `ERYNDOR/ERYNDOR.exe` (en la carpeta raíz del proyecto) — el juego listo para jugar o probar.
   - `Builds/ERYNDOR-v1.2.3-Windows.zip` — el archivo que se sube a GitHub.
3. **Crear la Release en GitHub**: *Releases → Draft a new release*
   - Etiqueta (tag): **`v1.2.3`** — la misma versión que pusiste en Unity, con `v` delante.
   - Adjunta el archivo **`ERYNDOR-v1.2.3-Windows.zip`** (el nombre debe terminar en `-Windows.zip`).
   - Pulsa **Publish release** (no la marques como *pre-release*, esas se ignoran).

A partir de ese momento, todos los jugadores que abran una versión anterior se actualizarán.

## Reglas importantes

- La versión del tag tiene que ser **mayor** que la del juego instalado; si es igual o menor, no pasa nada.
- No cambies el nombre del ejecutable (`ERYNDOR.exe`) ni el *Product Name* entre versiones:
  el actualizador reemplaza los archivos en la misma carpeta y el nombre del producto decide dónde se guardan las partidas.
- El juego tiene que estar en una carpeta donde el usuario pueda escribir (Escritorio, Documentos, `C:\Juegos`…),
  no en `C:\Program Files`.
- Si una actualización falla, hay un registro en `%TEMP%\ERYNDOR_update\update.log`.

## Archivos

| Archivo | Qué hace |
|---|---|
| `Assets/Game/Scripts/Core/GameUpdater.cs` | Consulta GitHub, compara versiones, descarga, verifica y lanza la instalación. |
| `Assets/Game/Scripts/UI/UpdateNotice.cs` | Versión en la esquina del menú y el aviso con la barra de progreso. |
| `Assets/Game/Editor/ReleaseBuilder.cs` | Menú `Tools → Release`: subir versión y compilar el .exe + zip. |
| `Assets/Game/Tests/UpdaterTests.cs` | Tests de la comparación de versiones. |
