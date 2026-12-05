<p align="center">
  <img src="Documentation/readme/banner.png" alt="Eryndor: El Ascenso del Mortal" width="100%">
</p>

<h1 align="center">Eryndor: El Ascenso del Mortal</h1>

<p align="center">
  Action-RPG de mundo abierto en pixel art con vista superior.<br>
  Unity 6 (6000.6.4f1) · 2D · C# · herramientas de contenido en Python<br>
  Creado por <b>AndresTaki</b> y <b>Etho</b>
</p>

<p align="center">
  <b>Versión 1.0.6</b> · <a href="https://eryndor-mu.vercel.app">Descargar el juego</a> ·
  <a href="https://github.com/TakizawaXD/ERYNDOR-El-Ascenso-del-Mortal/releases">Releases</a> ·
  <a href="#novedades-de-la-106">Novedades</a>
</p>

---

## Índice

- [Novedades de la 1.0.6](#novedades-de-la-106)
- [De la 1.0.3 a la 1.0.5](#de-la-103-a-la-105)
- [Novedades tras la 1.0.2](#novedades-tras-la-102)
- [Novedades de la 1.0.2](#novedades-de-la-102)
1. [Resumen](#1-resumen)
2. [Requisitos y puesta en marcha](#2-requisitos-y-puesta-en-marcha)
3. [Controles](#3-controles)
4. [El mundo](#4-el-mundo)
5. [Ciudades](#5-ciudades)
6. [El subsuelo: cuevas y catacumbas](#6-el-subsuelo-cuevas-y-catacumbas)
7. [Clases y progresión](#7-clases-y-progresión)
8. [Combate](#8-combate)
9. [Inteligencia artificial de los enemigos](#9-inteligencia-artificial-de-los-enemigos)
10. [Población dinámica y amenaza](#10-población-dinámica-y-amenaza)
11. [Jefes](#11-jefes)
12. [Catálogo de enemigos](#12-catálogo-de-enemigos)
- [El Infierno](#el-infierno)
- [Oficios: tala, construcción, desgaste y encargos](#oficios-tala-construcción-desgaste-y-encargos)
13. [Día, noche, clima y atmósfera](#13-día-noche-clima-y-atmósfera)
14. [Audio](#14-audio)
15. [Guardado y persistencia](#15-guardado-y-persistencia)
16. [Arquitectura técnica](#16-arquitectura-técnica)
17. [Generación de contenido](#17-generación-de-contenido)
18. [Animación y sprites](#18-animación-y-sprites)
19. [Control de calidad](#19-control-de-calidad)
20. [Estructura del repositorio](#20-estructura-del-repositorio)
21. [Estado del proyecto y limitaciones](#21-estado-del-proyecto-y-limitaciones)
22. [Créditos](#22-créditos)

---

## Novedades de la 1.0.6

**Los castillos oscuros.** Cambios desde la 1.0.5. Las notas completas, listas para la Release de GitHub, están en
[Documentation/NOTAS_1.0.6.md](Documentation/NOTAS_1.0.6.md).

**Mundo**
- **Diez castillos oscuros**, uno por reino:
  - Más grandes y macabros.
  - Con atmósfera propia: una viñeta que respira y se vuelve roja cerca del señor del castillo, sonidos lejanos de mazmorra (gotas, cadenas, puertas, susurros, temblores), un fondo sonoro y su propia música.
  - Código: `Tools/GameGen/castles.py`, `GameBuilder.Castles.cs`, `World/Castle/DungeonAtmosphere.cs`.
- **Jefes de cueva** (`CaveBoss.cs`): cada una de las ocho cuevas acaba en un jefe con barra, dos fases de furia y refuerzos. Deja botín rico y un cofre.
- **La Fortaleza de Valgrimm** (`Tools/GameGen/snow_kingdom.py`): ciudad amurallada en la nieve. Las montañas que bloqueaban el paso pasan a ser estanques helados, ventisqueros y cristales.
- **Agua viva** (`WaterFx.cs` y el shader `WaterGround`) y **huellas** en arena, nieve, barro y ceniza, que salen rojas tras pisar sangre (`Footprints.cs`).
- **Jabalíes** en el Bosque del Oeste, con arte y sonidos propios.

**Combate**
- **Rodada de verdad**: las 260 hojas de «Roll» de los héroes se redibujaron como una vuelta completa (`Tools/CharAnim/real_roll.py`).
- **Sangre**: píxeles que caen y manchan el suelo. Verde en los limos y brasas en las criaturas de fuego.
- **Tu alma** (`HeroSoul.cs`):
  - Al caer, lo que llevabas se queda con tu alma y hay que vencerla para recuperarlo.
  - Es tu propio héroe, con tu clase, pero más rápido y astuto.
- **El Lich Pestilente** y el **veneno** (`Poison.cs`, `LichFx.cs`): el veneno nunca mata y cualquier curación lo cura.
- **Nuevos enemigos**: el Lich de la Plaga y el Espectro fuego fatuo.
- **Un trofeo propio por tipo de enemigo**, con recetas nuevas (piel de lobo → cuero, cuerno de demonio → ceniza).

**En línea**
- **Invitar a tu mundo** con el código de amigo.
- **En línea el juego no se pausa**. El menú de pausa, rediseñado, muestra el estado, los logros y el código de amigo.

**Interfaz**
- **Botón «Donar»** en la pausa (`UI/Donate.cs`): explica por qué donar y abre PayPal. No da ventajas.
- **Mapa nuevo** (`MapView.cs`, `MapIcons.cs`): de lejos el mapa pintado, de cerca el mundo real, con iconos de píxel.
- **Teclado del móvil** en los campos de texto (`MobileKeyboard.cs`).

**Rendimiento**
- **Hasta 120 fps** (`Core/FramePacing.cs`), con la opción **«FPS máx»** (60, 120, 144 o sin límite; 120 por defecto) y vSync cuando la pantalla va justo a esa frecuencia.
- Los chequeos periódicos se escalan con los fps (`FramePacing.Every`) para no costar el doble.
- El sueño de las criaturas lejanas se reparte por tiempo y no por fotogramas.
- **F3** muestra el medidor de fps.

**Android**
- **Icono propio del APK**, adaptable y completo (`Tools/AppIcon/android_icon.py` → `Assets/Game/Icon/`). `Tools → Release → Compilar Android` lo aplica solo.

**Web**
- La sección de novedades está al día.
- El texto de apoyo nombra a los dos creadores.

## De la 1.0.3 a la 1.0.5

- **1.0.3:**
  - Controles táctiles (joystick, botones y cruceta en menús; F10 los prueba en PC).
  - Actualizador y compilación preparados para Android.
  - Jefes con el triple de vida y la sala entera sellada.
  - Arreglo de tirones del minimapa y del autoguardado.
  - Botón «Reportar un error», que abre el correo con versión, sistema, héroe y lugar.
- **1.0.4:**
  - El actualizador ya no se bloquea.
  - El botín que cae detrás de una pared vuelve a tu alcance.
- **1.0.5:**
  - Cuentas y partidas en la nube (Supabase).
  - «Mi perfil» en la web.
  - Cadáveres saqueables con E.
  - 27 logros en 5 grupos.

## Novedades tras la 1.0.2

- **Árbol de habilidades por clase**, al estilo de una carta de constelaciones: tres ramas (Activas, Pasivas y Utilidad) y
  tres profundidades (Mesos desde el nivel 2, Termos desde el 10, Exos desde el 20), unos 30 nodos por clase. Se abre con **H**.
  Los puntos son escasos: uno cada 3 niveles y uno por cada jefe derrotado.
- **Habilidades activas en las teclas 1, 2 y 3**: cinco por clase (cargas, torbellinos, golpes sísmicos, saltos, lluvias de
  flechas, meteoros, novas, escudos, curaciones, ejecuciones…), con mejoras de elemento (fuego, hielo, sagrado, veneno) y de
  forma (más área, más duración, recarga más rápida, más daño, robo de vida).
- **Efectos de elemento** en golpes, saetas y flechas: las bolas de fuego arden y explotan, el hielo frena, la luz brilla en dorado.
- **Maná** para el Mago y la Sacerdotisa: saetas y habilidades cuestan maná. Se recupera con **pociones de maná** (fabricables
  en el campamento), el elixir y el descanso.
- **Atacar en movimiento cuesta aguante** en el cuerpo a cuerpo.
- **Nivel máximo 80**, con una curva de experiencia más larga y los enemigos dando más experiencia según tu nivel.
- **Atributos reequilibrados**: rinden menos a partir de 12 y de 24, la armadura nunca para más del 60% de un golpe, y se
  ganan menos puntos por nivel.
- **Jefes de mazmorra con patrón propio** (jaulas de hielo, muros de fuego, embestidas, orbes perseguidores, robo de vida…)
  y un **cofre del tesoro** aleatorio al vencerlos.
- **Herrerías por clase**: cada héroe solo ve lo que puede empuñar, en escalones de poder; 25 armas nuevas.
- **Personalización del héroe** (Pausa → Personalizar héroe): color por prenda con paleta y ajustes de tono, saturación y brillo.
- **Mapa interactivo**: cajas, barriles, vasijas, ataúdes, pilares y más se rompen y a veces sueltan materiales.
- **Mazmorras sin sobrepoblación**: lo que limpias se queda limpio hasta que descansas en una hoguera.
- **Música de jefe** propia para cada jefe, de estilo chiptune.

## Novedades de la 1.0.2

Cambios desde la 1.0.0.

**Historia y mundo**
- Los demonios ya no viven en la Tierra: sus 292 apariciones del mapa pasan a no muertos, caballeros caídos, calaveras
  ígneas, gólems de lava y otras criaturas, y ahora solo existen en el Infierno.
- Cada jefe de la Tierra deja su **alma** al caer. Con las cuatro, el altar de obsidiana del Monte Ceniza (donde esperaba el
  Señor Demonio) abre la **Puerta del Infierno**, donde el **Diablo** es el jefe final.
- **El Infierno**, una dimensión nueva y viva (ríos de lava, puente que se hunde, chorros de fuego, meteoritos, temblores),
  con daño de fuego, 20 criaturas nuevas con IA propia y música rock.
- **Cuatro jefes Lich** en las mazmorras: el Rey Sepultado en las catacumbas, y los Lich de Escarcha, de Brasas y de Sangre.
- 47 edificios con interior: a las 36 casas se suman los 2 molinos, el faro y las 8 torres de vigía. El molino de la Aldea
  del Valle ya no tapa el camino.

**Jugabilidad**
- **Tala y cantería:** se golpean árboles y rocas con el arma para sacar leña y piedra; la posada y las tiendas compran la leña.
- **Construcción (B):** fogatas, antorchas, vallas, muros, petates, baúles, mesas de trabajo y tiendas, guardadas en la partida.
- **Desgaste de armas visible y progresivo:** barra en el HUD, pérdida gradual de daño y defensa, avisos al mellarse.
- **Encargos de los vecinos** del tipo «mata X enemigos y vuelve», con un «!» o «?» sobre su cabeza.
- **IA de enemigos** con estrategia: se turnan para atacar, te rodean, flanquean por la espalda, se retiran heridos y
  **hablan entre ellos** mientras planean cómo matarte.
- Los enemigos crecen con el nivel del héroe: siempre van un paso por delante.
- Nerf de la Arquera: menos daño de flecha, menos crítico y la perforación baja de 2 a 1.

**Arte**
- Animaciones reales del *Tiny RPG Character Asset Pack v1.03* para los 9 héroes y 11 enemigos, sin ningún sprite antiguo.
- *Tiny RPG Character Asset Pack 02* para las criaturas del Infierno y *AW Lich King* para los jefes de mazmorra.
- Iluminación suave sin anillos, menos intensa en cuevas y lugares oscuros.

**Interfaz**
- HUD compacto que deja ver el juego (vida, aguante, nivel, reloj, amenaza, objetivos y minimapa con marco).
- Ficha del héroe e inventario rediseñados: ningún texto se sale de su caja.
- Selección de héroe con el teclado, ratón en la pantalla de título, créditos y controles corregidos.
- Tres ranuras de guardado.

**Rendimiento**
- 60 fps estables: vSync en monitores de 60 Hz y límite de 60 en los más rápidos.
- Los objetos fijos lejos de la cámara se duermen.
- El HUD ya no genera basura en cada fotograma (adiós a los tirones).
- Atlas de sprites en la compilación final y renderizado en varios hilos.

**Distribución**
- Autoactualizador: al abrir, el juego avisa de una versión nueva en GitHub y se actualiza solo.
- Web del juego con descarga directa: https://eryndor-mu.vercel.app

---

## 1. Resumen

El Señor Demonio corrompió el reino de Eryndor y los demonios se han retirado al Infierno. El jugador elige uno de diez
héroes, le da un nombre y parte desde la Aldea del Valle hacia un continente continuo: diez biomas, tres ciudades, el
volcán sellado de Drakmor y un subsuelo de trece cuevas y catacumbas. El mundo completo es **una única escena**; no hay
pantallas de carga entre lugares.

El camino principal:
1. Derrotar a **El Invocador**, a **Gorgrak el Caudillo** y a **la Madre de Sangre**; los dos últimos sostienen el Sello del
   Monte Ceniza.
2. Reunir las **almas de los cuatro jefes de la Tierra**, contando también al **Coloso de Escarcha**.
3. Ofrecerlas en el altar de obsidiana del Monte Ceniza para abrir la **Puerta del Infierno**.
4. Cruzar el Infierno y vencer al **Diablo** en su trono.

| Magnitud | Valor |
|---|---|
| Tamaño del mapa | 1200 × 480 casillas (superficie 720 × 480 + subsuelo) y el Infierno (180 × 130) |
| Superficie terrestre | 265 626 casillas en 10 biomas |
| Ciudades | 3, con 18 vecinos con rutina propia |
| Edificios con interior | 47: 36 casas, 2 molinos, el faro y 8 torres de vigía |
| Subsuelo | 13 zonas: 8 con jefe (4 de ellos Lich) y 5 de exploración |
| Clases jugables | 10 |
| Tipos de enemigo | 63 (los demoníacos solo en el Infierno) |
| Jefes | 9: 4 de la Tierra, 4 Lich de mazmorra y el Diablo |
| Enemigos residentes | 1 723 en la Tierra y 35 en el Infierno |
| Cofres | 350 (244 en superficie, 106 bajo tierra) |
| Hogueras | 30 |

---

## 2. Requisitos y puesta en marcha

### Requisitos del sistema para jugar

| Componente | Mínimo | Recomendado |
|---|---|---|
| Sistema operativo | Windows 10 de 64 bits (21H1 o posterior) | Windows 11 de 64 bits |
| Procesador | 4 núcleos a 2,5 GHz (Intel Core i5 de 4.ª generación o AMD Ryzen 3 1200) | 6 núcleos a 3,0 GHz (Intel Core i5-8400 o AMD Ryzen 5 2600) |
| Memoria RAM | 8 GB | 16 GB |
| Tarjeta gráfica | DirectX 11 con 2 GB de VRAM (NVIDIA GeForce GTX 750 Ti o AMD Radeon RX 460) | DirectX 12 con 4 GB de VRAM (NVIDIA GeForce GTX 1060 o AMD Radeon RX 580) |
| Almacenamiento | 2 GB libres | 2 GB libres en SSD |
| Resolución | 1280 × 720 | 1920 × 1080 |
| Controles | teclado | teclado y ratón |

**En qué se basan estas cifras.** No se han medido todavía en equipos de referencia; se han estimado a partir de lo que el
juego carga:

- El mundo es una sola escena con unos 49 600 objetos, 48 300 sprites y 16 500 colisionadores, cargados a la vez.
- El suelo pintado son 499 texturas de 512 × 512 sin compresión, unos 500 MB de memoria de vídeo; con el resto de sprites,
  el juego necesita en torno a 700 MB de VRAM, de ahí los 2 GB mínimos.
- El procesador es el factor que más pesa: el viento anima unas 29 000 plantas y el motor ordena decenas de miles de
  sprites en cada fotograma. Desde la 1.0.2 los enemigos y los objetos fijos lejos de la cámara se duermen, el juego apunta
  a 60 fps fijos y la compilación final agrupa los sprites del mundo en atlas. Las gráficas integradas pueden funcionar,
  pero no se garantiza una tasa de imágenes estable.

### Requisitos para desarrollar

| Componente | Mínimo | Recomendado |
|---|---|---|
| Motor | Unity 6000.6.4f1 (Unity Hub) | Unity 6000.6.4f1 (Unity Hub) |
| Memoria RAM | 16 GB (el editor ocupa unos 3,5 GB con el mundo abierto) | 32 GB |
| Almacenamiento | 20 GB libres (proyecto, caché de Unity y archivos de Git LFS) | 40 GB libres en SSD |
| Control de versiones | Git con Git LFS | Git con Git LFS |
| Herramientas de contenido | Python 3.11 o superior con `numpy`, `scipy` y `Pillow` | lo mismo, con 8 núcleos (el pintado del suelo se reparte entre varios procesos) |

### Instalación

```powershell
git lfs install
git clone https://github.com/TakizawaXD/ERYNDOR-El-Ascenso-del-Mortal.git
```

1. En Unity Hub: **Add project from disk** y seleccionar la carpeta clonada.
2. Esperar a que Unity importe todo y ejecutar **Tools → Art → Build Character Animations** y **Tools → Game → Build Game**
   (necesario tras cambios de arte, del mapa o de la música).
3. Abrir `Assets/Game/Scenes/MainMenu.unity` y pulsar **Play**.
4. Si el mapa, las clases o los sprites son más recientes que la última construcción, el editor reconstruye el juego
   automáticamente al pulsar Play.

### Arte de pago (no incluido en el repositorio)

45 personajes se generan a partir de tres packs de pago cuyas licencias no permiten compartir los sprites, ni siquiera
modificados. Por eso sus hojas de sprites y sus animaciones no están en el repositorio (ver `.gitignore`); el `.exe`
publicado en *Releases* sí los incluye.

| Pack | Personajes del juego |
|---|---|
| *Tiny RPG Character Asset Pack v1.03 – Full 20 Characters* | los 9 héroes, goblins, esqueletos, lobos, hombre lobo, limo |
| *Tiny RPG Character Asset Pack 02 – Full 20 Characters* | las 20 criaturas del Infierno |
| *AW – Lich King v1.0* (artistworld) | los 5 Lich |

Para reconstruirlos, con los packs comprados:
1. Copia las carpetas de los packs en `SourceArt/` con su nombre original: `SourceArt/Tiny RPG Character Asset Pack v1.03 -Full 20 Characters/`,
   `SourceArt/Tiny RPG Character Asset Pack 02 -Full 20 Characters/` y `SourceArt/Lich/AW_Lich_King_v1.0/`.
2. Ejecuta en orden:
   ```powershell
   python Tools/CharAnim/tinypack.py
   python Tools/CharAnim/hero_actions.py
   python Tools/CharAnim/tinypack2.py
   python Tools/CharAnim/lichpack.py
   python Tools/CharAnim/fix_slicing.py
   ```
3. En Unity: **Tools → Art → Build Character Animations** y **Tools → Game → Build Game**.

Sin esos packs el proyecto abre, pero esos personajes aparecen como referencias perdidas.

---

## 3. Controles

| Acción | Teclado y ratón |
|---|---|
| Moverse / correr | WASD o flechas / Shift |
| Ataque ligero (repetir para encadenar el combo) | J o clic izquierdo |
| Golpe fuerte (mantener para cargarlo) | K o clic derecho |
| Arco (Arquera) / saeta mágica (Mago) | L |
| Habilidades activas del árbol | 1 / 2 / 3 |
| Voltereta con invulnerabilidad | Espacio |
| Bloquear / parry | Ctrl / F |
| Interactuar: hablar, abrir, entrar, dormir, descansar | E |
| Talar un árbol / picar una roca | golpearlos con el arma (J) |
| Modo construcción | B (R o rueda: elegir pieza · J: construir · E: desmontar · B o Esc: salir) |
| Usar / cambiar objeto rápido | Q / R |
| Ficha del héroe (W/S elegir atributo, Enter o «+» subirlo) | C |
| Inventario (R: cambia entre Equipo y Bolsa) | I |
| Árbol de habilidades (W/A/S/D moverse, Enter aprender, 1/2/3 asignar) | H |
| Invocar / dar órdenes (tras derrotar a El Invocador) | V |
| Mapa / diario de misiones | M / Tab |
| Pausa y volumen | Esc |

---

## 4. El mundo

<p align="center"><img src="Documentation/readme/mapa_mundo.png" alt="Mapa pintado del mundo" width="100%"></p>
<p align="center"><sub>Figura 1. Superficie pintada por el generador. Recuadros dorados: ciudades. Recuadro rojo: Monte Ceniza. Puntos azules: entradas al subsuelo.</sub></p>

<p align="center"><img src="Documentation/readme/mapa_biomas.png" alt="Mapa de biomas" width="100%"></p>
<p align="center"><sub>Figura 2. División en biomas, con ríos, lagos y lava.</sub></p>

### Biomas

| Bioma | Paisaje | Fauna diurna | Fauna nocturna | Clima |
|---|---|---|---|---|
| Valles de Valtherion | praderas, granjas, la aldea de inicio | orcos, goblins, jinetes goblin, limos | esqueletos, caballeros caídos, hombres lobo | lluvia |
| Bosque Eterno de Eldoria | bosque denso, el Gran Árbol, el lago | hombres lobo, lobos guerreros, chamanes | hombres lobo, esqueletos | lluvia |
| Aurelith, la Ciudad Sagrada | templos en ruinas, santuarios | esqueletos, lanceros, ojos vigía | esqueletos, la Parca | lluvia |
| Noxheim, Tierras de Sombras | pantanos, cementerios | monstruos de sangre, tentáculos, fauces | segadores, murciélagos | lluvia |
| Tierras Heladas de Valgrimm | nieve, picos, castillo helado | orcos de hielo, lobos, minotauros | orcos de hielo, hombres lobo | nieve |
| Desierto de los Antiguos | dunas, obeliscos, oasis | orcos del desierto, minotauros, lanceros oscuros, babosas | calaveras ígneas, esqueletos | tormenta de arena |
| Drakmor, Tierras de Fuego | ceniza, ríos de lava | gólems de lava, babosas, calaveras ígneas, lobos | calaveras ígneas, lobos, caballeros caídos | ceniza y ascuas |
| La Torre Prohibida | tierra corrupta tras un portón | caballeros caídos, berserkers, ojos vigía, segadores | caballeros caídos, esqueletos, murciélagos | ceniza y ascuas |
| Reino de Valtherion | la Ciudadela y el camino real | sin enemigos de día | caballeros caídos, esqueletos | lluvia |
| Ruinas Eternas | costa este y faro | corsarios, vikingos, chamanes | corsarios, esqueletos | lluvia |

Desde la 1.0.2 no hay demonios en la Tierra: el Infierno es su único hogar.

### Extensión de cada bioma

```mermaid
xychart-beta
    title "Superficie por bioma (miles de casillas)"
    x-axis ["Valles", "Eldoria", "Aurelith", "Noxheim", "Valgrimm", "Desierto", "Drakmor", "Torre", "Reino", "Ruinas"]
    y-axis "Miles de casillas" 0 --> 40
    bar [27.3, 35.4, 35.0, 23.9, 28.4, 31.7, 32.0, 18.0, 16.4, 17.6]
```

### Distribución de enemigos

<p align="center"><img src="Documentation/readme/mapa_enemigos.png" alt="Densidad de enemigos" width="100%"></p>
<p align="center"><sub>Figura 3. Densidad de enemigos residentes. Las ciudades son zonas seguras; la presión crece hacia el este y en las tierras corruptas.</sub></p>

```mermaid
xychart-beta
    title "Enemigos residentes por bioma"
    x-axis ["Valles", "Eldoria", "Aurelith", "Noxheim", "Valgrimm", "Desierto", "Drakmor", "Torre", "Reino", "Ruinas", "Subsuelo"]
    y-axis "Enemigos" 0 --> 450
    bar [71, 239, 86, 196, 150, 164, 129, 175, 0, 93, 416]
```

---

## 5. Ciudades

Las ciudades están integradas en el mapa: sus calles enlazan con la red de caminos y se entra caminando. Todas las casas
del mundo tienen interior propio (E en la puerta), igual que los molinos, el faro y las torres de vigía. Los vecinos siguen
una rutina de trabajo, ocio y descanso, recuerdan las respuestas del jugador y ofrecen encargos y contratos renovables
(un «!» sobre su cabeza indica que tienen trabajo; un «?», que ya puedes cobrar).

| Aldea del Valle | Ciudadela de Valtherion |
|---|---|
| ![Plano de la Aldea del Valle](Documentation/readme/plano_City_Valle.png) | ![Plano de la Ciudadela](Documentation/readme/plano_City_Ciudadela.png) |
| **Puerto de las Ruinas** | **Monte Ceniza** |
| ![Plano del Puerto](Documentation/readme/plano_City_Puerto.png) | ![Plano del Monte Ceniza](Documentation/readme/plano_Zone_MonteCeniza.png) |

<sub>Figura 4. Planos generados desde los datos del mapa. Rojo: edificios (con su función). Gris: plazas y murallas. Naranja: hoguera. Amarillo: puestos de comercio. Azul claro: pozo.</sub>

| Ciudad | Servicios |
|---|---|
| Aldea del Valle | herrería de Bruna, posada (compra leña), herbolaria, comerciante (compra leña), molinos visitables, campos de cultivo |
| Ciudadela de Valtherion | herrería real, cuartel, biblioteca del sabio, capilla con altar, posada, murallas y torres |
| Puerto de las Ruinas | posada del Jabalí, mercader de ultramar, muelles y barcos |

---

## 6. El subsuelo: cuevas y catacumbas

<p align="center"><img src="Documentation/readme/subsuelo.png" alt="El subsuelo" width="100%"></p>
<p align="center"><sub>Figura 5. Las trece zonas subterráneas. Comparten escena con la superficie, a su derecha; cada entrada del mundo enlaza con su escalera.</sub></p>

| Zona | Entrada | Contenido |
|---|---|---|
| Catacumbas del Rey Olvidado | Valles de Valtherion | seis sectores (cementerio, galerías, criptas, santuario, puente, trono); jefe: **el Rey Sepultado** (Lich), ante el trono |
| Fosos de Guerra Orcos | Desierto | orcos y goblins; jefe: Gorgrak el Caudillo |
| Cripta de Escarcha | Valgrimm | orcos de hielo y esqueletos; jefe: el Coloso de Escarcha |
| Catacumba de los Condenados | Noxheim | esqueletos y segadores; jefe: El Invocador |
| Cripta Carmesí | Noxheim | monstruos de sangre; jefe: la Madre de Sangre |
| Caverna de Hielo Eterno, Grieta de Magma, Tumbas bajo la Arena | una por bioma | exploración y, al fondo, un jefe Lich: de Escarcha, de Brasas y de Sangre |
| Guarida de los Lobos, Minas Abandonadas, Gruta del Lago Sagrado, Cripta Real, Cueva de los Corsarios | una por bioma | exploración: enemigos del bioma, cofres y un guardián ante el tesoro |

Las cuevas se generan con salas unidas por túneles sinuosos, suavizado por autómata celular, simas que nunca bloquean el
recorrido (se valida la conectividad desde la escalera hasta la cámara final) y decoración por temática. Bajo tierra la
iluminación es la de antorchas, braseros y el farol del jugador; no hay clima y la cámara se limita a la cueva actual.

---

## 7. Clases y progresión

<p align="center"><img src="Documentation/readme/clases.png" alt="Las diez clases" width="100%"></p>
<p align="center"><sub>Figura 6. Las diez clases jugables.</sub></p>

| Clase | Sexo | FUE | VIT | AGI | DES | DEF | Arma inicial | Habilidad pasiva |
|---|---|:-:|:-:|:-:|:-:|:-:|---|---|
| Caballero | H | 3 | 4 | 3 | 3 | 3 | espada larga | Versátil: +4 puntos de atributo por nivel |
| Caballero Real | H | 4 | 4 | 2 | 2 | 5 | espada del caballero | Baluarte: recibe 1 punto de daño menos |
| Cruzado | H | 3 | 5 | 2 | 3 | 4 | lanza | Sagrado: sus golpes causan daño sagrado |
| Guerrero del Hacha | H | 6 | 4 | 2 | 2 | 3 | hacha de guerra | Sed de sangre: cada enemigo derrotado le cura |
| Mercenario | H | 4 | 3 | 4 | 3 | 2 | espada corta | Codicia: +50 % de monedas |
| Mago | H | 2 | 3 | 3 | 6 | 2 | bastón de roble | Arcano: saetas mágicas +1 de daño |
| Espadachina | M | 3 | 3 | 6 | 4 | 2 | estoque | Filo certero: +10 % de probabilidad de crítico |
| Sacerdotisa | M | 2 | 6 | 3 | 3 | 4 | maza sagrada | Fe: curación +50 % y regeneración fuera de combate |
| Arquera | M | 2 | 3 | 5 | 6 | 2 | daga y arco largo | Ojo de halcón: flechas perforantes |
| Samurái | H | 5 | 3 | 5 | 3 | 2 | katana | Bushido: +2 de daño con katana |

**Restricciones de equipo.** La magia es exclusiva del Mago (solo bastones; L lanza una saeta mágica) y el arco es exclusivo
de la Arquera (arcos y dagas). El resto de clases emplea cualquier arma cuerpo a cuerpo salvo bastones.

### Fórmulas

| Valor | Fórmula |
|---|---|
| Vida máxima | 4 + 2·VIT + bonos de armadura y mejoras |
| Daño cuerpo a cuerpo | (1 + FUE/2 + daño del arma + mejoras de forja) × estado del arma |
| Daño de arco | 1 + DES/3 + daño del arco + mejoras (nerf de la 1.0.2) |
| Crítico con arco | 2 % por punto de DES + bonos (máximo 45 %) |
| Estado del arma | 100 % por encima de la mitad de durabilidad, 88 % hasta un cuarto, 75 % por debajo y 50 % rota |
| Probabilidad de crítico | 3 % por punto de DES + bonos del arma (máximo 60 %) |
| Reducción de daño | DEF/3 + defensa de la armadura (mínimo 1 de daño recibido) |
| Esquiva | 1,2 % por punto de AGI (máximo 25 %) |
| Velocidad | +4 % por punto de AGI sobre 3 |
| Experiencia para subir | 8 + 6·(nivel − 1) |

```mermaid
xychart-beta
    title "Experiencia necesaria para el siguiente nivel"
    x-axis "Nivel" ["1", "3", "5", "7", "9", "11", "13", "15", "17", "19", "21", "23", "25", "27", "29"]
    y-axis "Experiencia" 0 --> 190
    line [8, 20, 32, 44, 56, 68, 80, 92, 104, 116, 128, 140, 152, 164, 176]
```

El equipo comprende 33 armas y armaduras en cuatro rarezas, con efectos elementales (fuego, veneno, escarcha, sagrado),
desgaste y reparación, mejoras de forja hasta +5, aceites para el arma y fabricación de consumibles en las hogueras.

La **ficha del héroe** (C) muestra el retrato animado, la experiencia, la habilidad de clase, los cinco atributos con barra
y botón «+», y las estadísticas derivadas con una vista previa en dorado de lo que subiría el punto elegido.

---

## 8. Combate

- **Cadena de ataques:** ataque ligero en combo de hasta cuatro golpes (el último con más daño y empuje), golpe fuerte y
  ataque cargado que escala con el tiempo de carga.
- **Defensa:** bloqueo con coste de aguante, parry con ventana corta que aturde al atacante y abre un contraataque
  crítico, y voltereta con invulnerabilidad.
- **Aguante:** cada acción ofensiva o defensiva consume aguante; agotarlo deja al personaje vulnerable.
- **Ventanas de impacto sincronizadas con la animación:** cada ataque define anticipación, impacto, fin del impacto y
  ventana de combo mediante eventos medidos sobre los fotogramas (860 ataques analizados). Un temporizador de respaldo
  garantiza que ningún ataque quede bloqueado si falta un evento.
- **Elementos:** el fuego y el veneno dañan con el tiempo, la escarcha ralentiza y lo sagrado causa un 50 % más de daño a
  los demonios y no muertos. En el Infierno el fuego también quema al héroe (ver [El Infierno](#el-infierno)).
- **Desgaste:** cada golpe que conecta desgasta el arma (los fuertes y los que alcanzan a varios enemigos, más); talar y
  picar también. El arco se desgasta al disparar y la armadura al recibir golpes.

<p align="center"><img src="Documentation/readme/direcciones.png" alt="Animación en cuatro direcciones" width="55%"></p>
<p align="center"><sub>Figura 7. Los personajes construidos por esqueleto tienen las cuatro direcciones. Los de los paquetes Tiny RPG y Lich solo se dibujaron de perfil: al ir hacia arriba o hacia abajo siguen mirando al último lado hacia el que caminaron.</sub></p>

---

## 9. Inteligencia artificial de los enemigos

Cada enemigo combina un **perfil de comportamiento** con sus parámetros (vida, daño, velocidad, radio de detección,
alcance, enfriamientos y ataques a distancia). El controlador es una máquina de estados evaluada en cada fotograma, con
una capa de optimización que duerme a los enemigos lejanos.

### Máquina de estados

```mermaid
stateDiagram-v2
    [*] --> Dormido
    Dormido --> Reposo: jugador a menos de 16 unidades
    Reposo --> Dormido: jugador a más de 16 unidades (vuelve a su posición)
    Reposo --> Emboscada: perfil Emboscador, 3 s quieto en su sitio
    Emboscada --> Ataque: jugador a menos de 2,8 unidades (salto)
    Reposo --> Persecucion: jugador dentro del radio de detección
    Persecucion --> Decision: cada fotograma
    Decision --> AtaqueDistancia: en rango de disparo y recarga lista
    Decision --> Especial: teletransporte, embestida o esquiva lateral disponibles
    Decision --> Ataque: en alcance cuerpo a cuerpo y enfriamiento listo
    Decision --> Persecucion: nada disponible (movimiento según perfil)
    Ataque --> Persecucion: fin de la recuperación
    AtaqueDistancia --> Persecucion
    Especial --> Persecucion
    Persecucion --> Huida: vida baja (Hostigador)
    Huida --> Persecucion: termina la retirada
    Persecucion --> Reposo: el jugador sale de la correa (1,8 veces el radio, 3 veces en jefes)
    Persecucion --> Muerto: vida a cero
    Muerto --> [*]
```

### Perfiles de comportamiento

| Perfil | Movimiento en persecución | Decisión de ataque | Ejemplos |
|---|---|---|---|
| Bruto (Brute) | avanza en línea recta | golpes pesados; difícil de empujar | orco de hielo, gólem de lava, verdugo |
| Manada (Pack) | alerta a los aliados cercanos y flanquea a 55° | ataca al llegar al alcance | orco, goblin, esqueleto, lobo guerrero |
| Hostigador (Skirmisher) | golpea y se retira; rodea al jugador mientras recarga | huye al quedar herido | orco del desierto, diablillo, murciélago |
| Tirador (Kiter) | mantiene la distancia y se desplaza lateralmente | dispara entre el alcance mínimo y el máximo | monstruo de sangre, ojo vigía, ballestero |
| Lanzador (Caster) | mantiene la distancia | se teletransporta alrededor del jugador y lanza ráfagas | chamán goblin, brujo infernal, jefes Lich |
| Emboscador (Ambusher) | permanece oculto (casi invisible) | salta sobre el jugador cuando pasa cerca | limo verde, limo tóxico, tentáculo |
| Embestidor (Charger) | carga y embiste en línea recta a 2,2–6,5 unidades | embestida con preparación visible | berserker, minotauro, can infernal, Gorgrak |
| Espectro (Wraith) | flota atravesando muros en trayectoria ondulante | se desvanece tras golpear; arde al amanecer | espectro, la Parca |
| Duelista (Duelist) | se mantiene a media distancia al recargar | bloquea, esquiva en lateral un 50 % de los golpes y contraataca | caballero caído, lancero oscuro, segador |
| Bombardero (Bomber) | mantiene la distancia | explota al morir | engendro de magma, babosa de fuego |

### Tácticas de grupo (1.0.2)

- **Turnos de ataque:** como mucho atacan a la vez 2 + amenaza/4 enemigos (uno más si el héroe está por debajo del 35 % de
  vida). El resto forma un **anillo** alrededor, empezando por la espalda del héroe, hace amagos y espera su turno.
- **Oportunistas:** quien está detrás del héroe mientras este ataca a otro aprovecha para golpear.
- **Moral:** al caer un élite, los demás pueden huir; los heridos se retiran y vuelven.
- **Diálogos:** los enemigos hablan entre ellos mientras luchan, con cinco voces (orcos, goblins, no muertos, demonios y
  bestias) y once momentos: avistar, pedir ayuda, planear, responder, esperar, aprovechar, rematar, retirarse, pánico,
  aliado caído y herida. Ejemplos: «¡Rodeadlo! ¡Que no escape!», «Tú por la izquierda, yo por detrás».

### Mecanismos comunes

- **Detección y correa:** el enemigo reacciona dentro de su radio de detección (entre 4 y 9 unidades según tipo) y sigue
  persiguiendo hasta 1,8 veces ese radio (3 veces en los jefes) antes de rendirse.
- **Antiatascos:** si el enemigo no avanza mientras intenta moverse, se desliza lateralmente un instante; los tiradores
  atascados atacan cuerpo a cuerpo.
- **Telegrafía:** los golpes cuerpo a cuerpo tienen una fase de anticipación visible y sonora, lo que permite bloquear,
  hacer parry o esquivar.
- **Furia:** los jefes por debajo del 50 % de vida se mueven un 35 % más rápido.
- **Rendimiento:** a más de 16 unidades del jugador el enemigo se duerme (sin IA, animación ni física) y los residentes
  vuelven a su posición inicial.
- **Ciclo diario:** los residentes diurnos duermen de noche fuera de la vista del jugador; las criaturas nocturnas arden
  al amanecer.

### Reparto de perfiles en el mapa

```mermaid
xychart-beta
    title "Enemigos colocados por perfil de IA (recuento de la 1.0.0)"
    x-axis ["Manada", "Bruto", "Hostigador", "Tirador", "Embestidor", "Emboscador", "Duelista", "Lanzador", "Bombardero", "Espectro"]
    y-axis "Enemigos" 0 --> 420
    bar [391, 317, 229, 166, 164, 142, 133, 107, 54, 16]
```

---

## 10. Población dinámica y amenaza

Además de los residentes, el **director de aparición** genera enemigos del bioma alrededor del jugador (entre 11 y 15
unidades de distancia, nunca dentro de una ciudad ni a través de la roca de una cueva) y retira los rezagados lejanos. Su
intensidad depende del **nivel de amenaza**, que crece con las muertes del jugador: `amenaza = 1 + muertes / 12` (máximo 10).

```mermaid
flowchart LR
    T["Temporizador de aparición"] --> C{"¿Por debajo del máximo?"}
    C -- no --> T
    C -- sí --> P["Punto aleatorio a 11-15 unidades"]
    P --> V{"Bioma con fauna, terreno transitable,<br/>sin ciudad ni obstáculo"}
    V -- no --> P
    V -- sí --> R{"Rango"}
    R -- "6 % de noche, amenaza ≥ 3, una vez por noche" --> CH["Campeón"]
    R -- "4 % + 1,5 % por nivel de amenaza" --> EL["Poderoso"]
    R -- resto --> NO["Normal"]
    CH --> S["Escalado por amenaza"]
    EL --> S
    NO --> S
```

```mermaid
xychart-beta
    title "Enemigos simultáneos máximos según la amenaza (abajo el día, arriba la noche)"
    x-axis "Nivel de amenaza" ["1", "2", "3", "4", "5", "6", "7", "8", "9", "10"]
    y-axis "Enemigos" 0 --> 15
    line [3, 4, 5, 6, 7, 8, 9, 10, 11, 12]
    line [5, 6, 7, 8, 9, 10, 11, 12, 13, 14]
```

```mermaid
xychart-beta
    title "Segundos entre apariciones (arriba el día, abajo la noche)"
    x-axis "Nivel de amenaza" ["1", "2", "3", "4", "5", "6", "7", "8", "9", "10"]
    y-axis "Segundos" 0 --> 8
    line [7.5, 7.0, 6.5, 6.0, 5.5, 5.0, 4.5, 4.0, 3.5, 3.0]
    line [6.0, 5.5, 5.0, 4.5, 4.0, 3.5, 3.0, 2.5, 2.5, 2.5]
```

### Escalado por rango

| Rango | Vida | Daño | Experiencia | Monedas | Otros |
|---|---|---|---|---|---|
| Normal | ×(1 + 0,12·(amenaza − 1)) | + (amenaza − 1)/3 | ×(1 + 0,1·(amenaza − 1)) | base | — |
| Poderoso | ×2,5 adicional | +1 + daño/2 | ×3 | ×3 + 3 | 25 % más grande, resiste el empuje |
| Campeón | ×5 adicional | +2 + daño/2 | ×8 | ×6 + 10 | 50 % más grande, barra de jefe, poción garantizada |

**Escalado con el héroe (1.0.2).** Para evitar abusos, todo enemigo se ajusta además al nivel del héroe al aparecer:
vida × (1,3 + 0,1·(nivel − 1)), daño + nivel/3 y ataques un 10 % más rápidos. Los jefes crecen más despacio: vida ×
(1,15 + 0,08·(nivel − 1)) y daño + nivel/5.

---

## 11. Jefes

<p align="center"><img src="Documentation/CharacterPreviews/bosses.png" alt="Los jefes" width="100%"></p>
<p align="center"><sub>Figura 8. Los jefes principales.</sub></p>

<p align="center"><img src="Documentation/CharacterPreviews/lich_bosses.png" alt="Los cuatro Lich" width="100%"></p>
<p align="center"><sub>Figura 8b. Los jefes Lich de las mazmorras: Alma (el Rey Sepultado), Escarcha, Brasas y Sangre.</sub></p>

Los jefes usan el controlador común (persecución, golpes y disparos) más una capa de **fases**: la segunda fase empieza al
66 % de vida y la tercera al 33 %; cada fase añade ataques y acorta la pausa entre ellos. Cada jefe pelea en una guarida con
su iluminación, su niebla, su música y obstáculos propios.

```mermaid
flowchart LR
    F1["Fase 1<br/>100-66 % de vida"] --> F2["Fase 2<br/>66-33 %<br/>nuevos ataques"] --> F3["Fase 3<br/>33-0 %<br/>pausas más cortas"] --> D["Derrota<br/>se guarda el hito"]
```

| Jefe | Guarida | Vida | Daño | Ataques característicos |
|---|---|:-:|:-:|---|
| Gorgrak el Caudillo | Fosos de Guerra Orcos | 55 | 3 | ondas de choque, llamada a saqueadores, hachas lanzadas en abanico |
| Madre de Sangre | Cripta Carmesí | 55 | 2 | anillos de escupitajos, limos tóxicos, espiral |
| Coloso de Escarcha | Cripta de Escarcha | 80 | 4 | ondas heladas, carámbanos que caen, estallidos de hielo |
| El Invocador | Catacumba de los Condenados | 60 | 3 | orbes en abanico, anillos de almas, espiral y esbirros |
| El Rey Sepultado (Lich) | Catacumbas del Rey Olvidado | 95 | 4 | saetas de alma, alza a los muertos, espiral, ráfagas y meteoros |
| Lich de Escarcha | Caverna de Hielo Eterno | 100 | 4 | como el Rey Sepultado, con lanceros esqueleto y orcos de hielo |
| Lich de Brasas | Grieta de Magma | 105 | 4 | como el Rey Sepultado, con calaveras ígneas |
| Lich de Sangre | Tumbas bajo la Arena | 105 | 4 | como el Rey Sepultado, con monstruos de sangre |
| **El Diablo** | trono del Infierno | 180 | 5 | golpes de su espada, fuego a distancia, meteoritos más frecuentes; a mitad de vida entra en furia y llama a su guardia |

Los cuatro jefes de la Tierra (Gorgrak, la Madre de Sangre, el Coloso y El Invocador) dejan su **alma** al caer. Los Lich
dan botín y experiencia, pero su alma no hace falta para abrir el Infierno. Las vidas de la tabla son las base: el
escalado con el héroe las aumenta.

---

## 12. Catálogo de enemigos

<p align="center"><img src="Documentation/readme/enemigos.png" alt="Selección de enemigos" width="100%"></p>
<p align="center"><sub>Figura 9. Selección de enemigos.</sub></p>

<details>
<summary><b>Tabla de los tipos de la Tierra y del Infierno (valores base, sin escalado)</b></summary>

| Enemigo | Perfil | Vida | Daño | Velocidad | Detección | Exp. |
|---|---|:-:|:-:|:-:|:-:|:-:|
| Orco | Manada | 6 | 2 | 2,4 | 4,5 | 3 |
| Orco corsario | Manada | 8 | 2 | 2,6 | 5,5 | 5 |
| Orco del desierto | Hostigador | 7 | 2 | 2,9 | 5,5 | 4 |
| Orco de hielo | Bruto | 13 | 3 | 2,0 | 5,0 | 6 |
| Orco berserker | Embestidor | 11 | 3 | 2,6 | 6,0 | 7 |
| Goblin | Manada | 6 | 1 | 2,7 | 5,5 | 3 |
| Goblin vikingo | Bruto | 11 | 2 | 2,1 | 5,5 | 6 |
| Jinete goblin | Embestidor | 12 | 3 | 3,2 | 7,0 | 8 |
| Chamán goblin | Lanzador | 8 | 2 | 2,0 | 7,0 | 7 |
| Hombre lobo | Bruto | 16 | 3 | 3,0 | 6,5 | 9 |
| Lobo guerrero | Manada | 10 | 2 | 2,8 | 6,0 | 6 |
| Minotauro | Embestidor | 24 | 4 | 2,6 | 7,0 | 14 |
| Bruto del escudo | Bruto | 22 | 3 | 1,7 | 5,5 | 11 |
| Lancero oscuro | Duelista | 14 | 3 | 2,3 | 6,5 | 9 |
| Caballero caído | Duelista | 13 | 3 | 2,7 | 6,5 | 9 |
| Esqueleto | Manada | 7 | 2 | 2,3 | 6,0 | 4 |
| Esqueleto hachero | Embestidor | 12 | 3 | 2,4 | 6,5 | 8 |
| Esqueleto lancero | Duelista | 11 | 3 | 2,3 | 6,0 | 8 |
| Esqueleto guerrero | Bruto | 12 | 3 | 2,0 | 6,0 | 8 |
| Segador | Duelista | 13 | 3 | 2,5 | 6,5 | 9 |
| La Parca | Espectro | 14 | 4 | 2,6 | 8,0 | 12 |
| Calavera de fuego (Infierno) | Espectro | 7 | 2 | 3,0 | 7,5 | 6 |
| Limo verde | Emboscador | 6 | 1 | 2,0 | 4,0 | 3 |
| Limo tóxico | Emboscador | 6 | 2 | 2,4 | 4,5 | 4 |
| Tentáculo | Emboscador | 10 | 2 | 1,8 | 4,5 | 6 |
| Fauces | Hostigador | 8 | 3 | 3,0 | 6,0 | 6 |
| Monstruo de sangre | Tirador | 5 | 1 | 2,0 | 5,5 | 3 |
| Engendro de magma | Bombardero | 8 | 2 | 2,1 | 6,0 | 6 |
| Babosa de fuego | Bombardero | 9 | 2 | 1,4 | 6,0 | 6 |
| Calavera ígnea | Tirador | 7 | 2 | 2,6 | 8,0 | 7 |
| Ojo vigía | Tirador | 9 | 2 | 1,8 | 9,0 | 7 |
| Gólem de lava | Bruto | 30 | 5 | 1,5 | 6,0 | 18 |
| Murciélago | Hostigador | 4 | 1 | 3,4 | 6,0 | 2 |
| Demonesa de la guadaña (Infierno) | Lanzador | 9 | 2 | 2,6 | 5,5 | 6 |
| Gólem de llamas (Infierno) | Bruto | 15 | 3 | 2,3 | 6,0 | 9 |
| Verdugo demoníaco (Infierno) | Bruto | 18 | 4 | 2,0 | 6,0 | 11 |
| Gran demonio alado (Infierno) | Lanzador | 22 | 4 | 2,2 | 8,0 | 16 |
| Reina demonio (Infierno) | Lanzador | 20 | 3 | 2,0 | 8,0 | 16 |
| Diablillo (Infierno) | Hostigador | 6 | 2 | 3,0 | 6,0 | 4 |
| Diablillo del tridente (Infierno) | Hostigador | 7 | 2 | 3,2 | 7,0 | 5 |
| Diablillo ballestero (Infierno) | Tirador | 6 | 2 | 2,4 | 7,5 | 5 |
| Murciélago infernal (Infierno) | Hostigador | 6 | 2 | 3,6 | 7,0 | 4 |
| Can infernal (Infierno) | Embestidor | 12 | 3 | 3,6 | 7,5 | 9 |
| Caballero negro (Infierno) | Duelista | 22 | 4 | 2,4 | 7,0 | 14 |
| Caballero del escudo negro (Infierno) | Bruto | 30 | 4 | 1,8 | 6,5 | 16 |
| Sangre infernal (Infierno) | Emboscador | 14 | 3 | 2,2 | 5,0 | 8 |
| Fauces aladas (Infierno) | Hostigador | 12 | 3 | 3,4 | 7,0 | 8 |
| Ojo del abismo (Infierno) | Tirador | 14 | 3 | 1,8 | 9,0 | 10 |
| Limo de lava (Infierno) | Bombardero | 16 | 3 | 1,6 | 6,0 | 9 |
| Minotauro infernal (Infierno) | Embestidor | 34 | 5 | 2,8 | 7,5 | 20 |
| Brujo infernal (Infierno) | Lanzador | 18 | 3 | 2,0 | 8,5 | 14 |
| Gorgrak el Caudillo (jefe) | Embestidor | 55 | 3 | 2,3 | 6,5 | 40 |
| Madre de Sangre (jefe) | Tirador | 55 | 2 | 2,0 | 7,0 | 40 |
| Coloso de Escarcha (jefe) | Bruto | 80 | 4 | 1,7 | 7,0 | 70 |
| El Invocador (jefe) | Lanzador | 60 | 3 | 1,9 | 7,5 | 50 |
| Jefes Lich (×4) | Lanzador | 95–105 | 4 | 1,9 | 8,0 | 90 |
| El Diablo (jefe final) | Bruto | 180 | 5 | 2,2 | 9,0 | 200 |

</details>

---

## El Infierno

<p align="center"><img src="Documentation/CharacterPreviews/tinypack2_infierno.png" alt="Las criaturas del Infierno" width="100%"></p>
<p align="center"><sub>Figura 10. Las criaturas del Infierno (Tiny RPG Character Asset Pack 02). En la tercera fila, el gran caballero negro de cuernos es el Diablo.</sub></p>

**Cómo se llega.** Con las almas de los cuatro jefes de la Tierra, pulsa E dos veces en el altar de obsidiana del Monte
Ceniza (tras el sello). Después se puede ir y volver cuando quieras; el portal azul de la entrada lleva de vuelta.

**Un mundo como la Tierra.** 180 × 130 casillas generadas (`Tools/GameGen/hell_world.py`) y pintadas
(`Tools/ArtGen2/paint_hell.py`):
- siete regiones con nombre que se anuncian al entrar, cada una con su suelo, su decoración, sus criaturas y su color de
  cielo: Puertas del Abismo, Campos de Ceniza, el Osario, Bosque Calcinado, Ríos de Fuego, Ciudadela Negra y Trono del Diablo;
- montañas de obsidiana, volcanes, caminos de adoquín negro que serpentean y lo unen todo;
- dos grandes ríos de lava que cruzan el mapa de lado a lado, afluentes que bajan de los volcanes y lagos de lava.

<p align="center"><img src="Documentation/CharacterPreviews/hell_map_v2.png" alt="El mapa del Infierno" width="100%"></p>
<p align="center"><sub>Figura 11. El Infierno: suelo pintado sobre un mar de lava animada.</sub></p>

**Además, está vivo:**
- toda la lava fluye: el suelo pintado deja huecos sobre una capa de lava animada;
- géiseres de lava que revientan cerca de ti;
- un puente que se hunde en la lava y vuelve a salir, con 3 s de aviso;
- puentes secundarios (12 tramos) que se hunden por turnos, cada uno con su ritmo;
- chorros de fuego por ciclos (la boquilla brilla antes de disparar);
- meteoritos que marcan el suelo en rojo antes de caer;
- temblores, brasas que suben, ceniza que cae y un cielo rojo que late como un horno.

**Volver a por provisiones.** Cada región tiene una **piedra de retorno** (un pedestal azul junto a su altar de fuego).
Tócala una vez para despertarla; después, E junto a ella te lleva a la Tierra. El altar del Monte Ceniza te devuelve a la
última piedra que usaste, así que no hay que recorrer otra vez el camino. El portal de la entrada sigue funcionando.

**El Lich Infernal.** Una variante del Lich al rojo vivo que vaga por los Ríos de Fuego, la Ciudadela Negra y el camino
al trono. Es incansable: abanicos y espirales de fuego, ráfagas y meteoritos casi sin pausa, y no deja de invocar criaturas
de fuego (limos de lava, calaveras de fuego, murciélagos infernales y gólems de llamas). No se retira nunca y vuelve en cada
visita.

**Mazmorras del Infierno.** Tres mazmorras muy calurosas, con escaleras en tres regiones:

| Mazmorra | Entrada | Señor de la mazmorra |
|---|---|---|
| La Forja del Abismo | Campos de Ceniza | el Gólem del Horno |
| Las Cámaras del Brujo | Bosque Calcinado | el Archibrujo |
| El Laberinto del Minotauro | Ciudadela Negra | el Minotauro del Abismo |

- Cuevas con canales y pozas de lava que se cruzan por puentes de piedra, y muchos chorros de fuego.
- No hay altares para curarse.
- **El aire quema:** dentro te prendes fuego cada 3 segundos (cada 6 con poción ignífuga).
- Cofres en los rincones con brasas infernales, pociones ignífugas, monedas y equipo.
- Cada señor de la mazmorra es un gigante de su especie con movimientos de jefe: abanicos de fuego, meteoritos, espirales y su guardia.

<p align="center"><img src="Documentation/CharacterPreviews/hell_mazmorra.png" alt="Una mazmorra del Infierno" width="70%"></p>
<p align="center"><sub>Figura 12. La Forja del Abismo (los puentes se dibujan en el juego sobre la lava).</sub></p>

**Daño de fuego.** La lava, los chorros, los meteoritos y cada golpe de una criatura del Infierno prenden fuego al héroe:
un punto de daño cada 0,8 s mientras dure. La **poción ignífuga** (2 de ceniza + cristal + frasco) reduce el fuego a la
mitad durante 3 minutos.

**Enemigos inteligentes.** Además de las tácticas de grupo:
- nunca pisan la lava y se deslizan por la orilla;
- si un charco crece o el puente se hunde bajo ellos, saltan a tierra firme;
- el primero que te ve alerta a toda la legión;
- los heridos se retiran a los altares de fuego a curarse (dos veces cada uno);
- el Diablo entra en furia a mitad de vida y llama a su guardia.

**Música.** Rock compuesto por código: el Infierno a 150 BPM y la pieza del Diablo a 172 BPM, con doble bombo y solo de
guitarra (`Tools/GameGen/rock.py`).

Detalle técnico y tabla de personajes: [INFIERNO.md](Documentation/INFIERNO.md).

---

## Oficios: tala, construcción, desgaste y encargos

| Oficio | Cómo funciona |
|---|---|
| **Tala** | Golpea un árbol con el arma: 3 a 5 golpes (la mitad con hacha o martillo) y cae dejando un tocón; da 2 o 3 de **leña**. Rebrota a los 10 minutos. |
| **Cantería** | Golpea una roca: da 1 o 2 de **piedra** y deja escombros. Desgasta el arma el doble. |
| **Venta de leña** | La posada y las tiendas generales la pagan a 5 monedas, con la opción «Vender toda la leña»; el resto de comerciantes casi no paga. También se pide en encargos. |
| **Construcción (B)** | Una silueta verde o roja indica si la pieza cabe. No se puede construir en pueblos, casas, cuevas ni en el Infierno. Lo construido se guarda. |
| **Desgaste** | Barra bajo el arma (J) y el arco (L) en el HUD, de verde a rojo, que parpadea muy gastada. Avisos al mellarse, al quedar muy desgastada y al romperse. Se repara en la herrería o con el kit de reparación. |
| **Encargos** | Cada vecino ofrece un contrato al día: cazar X bestias, orcos, criaturas de sangre o sombras, o traer materiales (también leña y piedra). Se cobra volviendo a hablar con él. |

| Pieza | Coste | Uso |
|---|---|---|
| Fogata | 4 leña, 2 piedra | luz; E: descansar (cura un poco, una vez por minuto) |
| Antorcha | 1 leña, 1 tela | luz |
| Valla de madera | 2 leña | corta el paso |
| Muro de piedra | 4 piedra | muro firme |
| Petate | 2 leña, 3 tela | E: dormir y guardar la partida |
| Baúl | 6 leña, 1 hierro | E: abre el almacén |
| Mesa de trabajo | 6 leña, 2 hierro | E: fabricar |
| Tienda de campaña | 8 leña, 4 tela, 2 cuero | refugio decorativo |

Desmontar una pieza (E en modo construcción) devuelve la mitad de los materiales.

---

## 13. Día, noche, clima y atmósfera

- **Ciclo diario:** 30 minutos reales de día y 30 de noche. Amanecer y atardecer tiñen la escena; de noche se encienden
  hogueras, antorchas, ventanas y el farol del jugador. Dormir salta al amanecer o al anochecer.
- **Clima por bioma:** chubascos periódicos (de 1 a 2,5 minutos tras 2,5 a 5,5 minutos de calma) cuya precipitación depende
  del bioma: lluvia con salpicaduras y relámpagos, nieve, tormenta de arena horizontal o lluvia de ceniza con ascuas. La
  vegetación se mece con viento y ráfagas.
- **Atmósfera por zona:** cada bioma y cada sector subterráneo define tinte, niebla y partículas (hojas, nieve, arena,
  ascuas, esporas, polvo en suspensión).
- **Luz:** halos con degradado suave, sin anillos; más contenidos en cuevas y lugares oscuros, y casi apagados a pleno día.

---

## 14. Audio

- Banda sonora original compuesta por código: una pieza por región y por ciudad, cada una con una **capa nocturna** que se
  funde con la oscuridad del cielo; piezas de combate, combate de élite, jefes, interiores y fanfarrias. El Infierno y el
  Diablo tienen piezas de rock propias.
- Transiciones con fundido cruzado, retorno a la pieza de la zona al terminar el combate y atenuación (*ducking*) con menús
  y fanfarrias.
- Unos 180 efectos con dos o tres variantes, tono aleatorio y sonido posicional; pasos según el suelo, voces de enemigos por
  especie y ambientes por bioma.

---

## 15. Guardado y persistencia

| Mecanismo | Comportamiento |
|---|---|
| Ranuras | tres partidas independientes; Nueva partida pregunta antes de sobrescribir una ranura ocupada |
| Hogueras, camas, petates y altar | guardan la partida y fijan el punto de reaparición; las hogueras además reinician a los enemigos (excepto jefes) |
| Lo construido y las almas | se guardan con la partida |
| Autoguardado | cada 60 segundos, al volver al menú y al cerrar el juego; *Continuar* restaura la posición exacta (nunca dentro del Infierno, que se construye al entrar) |
| Muerte | reaparición en el último punto de descanso con la pérdida de un cuarto de las monedas |
| Enemigos derrotados | cada residente vuelve una hora de juego después de morir |
| Compatibilidad | las partidas de versiones con mapas separados se trasladan a la posición equivalente del mapa único; la partida de la 1.0.0 pasa a la ranura 1 |
| Actualizaciones | el nombre del producto (ERYNDOR) no cambia entre versiones, así que las partidas se conservan al actualizar |

---

## 16. Arquitectura técnica

```mermaid
flowchart TB
    subgraph Datos["Datos del mundo (Assets/Game/Levels)"]
        W2["World2.txt<br/>terreno, entidades, regiones"]
        MP["Maps.txt<br/>ciudades, cuevas, puertas"]
        UG["Underground.txt"]
    end
    subgraph Editor["Editor de Unity"]
        GB["GameBuilder<br/>escena, prefabs, recursos"]
        AP["ArtPipeline<br/>importación y animadores"]
        AR["AutoRebuild<br/>reconstrucción al pulsar Play"]
    end
    subgraph Juego["Juego en ejecución"]
        GM["GameManager<br/>flujo, guardado, teletransporte"]
        WI["WorldInfo<br/>regiones, ciudades, cuevas"]
        PC["PlayerController"]
        EC["EnemyController + BossBrain"]
        SD["SpawnDirector"]
        ENV["DayNight, WeatherSystem,<br/>ZoneAtmosphere"]
        AU["MusicDirector, AmbienceDirector, Sfx"]
        UI["Hud, WorldUI, menús"]
    end
    Datos --> GB
    AP --> GB
    AR --> GB
    GB --> Juego
    WI --> SD
    WI --> ENV
    WI --> AU
    PC --> EC
```

| Sistema | Archivos principales |
|---|---|
| Flujo, guardado, teletransporte dentro del mapa | `Scripts/Flow/GameManager*.cs`, `Scripts/Flow/MapDB.cs` |
| Información espacial (biomas, ciudades, cuevas, límites de cámara) | `Scripts/World/WorldInfo.cs`, `Scripts/Flow/CameraFollow.cs` |
| Jugador y combate | `Scripts/Actors/PlayerController.cs`, `Scripts/Combat/*` |
| Enemigos, jefes e invocaciones | `Scripts/Actors/EnemyController.cs`, `BossBrain.cs`, `SummonerBoss.cs` |
| Población dinámica | `Scripts/World/SpawnDirector.cs` |
| Clima, luz y atmósfera | `Scripts/World/WeatherSystem.cs`, `DayNightLighting.cs`, `ZoneAtmosphere.cs` |
| RPG: clases, estado, objetos, vecinos | `Scripts/RPG/*` |
| Tácticas, turnos y diálogos de los enemigos | `Scripts/Actors/EnemyTactics.cs`, `EnemyBarks.cs` |
| El Infierno: mapa vivo, fuego, IA | `Scripts/World/HellDimension.cs`, `HellGate.cs`, `Scripts/Actors/HellBrain.cs`, `Scripts/Core/Burning.cs`, `Scripts/RPG/Souls.cs` |
| Tala, construcción, contratos | `Scripts/World/Choppable.cs`, `BuildMode.cs`, `Scripts/RPG/Bounties.cs` |
| Rendimiento | `Scripts/Core/PerfCuller.cs`, `FramePacing.cs`, `Editor/PerfAtlases.cs` |
| Autoactualizador | `Scripts/Core/GameUpdater.cs`, `Scripts/UI/UpdateNotice.cs`, `Editor/ReleaseBuilder.cs` |
| Construcción de la escena | `Editor/GameBuilder*.cs`, `Editor/AutoRebuild.cs`, `Editor/HellAssets.cs` |

**Decisiones de diseño relevantes**

- **Un solo mapa con subsuelo lateral.** Las cuevas ocupan la misma escena a la derecha de la superficie; las entradas
  teletransportan dentro del mapa sin recargar. Cámara, luz, clima, música y mapa en pantalla consultan si el jugador está
  bajo tierra y en qué cueva.
- **Orden de profundidad por los pies.** Todos los sprites se ordenan por su punto de apoyo, no por el centro de la imagen,
  de modo que personajes y objetos se superponen correctamente.
- **Rendimiento en mundo abierto.** Enemigos dormidos fuera de 16 unidades; animaciones, cofres, carteles, hierbas y luces
  fijas agrupados en una rejilla que solo despierta las celdas cercanas a la cámara (`PerfCuller`); textos del HUD sin
  basura por fotograma; colisiones compuestas sin las celdas interiores de roca y mar; efectos de clima que siguen a la
  cámara con coste constante; 60 fps fijos (`FramePacing`) y atlas de sprites en la compilación final.
- **El Infierno fuera del mapa.** Se construye en tiempo de ejecución al este de todo (x = 1500), con su propio límite de
  cámara, luz, música y reglas; el generador de oleadas no actúa allí porque no hay región.

---

## 17. Generación de contenido

```mermaid
flowchart LR
    A["world3.py<br/>continente y biomas"] --> B["merge_world.py<br/>ciudades, volcán, subsuelo,<br/>caminos y auditoría"]
    M["maps.py, catacombs.py"] --> B
    B --> C["World2.txt, Maps.txt,<br/>Underground.txt"]
    C --> D["paint_world_merged.py<br/>suelo pintado por trozos"]
    E["CharAnim/*.py<br/>personajes y animaciones"] --> F["Assets/Art/Characters"]
    D --> G["Unity: Build Game"]
    F --> G
    C --> G
    G --> H["World.unity"]
```

```powershell
python Tools/GameGen/world3.py G:/Juegos
python Tools/GameGen/merge_world.py G:/Juegos
python Tools/ArtGen2/paint_world_merged.py
```

- **Continente:** ruido fractal para la costa, regiones crecidas desde semillas, cordilleras con pasos, ríos, lagos, lava,
  caminos, puntos de interés, llaves y atajos.
- **Fusión:** las ciudades y el Monte Ceniza se estampan en sus huecos; cada puerta de ciudad se conecta con el camino más
  cercano mediante búsqueda de coste mínimo (con puentes sobre el agua); se colocan la fauna de cada bioma y las trece zonas
  subterráneas.
- **Suelo pintado:** se pinta por bloques de 120 × 100 casillas con ruido en coordenadas globales, de forma que los bloques
  encajan sin costuras en una imagen de 11 520 × 7 680 píxeles para la superficie.
- **Infierno, música rock e iconos:** `python Tools/ArtGen2/hell.py` (suelo, lava, agujas), `python Tools/GameGen/rock.py`
  (música) y `python Tools/ArtGen2/mat_icons_extra.py` (leña, piedra, alma, poción ignífuga, brasa).
- **Imágenes de este documento:** `python Tools/readme_images.py` regenera los mapas, planos y láminas a partir del estado
  actual del juego.

---

## 18. Animación y sprites

- **Personajes por esqueleto:** el Soldado, el Orco, el Demonio y el Monstruo de Sangre se construyen con vistas frontal y
  trasera dibujadas a mano y animadas con el mismo lenguaje de tiempos; sus variantes de color generan las clases, los
  vecinos y los enemigos regionales.
- **Juegos de armas:** once familias de armas con 36 animaciones cada una (cuatro direcciones), con la empuñadura en la mano
  en cada fotograma.
- **Héroes dibujados:** nueve personajes con arte propio, completados con 77 animaciones derivadas de sus fotogramas para
  las acciones que no traían.
- **Animaciones reales del paquete completo:** los nueve héroes, los hombres lobo, el limo, los goblins y los esqueletos usan
  las animaciones originales del *Tiny RPG Character Asset Pack v1.03* (reposo, andar, tres ataques, bloqueo, herida y
  muerte), con el golpe en el mismo instante que antes (`python Tools/CharAnim/tinypack.py`). Las acciones que el paquete
  no dibuja (voltereta, esquiva, combo…) se derivan de sus propios fotogramas (`hero_actions.py`): no queda ningún sprite
  antiguo.
- **Criaturas del Infierno:** los 20 personajes del *Tiny RPG Character Asset Pack 02* (`python Tools/CharAnim/tinypack2.py`).
- **Jefes Lich:** *AW Lich King v1.0* en sus cuatro paletas, respetando el tiempo propio de cada fotograma
  (`python Tools/CharAnim/lichpack.py`).
- **Vista de perfil:** estos paquetes solo traen la vista lateral. El controlador usa un árbol izquierda/derecha y el
  personaje conserva el último lado al que miraba cuando camina hacia arriba o hacia abajo.
- **Cortes al día:** `python Tools/CharAnim/fix_slicing.py` reescribe los cortes de cada hoja según su lista de animaciones.
- **Integración con el motor:** cortes y pivotes leídos de la lista de animaciones de cada personaje, controladores con
  árboles de mezcla direccionales y eventos de animación para golpes, combos y proyectiles.

---

## 19. Control de calidad

| Auditoría | Alcance | Documento |
|---|---|---|
| Sprites y animaciones | 89 personajes y 70 juegos de armas, 11 807 animaciones, 54 031 fotogramas | [AUDITORIA_SPRITES.md](Documentation/AUDITORIA_SPRITES.md) |
| Objetos, escenario, interfaz y efectos | 932 imágenes, referencias del código y colisiones | [AUDITORIA_OBJETOS.md](Documentation/AUDITORIA_OBJETOS.md) |
| Mapa | solapes con edificios, objetos en caminos o en el agua, accesos bloqueados | `Tools/GameGen/audit_world.py` (se ejecuta en cada fusión) |
| Compilación | código del juego y del editor contra los ensamblados de Unity | `Tools/GameGen/compile_check.sh` |
| Pruebas automáticas | suite de Unity Test Runner | `Assets/Game/Tests` |

La guía detallada de todos los sistemas está en [GUIA_DEL_JUEGO.md](Documentation/GUIA_DEL_JUEGO.md).

---

## 20. Estructura del repositorio

| Ruta | Contenido |
|---|---|
| `Assets/Game/Scripts` | código del juego |
| `Assets/Game/Editor` | constructor de escenas y prefabs, reconstrucción automática |
| `Assets/Editor/ArtPipeline` | importación de sprites y construcción de animadores |
| `Assets/Game/Levels` | datos del mapa |
| `Assets/Game/Audio` | música, ambientes y efectos |
| `Assets/Art` | arte: personajes, mundo, suelo pintado, utilería, interfaz, efectos |
| `Tools/GameGen` | mundo, fusión, catacumbas, música, efectos, auditoría del mapa |
| `Tools/ArtGen2` | pintores de suelo, estructuras, naturaleza, interiores, guaridas, auditoría de objetos |
| `Tools/CharAnim` | esqueletos, animaciones, variantes, armas, acciones de héroes, auditoría de sprites |
| `Documentation` | guía, auditorías, informes de arte, láminas y capturas |
| `SourceArt` | paquetes de arte originales (Tiny RPG v1.03 y 02, AW Lich King, pixel 16 woods, Catacumbas) y referencias; solo los leen las herramientas de `Tools/`, no entran en el juego |
| `ERYNDOR` | el juego compilado (`ERYNDOR.exe`), generado por `Tools → Release → Compilar Windows`; no se sube al repositorio |
| `Builds` | los .zip de cada versión para subir a GitHub; no se sube al repositorio |
| `web` | la web del juego (HTML, CSS y JS sin dependencias), publicada en Vercel: https://eryndor-mu.vercel.app |
| `Tools/Web` | `build_assets.py`: genera la fuente, los sprites y las capturas de la web a partir del arte del juego |

Cómo compilar el .exe y publicar actualizaciones automáticas: [ACTUALIZACIONES.md](Documentation/ACTUALIZACIONES.md).

**Web del juego.** Está en `web/` y está publicada en Vercel en **https://eryndor-mu.vercel.app** (proyecto `eryndor`).
Para publicar cambios: `cd web` y `npx vercel deploy --prod`. El botón de descarga apunta siempre al `.zip` de la última
Release, así que publicar una versión del juego no requiere tocar la web. Para verla en local:
`python -m http.server 8765 --directory web`. Si cambia el arte del juego: `python Tools/Web/build_assets.py`
(necesita `pip install pillow fonttools brotli soundfile`): regenera la fuente, los sprites, la música y los efectos de la web.

---

## 21. Estado del proyecto y limitaciones

**Estado (1.0.2).** El código del juego, del editor y de las pruebas compila contra los ensamblados de Unity 6000.6.4f1.
El Infierno, los jefes Lich, la tala, la construcción y el desgaste se construyen con **Build Game**; falta su
verificación jugando.

**Limitaciones conocidas**

- El juego trabaja con cuatro direcciones; en diagonal se muestra la más cercana.
- Los personajes de los paquetes Tiny RPG y Lich solo tienen vista de perfil (ver [Animación y sprites](#18-animación-y-sprites)).
- El Infierno se reconstruye en cada visita: sus legiones reaparecen y no se puede guardar dentro.
- Los árboles talados y las rocas rotas vuelven al cargar la partida.
- La primera generación completa del suelo pintado tarda unos 25 minutos.

<details>
<summary><b>Capturas de versiones de desarrollo</b></summary>

Capturas anteriores al mapa único: el arte coincide, pero la interfaz y algunos lugares han cambiado.

| | |
|---|---|
| ![Combate](Documentation/Screenshots/04_combat.png) | ![Gorgrak el Caudillo](Documentation/Screenshots/boss_02_gorgrak.png) |
| ![Posada del Jabalí](Documentation/Screenshots/18_interior_posada.png) | ![Tierras heladas](Documentation/Screenshots/zona_picos_nevados.png) |
| ![Madre de Sangre](Documentation/Screenshots/boss_03_madre_de_sangre.png) | ![Coloso de Escarcha](Documentation/Screenshots/boss_04_coloso_de_escarcha.png) |

</details>

---

## 22. Créditos

**Autores: AndresTaki y Etho.**

¿Encontraste un error? Escríbenos a **andresmontalvo2222@gmail.com** (también desde el juego: Pausa → Reportar un error).

- Personajes base: *Tiny RPG Character Asset Pack* 01 (Soldier & Orc) y 02 (Demon & Blood Monster).
- Héroes y enemigos animados: *Tiny RPG Character Asset Pack v1.03 – Full 20 Characters*.
- Criaturas del Infierno: *Tiny RPG Character Asset Pack 02 – Full 20 Characters*.
- Jefes Lich: *AW – Lich King v1.0*, de artistworld (https://artistworld.itch.io).
- Catacumbas: paquete de Szadi art (dominio público).
- Bosque: *pixel 16 woods v2 (free)*.
- Casillas y granja: *Cute Fantasy*.
- El resto del contenido (mundo, ciudades, cuevas, suelo pintado, el Infierno, interfaz, música y efectos) se genera con
  las herramientas incluidas en `Tools/`.
