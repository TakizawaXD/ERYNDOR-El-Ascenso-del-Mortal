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

## Android

En Android el juego también busca la versión nueva al abrirse, pero **no puede reemplazarse solo**: Android no deja que
una app se instale a sí misma fuera de Google Play. Si hay una versión nueva:

1. Aparece el aviso «v1.0.5 > v1.0.6 · Descárgala e instálala encima: tus partidas se conservan».
2. Al aceptar, se abre la descarga del `.apk` de la Release.
3. El jugador pulsa **Instalar** y la nueva versión queda encima de la vieja, con sus partidas.

Para publicarla:

1. `Tools → Release → Compilar Android (.apk para móviles)`. El compilador:
   - pone el `bundleVersionCode` a partir de la versión (1.0.6 → 10006, que tiene que crecer siempre);
   - aplica el icono de `Assets/Game/Icon/` (adaptable y completo);
   - genera `Builds/ERYNDOR-v1.0.6-Android.apk`.
2. Sube ese `.apk` a la **misma Release** que el zip de Windows. El nombre tiene que terminar en `-Android.apk`.

**Importante:** firma siempre con el **mismo keystore** (*Project Settings → Player → Android → Publishing Settings*).
Si una versión se firma con otra clave, por ejemplo la de depuración de otro PC, Android no la deja instalar encima de
la anterior. El jugador tendría que desinstalar la vieja y perdería las partidas locales; las de la nube se conservan.

Para que las actualizaciones sean automáticas de verdad, habría que publicar en Google Play: una cuenta de desarrollador
y compilar `.aab` en lugar de `.apk`.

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
