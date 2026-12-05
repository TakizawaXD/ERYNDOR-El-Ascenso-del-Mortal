# ERYNDOR 1.0.6: Los castillos oscuros

Notas de la versión 1.0.6 (cambios desde la 1.0.5). Este texto sirve tal cual para la Release de GitHub.

## Mundo

- **Diez castillos oscuros**, uno por reino:
  - Son más grandes y siniestros, con cadenas, jaulas, restos macabros y antorchas que tiemblan.
  - Tienen atmósfera propia:
    - Una viñeta negra que respira y que se tiñe de rojo cerca del señor del castillo.
    - Sonidos lejanos: gotas, cadenas, puertas, lamentos, susurros y temblores con polvo.
    - Un fondo sonoro de mazmorra y su propia música.
- **Jefes de cueva**: las ocho cuevas terminan en un jefe de verdad.
  - Tienen nombre, barra de jefe, dos fases de furia y llaman a los suyos.
  - Al caer dejan un cuerpo con botín rico y un cofre.
- **La Fortaleza de Valgrimm**, una ciudad amurallada en el norte helado:
  - El castillo de la reina, una plaza con hoguera y mercado, y casas con interior.
  - Las montañas de nieve son ahora estanques helados, ventisqueros, cristales de hielo y muñecos de nieve.
- **Agua viva**: el mar, los ríos y los lagos se mueven. Los muelles, puentes y barcos pintados encima no se mueven.
- **Huellas**: el héroe, los enemigos, los vecinos y los animales dejan pisadas en la arena, la nieve, el barro y la ceniza. Tras pisar sangre, las siguientes pisadas salen rojas.
- **Jabalíes** en el Bosque del Oeste, con arte y sonidos propios. Pastan, bufan para avisar y embisten; dejan carne, cuero y colmillo.

## Combate

- **Una rodada de verdad**: los diez héroes se hacen bola, dan una vuelta completa y se levantan.
- **Sangre**:
  - Los golpes salpican píxeles que caen y manchan el suelo.
  - Los limos sangran verde y las criaturas de fuego, brasas.
  - Esqueletos, liches, espectros y gólems no sangran.
- **Tu alma**:
  - Al caer, todo lo que llevabas (monedas y bolsa) se queda con tu alma donde caíste.
  - Para recuperarlo hay que vencerla. Es tu héroe, con su clase, su vida y su daño, pero más rápido y astuto: bloquea, esquiva y contraataca.
  - Si caes otra vez antes de vencerla, lo que guardaba se pierde.
- **El Lich Pestilente y el veneno**:
  - Lanza calaveras de plaga y de fuego, y deja charcos de miasma.
  - El veneno quita vida cada segundo, pero nunca mata: te deja con 1 de vida.
  - Cualquier curación lo cura.
- **Nuevos enemigos**: el Lich de la Plaga y el Espectro fuego fatuo.
- **Trofeos de cada enemigo**:
  - Hueso, oreja de goblin, ala de murciélago, piel de lobo, cuernos de diablillo y de demonio, ectoplasma, filacteria, página prohibida y corazón de escarcha.
  - Recetas nuevas: la piel de lobo da cuero y el cuerno de demonio da ceniza.

## En línea

- **Invitar a tu mundo** con tu código de amigo, con el panel cooperativo rediseñado.
- **En línea no se pausa el juego**. El menú de pausa, rediseñado, muestra:
  - si estás en pausa o en línea y cuántos aventureros hay,
  - los logros,
  - tu código de amigo.
- En el inicio de sesión del juego ya se puede escribir `@` (AltGr) y los campos están alineados.

## Interfaz

- **Botón «Donar»** en el menú de pausa. Explica por qué donar y abre PayPal; no da ninguna ventaja en el juego.
- **Mapa nuevo**:
  - De lejos muestra el mapa pintado y de cerca el mundo real, con sus casas, torres y árboles.
  - Tiene iconos de píxel para cuevas, jefes y lugares.
  - Las cuevas tienen siempre su mapa real.
- **Teclado del móvil** para los campos de texto del juego.

## Rendimiento

- **Hasta 120 fps**, con la opción **«FPS máx»** en Opciones (60, 120, 144 o sin límite; 120 por defecto).
  - Si la pantalla va justo a esa frecuencia, se sincroniza con ella (vSync).
  - Los chequeos que solo hacen falta unas veces por segundo no cuestan el doble a más fps.
- **F3** muestra los fps, el peor fotograma, los enemigos despiertos y las recolecciones de basura.

## Android

- **Icono propio para el APK**: un icono adaptable (cielo nocturno con luna y el caballero) y otro completo con marco dorado.
- Las versiones de Android avisan de la actualización y descargan el `.apk`. Instalarlo encima conserva las partidas.

## Para el equipo

- `Docs/Bases_microtransacciones.md` recoge las bases de diseño para una tienda cosmética futura, que **no** está en el juego.
- Herramientas nuevas:
  - `Tools/GameGen/castles.py`, `Tools/ArtGen2/castle_dark_art.py`, `Tools/GameGen/snow_kingdom.py`
  - `Tools/CharAnim/real_roll.py`, `Tools/AppIcon/android_icon.py`
