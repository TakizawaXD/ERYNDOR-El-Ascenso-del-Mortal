# ERYNDOR 1.0.7: arreglo de la carga de partidas

Notas de la versión 1.0.7 (cambios desde la 1.0.6). Este texto sirve tal cual para la Release de GitHub.

## Arreglado

- **El juego ya no se cierra al pulsar «Continuar» o al abrir una partida.** En la 1.0.6, el mundo no se podía cargar
  por un error en las trampas de los castillos oscuros.

Tus partidas se conservan al actualizar.

## Para el equipo

- Causa: varios `MonoBehaviour` compartían un mismo `.cs` (`CastleRooms.cs`, `CastleTraps.cs`). En el editor funcionan,
  pero la escena los guarda sin script (`m_Script: {fileID: N}` sin `guid`) y el juego compilado falla al leer `level1`
  con `The file ... is corrupted! [Position out of bounds!]`.
- Arreglo: cada componente está en su propio archivo con el mismo nombre que la clase, y se repararon las 4.856
  referencias de `World.unity`.
- `ReleaseBuilder` revisa las escenas antes de compilar y no compila si encuentra componentes sin script.
- Regla: **un `MonoBehaviour` que se guarde en una escena o prefab debe estar en un archivo con su mismo nombre.**
