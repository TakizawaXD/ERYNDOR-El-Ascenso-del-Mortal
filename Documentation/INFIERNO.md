# El Infierno (ERYNDOR)

## Cómo se llega
1. Al morir, cada jefe de la Tierra deja su **alma**: El Invocador, Gorgrak, la Madre de Sangre y el Coloso de Escarcha (4 almas).
2. Tras el sello del Monte Ceniza (que se abre al derrotar a Gorgrak y a la Madre de Sangre) está el **altar de obsidiana**, donde antes esperaba el Señor Demonio.
3. Con las 4 almas, pulsa E dos veces en el altar: se abre la **Puerta del Infierno**. Después se puede ir y volver cuando quieras (el portal azul de la entrada lleva de vuelta).
4. Misiones principales: *Las almas de los jefes* → *La puerta del Infierno* → *El Diablo*. Derrotar al Diablo termina la historia.

## Qué hay dentro (todo en `Assets/Game/Scripts/World/HellDimension.cs`)
- Mundo de 180×130 casillas generado como la Tierra (`Tools/GameGen/hell_world.py` → `Assets/Game/Resources/Hell.txt`), con siete regiones, montañas de obsidiana, ríos y lagos de lava y caminos. El suelo está pintado (`Tools/ArtGen2/paint_hell.py` → `Art/World/Hell/Ground`) sobre una capa de lava animada. Se construye al entrar, al este del mapa principal.
- **Mapa vivo**:
  - ríos de lava animados;
  - charcos de lava que crecen y menguan;
  - un puente de piedra que se hunde en la lava y vuelve a salir, con 3 s de aviso;
  - chorros de fuego por ciclos (la boquilla brilla antes de disparar);
  - meteoritos que marcan el suelo en rojo antes de caer;
  - temblores, brasas que suben, ceniza que cae y un cielo rojo que late.
- **Daño de fuego**: la lava, los chorros, los meteoritos y cada golpe de una criatura del infierno te prenden fuego (`Burning.cs`). La *poción ignífuga* (ceniza ×2 + cristal + frasco) reduce el fuego a la mitad durante 3 minutos.
- **Enemigos inteligentes** (`HellBrain.cs`):
  - nunca pisan la lava;
  - el primero que te ve avisa a toda la legión;
  - se turnan para atacar y te rodean;
  - los heridos vuelven a los altares de fuego a curarse;
  - el Diablo entra en furia a mitad de vida y llama a su guardia.
- **Música**: rock (`music_hell_loop.wav`, 150 BPM) y la pieza del Diablo (`music_boss_D_loop.wav`, 172 BPM, doble bombo y solo). Generadas con `Tools/GameGen/rock.py`.
- **Arte del suelo, la lava y las agujas de obsidiana**: generado con `Tools/ArtGen2/hell.py`.

## El Lich Infernal
Variante del Lich al rojo vivo (paleta «Inferno», generada por `lichpack.py` desde la de Brasas). Hay tres en el Infierno: en los Ríos de Fuego, en la Ciudadela Negra y en el camino al trono.
- Patrón `inferno` de BossBrain, con 1,6 s entre hechizos: abanicos, espirales, ráfagas y meteoritos de fuego.
- Invoca sin parar hasta 5 criaturas de fuego: limo de lava, calavera de fuego, murciélago infernal y gólem de llamas.
- Lleva barra de jefe, pero no es un hito: no tiene bandera y vuelve en cada visita.

## Piedras de retorno y mazmorras
- **Piedras de retorno** (una por región): se despiertan con E y luego te llevan a la Tierra; el altar del Monte Ceniza te devuelve a la última que usaste.
- **Tres mazmorras** en una franja al este del mapa, como el subsuelo de la Tierra:
  - La Forja del Abismo, desde los Campos de Ceniza (jefe: el Gólem del Horno);
  - Las Cámaras del Brujo, desde el Bosque Calcinado (jefe: el Archibrujo);
  - El Laberinto del Minotauro, desde la Ciudadela Negra (jefe: el Minotauro del Abismo).
- Dentro, el calor quema cada 3 s (cada 6 s con poción ignífuga). Hay cofres con brasas y pociones, y no hay altares de curación.

## Sprites (Tiny RPG Character Asset Pack 02)
Importados con `python Tools/CharAnim/tinypack2.py`:

| Personaje del pack | En el juego | Papel |
|---|---|---|
| Demon_A | ImpBlade | diablillo rápido |
| Demon_B | ImpCrossbow | ballestero |
| Demon_C | ImpTrident | diablillo del tridente |
| Demon_D | DemonAxe | verdugo pesado |
| Demon_E | DemonGreat | gran demonio alado |
| Demoness_A | Demon | demonesa de la guadaña |
| Demoness_B | DemonQueen | reina demonio (maga) |
| Flame Golem | DemonAsh | gólem de llamas |
| Ghostfire | DemonWraith | calavera de fuego |
| Hellbat / Hellhound | HellBat / Hellhound | murciélago y can infernal |
| Black Knight_A / _B | HellKnightSpear / HellKnightShield | caballeros negros |
| Blood Monster_A / _B | HellBlood / HellBloodFlyer | sangre infernal, fauces aladas |
| Eyeball Monster | HellEye | ojo del abismo (a distancia) |
| Lava Slime | LavaSlime | limo de lava |
| Minotaur | HellMinotaur | minotauro infernal (embiste) |
| Warlock | HellWarlock | brujo infernal |
| **Black Knight_C** | **HellDevil** | **EL DIABLO**, a 2,2× de tamaño |

## Jefes de mazmorra (AW Lich King)
Importados con `python Tools/CharAnim/lichpack.py`. Cada uno tiene su propia arena:

| Lich | Dónde |
|---|---|
| El Rey Sepultado (Alma) | catacumbas, frente al trono |
| El Lich de Escarcha | Caverna de Hielo Eterno |
| El Lich de Brasas | Grieta de Magma |
| El Lich de Sangre | Tumbas bajo la Arena |
