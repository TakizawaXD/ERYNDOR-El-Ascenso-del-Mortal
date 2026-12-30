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
  <b>Versión 1.2.3</b> (en preparación) · <a href="https://eryndorgame.netlify.app">Descargar el juego</a> ·
  <a href="https://github.com/TakizawaXD/ERYNDOR-El-Ascenso-del-Mortal/releases">Releases</a> ·
  <a href="#novedades-de-la-122">Novedades</a> ·
  <a href="Documentation/ONLINE.md">Jugar en línea</a>
</p>

---

## Índice

- [Capturas](#capturas)
- [Novedades de la 1.2.3](#novedades-de-la-123)
- [Novedades de la 1.2.2](#novedades-de-la-122)
- [Novedades de la 1.2.0](#novedades-de-la-120)
- [Novedades de la 1.1.0](#novedades-de-la-110)
- [Novedades de la 1.0.8](#novedades-de-la-108)
- [Novedades de la 1.0.7](#novedades-de-la-107)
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

## Capturas

<p align="center"><img src="Documentation/readme/capturas/portada.webp" alt="La pantalla de inicio, animada" width="100%"></p>

<table>
  <tr>
    <td width="50%"><img src="Documentation/readme/capturas/valtherion.webp" alt="La plaza mayor de Valtherion" width="100%"><br><sub>La plaza mayor de Valtherion</sub></td>
    <td width="50%"><img src="Documentation/readme/capturas/aurelith.webp" alt="El palacio de Aurelith" width="100%"><br><sub>El palacio de Aurelith</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="Documentation/readme/capturas/noxheim.webp" alt="La puerta de Noxheim" width="100%"><br><sub>La puerta de Noxheim</sub></td>
    <td width="50%"><img src="Documentation/readme/capturas/valgrimm.webp" alt="Las casas nevadas de Valgrimm" width="100%"><br><sub>Las casas nevadas de Valgrimm</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="Documentation/readme/capturas/mirasol.webp" alt="Las afueras de Mirasol" width="100%"><br><sub>Las afueras de Mirasol</sub></td>
    <td width="50%"><img src="Documentation/readme/capturas/ytzala.webp" alt="Otoño en Ytzalá" width="100%"><br><sub>Otoño en Ytzalá</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="Documentation/readme/capturas/trono.webp" alt="Un salón del trono" width="100%"><br><sub>Un salón del trono</sub></td>
    <td width="50%"><img src="Documentation/readme/capturas/audiencia.webp" alt="Audiencia con la corona" width="100%"><br><sub>Audiencia con la corona</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="Documentation/readme/capturas/combate.webp" alt="Combate en el bosque" width="100%"><br><sub>Combate en el bosque</sub></td>
    <td width="50%"><img src="Documentation/readme/capturas/online.webp" alt="En línea: Lyra, otra jugadora, en tu mundo" width="100%"><br><sub>En línea: Lyra, otra jugadora, en tu mundo</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="Documentation/readme/capturas/barco.webp" alt="Travesía entre los dos continentes" width="100%"><br><sub>Travesía entre los dos continentes</sub></td>
    <td width="50%"><img src="Documentation/readme/capturas/mapa.webp" alt="El mapa del mundo (M)" width="100%"><br><sub>El mapa del mundo (M)</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="Documentation/readme/capturas/infierno.webp" alt="El Infierno" width="100%"><br><sub>El Infierno</sub></td>
    <td width="50%"><img src="Documentation/readme/capturas/vacio.webp" alt="Las Tierras Fragmentadas, en el Vacío" width="100%"><br><sub>Las Tierras Fragmentadas, en el Vacío</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="Documentation/readme/capturas/leviatan.webp" alt="El Leviatán sin Orilla" width="100%"><br><sub>El Leviatán sin Orilla</sub></td>
    <td width="50%"><img src="Documentation/readme/capturas/fortaleza.webp" alt="Una de las diez fortalezas" width="100%"><br><sub>Una de las diez fortalezas</sub></td>
  </tr>
</table>

---

## Novedades de la 1.2.3

Ley en las capitales, reyes y corte con figura propia, guardia que pelea en escuadrón, decoraciones más finas, interfaz ordenada y arreglos
para móviles con poca memoria. La lista completa está en [Documentation/NOTAS_1.2.3.md](Documentation/NOTAS_1.2.3.md).

## Novedades de la 1.2.2

**El mar ya es peligroso, los héroes estrenan dibujo y siete de ellos llevan un libro de técnicas.** Texto para la Release en
[Documentation/NOTAS_1.2.2.md](Documentation/NOTAS_1.2.2.md). Las partidas de versiones anteriores siguen funcionando.

<table>
  <tr>
    <td width="50%"><img src="web/assets/img/capturas/mar-kraken.webp" alt="El Kraken abraza el galeón" width="100%"><br><sub>El Kraken abraza el galeón</sub></td>
    <td width="50%"><img src="web/assets/img/capturas/mar-leviatan.webp" alt="El Leviatán muerde la cubierta" width="100%"><br><sub>El Leviatán muerde la cubierta</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="web/assets/img/capturas/campamento.webp" alt="Elegir héroe, junto a la hoguera" width="100%"><br><sub>Elegir héroe, junto a la hoguera</sub></td>
    <td width="50%"><img src="web/assets/img/capturas/maga-eclipse.webp" alt="La Maga y su Eclipse" width="100%"><br><sub>La Maga y su Eclipse</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="web/assets/img/capturas/ficha-combos.webp" alt="La ficha de combos" width="100%"><br><sub>La ficha de combos</sub></td>
    <td width="50%"><img src="web/assets/img/capturas/caballero-lluvia.webp" alt="El Juicio de espadas del Caballero" width="100%"><br><sub>El Juicio de espadas del Caballero</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="web/assets/img/capturas/mirasol-plaza.webp" alt="La plaza de Mirasol, llena de gente" width="100%"><br><sub>La plaza de Mirasol, llena de gente</sub></td>
    <td width="50%"><img src="web/assets/img/capturas/noxheim-plaza.webp" alt="La plaza de Noxheim" width="100%"><br><sub>La plaza de Noxheim</sub></td>
  </tr>
</table>

### Viajes por mar

- **Siete puertos**: las seis capitales y el Puerto de las Ruinas. Se viaja de pie en la cubierta de un **galeón de tres palos**.
- El barco se para cuando algo sale del agua y **no sigue hasta que lo vences**. Cada travesía trae entre tres y seis ataques.
- **Te defiendes a bordo** con todo lo tuyo (arma, escudo, voltereta, técnicas) y con **dos cañones** (tecla **E**), que la
  tripulación recarga en cinco segundos.
- **Llegar da monedas** (30 más 5 por nivel). Si el casco se rompe, el mar te devuelve a la orilla de salida y pierdes una de cada
  diez monedas. Con tormenta fuerte no zarpa ningún barco.
- Las rutas cortas entre los dos continentes estrenan **bergantín**, más grande y con más detalle.

| Amenaza | Cómo ataca |
|---|---|
| Tiburones de hueso | rondan el casco, saltan sobre la cubierta y quedan a tu alcance |
| Medusas de luto | flotan sobre las velas y bajan sobre ti |
| Los ahogados | trepan por la borda y pelean cuerpo a cuerpo |
| El Leviatán | saca la cabeza junto al barco y muerde |
| El Kraken | en las travesías largas: tres tentáculos sobre la borda; cortarlos le hace mucho daño |

Lo que dejas vivo muerde el casco. Cada golpe se anuncia con una marca roja en las tablas.

### Héroes redibujados

- **Guerrero del Hacha, Mercenario, Mago y Samurái** tienen dibujo nuevo. El Samurái pelea con katana recta y también con arco.
- **La Maga** es otra figura del Mago, con aspecto y brujería propios.
- **Otras figuras** que se eligen en la misma clase: Aprendiz, Hachero de Hierro y Mercenario de Cuero.
- La **Arquera** lleva una cuchilla para cuando el enemigo está cerca.
- Estos diseños son **solo del jugador**: ningún vecino ni enemigo los usa.

### Combos

Nueve combos que se hacen con los botones de siempre, en teclado y en el teléfono:

| Combo | Teclas | Efecto |
|---|---|---|
| Cadena | J · J · J · J | El cuarto golpe empuja a todos |
| Rompeguardias | J · K | Atraviesa los escudos |
| Torbellino | J · J · K | Golpea a todos a tu alrededor |
| Ejecución | J · J · J · K | Un solo enemigo, el golpe más fuerte |
| Terremoto | K · K | Tiembla el suelo: derriba y frena |
| Embestida | ESPACIO · J | Atraviesa la fila de enemigos |
| Caída del verdugo | ESPACIO · K | Saltas y caes sobre ellos |
| Danza de filos | J · J · ESPACIO · J · J | Ruedas sin perder el combo |
| Castigo | F · J · K | Desvía, contragolpea y remata |

Cinco clases los cambian por versiones propias, con otro nombre y otro efecto:

| Combo base | Caballero Real | Cruzado | Guerrero del Hacha | Mercenario | Arquera |
|---|---|---|---|---|---|
| Cadena | Guardia firme | Letanía | Carnicero | Pago por adelantado | Abanico |
| Rompeguardias | Golpe de escudo | Rompeherejes | Partecráneos | Patada sucia | Flecha perforante |
| Torbellino | Círculo real | Anillo sagrado | Molino de sangre | Arena a los ojos | Rosa de flechas |
| Ejecución | Sentencia real | Pilar de luz | Decapitar | Contrato cumplido | Tiro de gracia |
| Terremoto | Muralla | Tierra consagrada | Marea roja | Bomba de humo | Lluvia de flechas |
| Embestida | Carga de escudo | Carga de la fe | Embestida del carnicero | Tajo y bolsa | Tiro en retirada |
| Caída del verdugo | Estandarte del rey | Caída del arcángel | Sed de sangre | Emboscada | Flecha explosiva |
| Danza de filos | Paso de la corte | Voto de fe | Frenesí | Dagas voladoras | Ráfaga |
| Castigo | La ley del rey | Juicio divino | Ojo por ojo | Puñalada trapera | Flecha cepo |

Cada clase tiene además **dos combos largos**, que encadenan varios sin pausa. Su último golpe hace un 50 % más de daño:

| Clase | Combos largos |
|---|---|
| Caballero | **Tormenta de acero** (Torbellino + Ejecución) · **Juramento del rey** (Cadena + Embestida + Terremoto) |
| Caballero Real | **Baluarte** (Castigo + Cadena) · **Muro roto** (Rompeguardias + Rompeguardias + Terremoto) |
| Cruzado | **Cruzada** (Embestida + Torbellino + Terremoto) · **Luz del juicio** (Castigo + Caída del verdugo + Ejecución) |
| Guerrero del Hacha | **Avalancha** (Terremoto + Torbellino + Caída del verdugo) · **Carnicería** (Rompeguardias + Ejecución + Terremoto) |
| Mercenario | **Golpe sucio** (Embestida + Rompeguardias + Torbellino) · **Cobro final** (Danza de filos + Ejecución) |
| Mago y Maga | **Tormenta arcana** (Torbellino + Terremoto + Rompeguardias) · **Cataclismo** (Cadena + Terremoto + Caída del verdugo) |
| Espadachina | **Danza eterna** (Danza de filos + Torbellino) · **Mil filos** (Embestida + Cadena + Embestida) |
| Sacerdotisa | **Plegaria** (Castigo + Torbellino) · **Juicio final** (Terremoto + Ejecución + Caída del verdugo) |
| Arquera | **Cacería** (Embestida + Torbellino + Embestida) · **Lluvia de flechas** (Cadena + Caída del verdugo + Torbellino) |
| Samurái | **Flor de cerezo** (Danza de filos + Embestida) · **Camino del guerrero** (Castigo + Rompeguardias + Ejecución) |

### Libros de técnicas (tecla L)

**L** lanza la técnica elegida; **mantener L o girar la rueda del ratón** pasa la página. Con el ratón también sirve **X**. Cada libro
tiene diez técnicas, que se abren al subir de nivel.

<details>
<summary><b>Mago</b>: grimorio (gasta maná)</summary>

| Nivel | Técnica | Qué hace | Coste |
|:-:|---|---|:-:|
| 1 | Rayo en cadena | Salta entre 5 enemigos | 7 |
| 1 | Lanza de hielo | Atraviesa y congela | 6 |
| 1 | Llamarada | Un abanico de fuego delante | 7 |
| 1 | Piel de escarcha | +armadura; quien te pega se congela | 9 |
| 2 | Paso del viento | Corres más y recuperas maná | 8 |
| 3 | Orbes cazadores | 3 orbes que persiguen | 8 |
| 5 | Furia arcana | +35% de daño mágico | 10 |
| 7 | Sendero de espinas | Brotan en fila y envenenan | 9 |
| 9 | Barrera arcana | Para los próximos 3 golpes | 12 |
| 12 | Vórtice | Los atrae y estalla | 16 |

</details>

<details>
<summary><b>Maga</b>: brujería (gasta maná)</summary>

| Nivel | Técnica | Qué hace | Coste |
|:-:|---|---|:-:|
| 1 | Estrella fugaz | Cae sobre el enemigo y estalla | 7 |
| 1 | Mariposas | Cinco mariposas que persiguen | 7 |
| 1 | Beso de luna | Te cura y te devuelve maná | 6 |
| 2 | Polvo de sueño | Duerme a todo un grupo | 9 |
| 3 | Reflejos | 3 espejos paran golpes y los devuelven | 10 |
| 5 | Jardín de rosas | Rosas que envenenan y enredan | 11 |
| 7 | ¡sapo! | Convierte a un enemigo en sapo | 10 |
| 9 | Luna llena | +30% de daño y te cura poco a poco | 12 |
| 12 | Lluvia de estrellas | Doce estrellas sobre los enemigos | 16 |
| 15 | Eclipse | Les roba la luz a todos y te cura | 20 |

</details>

<details>
<summary><b>Sacerdotisa</b>: plegarias (gasta maná)</summary>

| Nivel | Técnica | Qué hace | Coste |
|:-:|---|---|:-:|
| 1 | Luz sanadora | Te cura y cura a tus aliados | 8 |
| 1 | Castigo divino | Un rayo de luz cae sobre el enemigo | 6 |
| 1 | Nova sagrada | Hiere alrededor; cada uno te cura | 8 |
| 2 | Bendición | +25% de daño y +armadura | 9 |
| 3 | Lanza de luz | Atraviesa a toda la fila | 7 |
| 5 | Santuario | Suelo sagrado: te cura y los quema | 12 |
| 7 | Cadena de vida | Les roba la vida y te la da | 10 |
| 9 | Escudo de fe | Para 3 golpes y te cura poco a poco | 12 |
| 12 | Juicio del cielo | Luz sobre todos los que ves | 16 |
| 15 | Milagro | Si caes, te levantas con media vida | 18 |

</details>

<details>
<summary><b>Mercenario</b>: trucos (gasta aguante)</summary>

| Nivel | Técnica | Qué hace | Coste |
|:-:|---|---|:-:|
| 1 | Abanico de dagas | Lanza 7 dagas de una vez | 14 |
| 1 | Cepo | Atrapa y hiere al que lo pisa | 14 |
| 1 | Piedra de afilar | +25% de daño | 16 |
| 2 | Frasco de veneno | Deja una nube que envenena | 16 |
| 3 | Por la espalda | Apareces detrás y apuñalas | 18 |
| 5 | Trago de ron | Te cura, +armadura y corres más | 14 |
| 7 | Bomba incendiaria | Estalla donde cae y quema | 22 |
| 9 | Soborno | Pagas y el enemigo deja de pelear | 10 |
| 12 | Contrato | +15% de daño y cada muerte paga doble | 18 |
| 15 | Barril de pólvora | Gran explosión al momento | 30 |

</details>

<details>
<summary><b>Samurái</b>: bushido (gasta aguante)</summary>

| Nivel | Técnica | Qué hace | Coste |
|:-:|---|---|:-:|
| 1 | Arco samurái | Una flecha que los mantiene lejos | 0 |
| 1 | Iai | Desenvainas y cruzas la fila de un tajo | 14 |
| 1 | Luna creciente | Un tajo que vuela y los atraviesa | 14 |
| 2 | Mente en calma | +20% de daño y +15% de críticos | 12 |
| 3 | Kiai | Tu grito los aturde y los frena | 16 |
| 5 | Tifón | Cuatro giros con la katana | 20 |
| 7 | Guardia del junco | Para 3 golpes y responde a cada uno | 16 |
| 9 | Tormenta de pétalos | Pétalos de acero que persiguen a uno | 20 |
| 12 | Cien cortes | Cortas a todos; las heridas se abren a la vez | 28 |
| 15 | Último samurái | Si caes, te levantas con media vida | 24 |

</details>

<details>
<summary><b>Espadachina</b>: esgrima (gasta aguante)</summary>

| Nivel | Técnica | Qué hace | Coste |
|:-:|---|---|:-:|
| 1 | Estocada relámpago | Cruzas la fila en un parpadeo | 11 |
| 1 | Mil punzadas | Ocho pinchazos en un suspiro | 14 |
| 1 | Vals de acero | +20% de daño y corres más | 12 |
| 2 | Rosa de espinas | Cortas alrededor y los dejas sangrando | 15 |
| 3 | Finta | Saltas atrás; tu reflejo los aturde | 12 |
| 5 | Punto débil | +30% de golpes críticos | 14 |
| 7 | Corte de viento | Tres filos que vuelan | 16 |
| 9 | En guardia | Para 3 golpes y contraataca | 16 |
| 12 | Baile de sombras | Apareces junto a seis enemigos y los cortas | 24 |
| 15 | Último acto | Una estocada enorme; peor si ya está herido | 30 |

</details>

<details>
<summary><b>Caballero</b>: caballería (gasta aguante)</summary>

| Nivel | Técnica | Qué hace | Coste |
|:-:|---|---|:-:|
| 1 | Carga | Atropellas a toda la fila | 14 |
| 1 | Alzar el escudo | Para 3 golpes y los devuelve | 14 |
| 1 | Gran tajo | Un arco enorme que rompe escudos | 14 |
| 2 | Grito de valor | +20% de daño y +armadura | 14 |
| 3 | Desafío | Los traes a ti y los aturdes | 14 |
| 5 | Onda de espada | Un tajo de luz que vuela lejos | 16 |
| 7 | Segundo aire | Recuperas vida y todo el aguante | 0 |
| 9 | Espada clavada | La tierra tiembla cuatro veces | 22 |
| 12 | Juicio de espadas | Cae una espada sobre cada enemigo | 28 |
| 15 | Héroe del reino | +35% de daño, +armadura y corres más | 26 |

</details>

### Elegir héroe

- La selección es un **campamento vivo**: los héroes se sientan alrededor de la hoguera, hablan y cada uno trae su música.
- La **ficha** enseña atributos, combos y poderes antes de elegir.

### Ciudades con más vida

- **Aldeanos con la ropa de cada capital** y **niños** que juegan por la plaza.
- **Guardias con uniforme propio** en cada reino, y caballeros montados.
- **Tablero de misiones** en los pueblos: se elige una misión y se acepta allí mismo. También ofrece el trabajo del día.
- Las **cuevas de enemigos** quedan lejos de las murallas de las capitales.
- Capitales más ordenadas, con árboles, jardines y murallas rediseñados.

### Más cómodo

- **Avisos pequeños**: subir de nivel, entrar en una región o terminar una misión ya no tapa la pantalla.
- **Pantalla de carga nueva**: tu héroe camina de noche hacia el castillo y enciende los faroles mientras el mundo se prepara en segundo plano.
- Los enemigos **crecen contigo**, sin llegar a ser más duros que tú.
- En línea, todos ven **la misma estación** que el anfitrión.

### Arreglos

- El **mapa** ya no falla al abrirlo sin una misión seguida.
- Ya no crecen árboles **encima de los muelles**.
- Los cadáveres se saquean bien.

### La web

[eryndorgame.netlify.app](https://eryndorgame.netlify.app) muestra los modelos nuevos, la Maga, los libros de técnicas, una sección del mar y
capturas nuevas de las seis capitales.

## Novedades de la 1.2.0

**Reinos vivos, un mundo más grande y juego en línea entre PC y teléfono.** Notas completas en
[Documentation/NOTAS_1.2.0.md](Documentation/NOTAS_1.2.0.md). Las partidas de versiones anteriores siguen funcionando.

### Juego en línea

- **Hasta 8 aventureros en el mismo mundo, mezclando PC y Android.** Salas públicas o solo con código de amigo.
- Ves a tus amigos moverse y pelear, luchas contra los mismos enemigos y **cada uno recibe su experiencia y su botín**.
- La hora y el clima son los del anfitrión. La historia, la bolsa y la partida guardada son de cada uno.
- Toca el nombre de un amigo (o la tecla **0**) para viajar a su lado. Si se corta internet, el juego intenta volver solo.
- Cómo prepararlo y jugar, paso a paso: **[Documentation/ONLINE.md](Documentation/ONLINE.md)**.

### Seis capitales reales

- **Valtherion, Aurelith, Noxheim, Valgrimm, Mirasol e Ytzalá**: seis ciudades al aire libre, cada una con sus murallas,
  su castillo, su gente, su orden de caballería y su música.
- **Castillos por dentro**, con salón del trono, y reyes y reinas con su corte, sus audiencias y sus encargos.
- **Arrabales, granjas y caminos** alrededor de cada ciudad, con murallas que siguen el terreno.

### Un mundo más grande y natural

- **El mapa se amplió** para dar terreno propio a cada reino, y los biomas se funden unos con otros en vez de cortarse.
- **Seis rutas en barco** entre los dos continentes, con paradas en la Isla del Faro, la Isla del Naufragio y la Isla
  Calavera. La travesía se navega: no es un salto.
- **El mapa (M) muestra el mundo entero**: ciudades, cuevas, mazmorras, puertos y rutas.

### El Vacío, la tercera dimensión

- Más allá del Infierno: ocho regiones sobre un cielo sin fondo, con sus señores, sus puentes que aparecen y desaparecen y
  sus propias misiones. Algunos personajes de la Tierra y del Infierno dan pistas de cómo llegar.

### Castillos, jefes y enemigos

- **Diez fortalezas que se cruzan a pie**, cada una con un reto distinto y un señor que pelea en tres fases.
- **El Invocador, Gorgrak, el Coloso de Escarcha y el Diablo** tienen dibujo gigante y pelea propia. La **Madre de Sangre**
  estrena diseño y una mazmorra a su medida.
- **Veintisiete jefes redibujados desde cero**, uno para cada cueva, castillo, mazmorra del sur y calabozo del Infierno: cuerpo,
  doce animaciones, tres habilidades, efectos y rugido propios. [Lista completa](#los-27-jefes-de-cuevas-castillos-y-calabozos).
- **Todos los enemigos estrenan dibujo y habilidad.** Los de la Tierra son más listos y no anuncian sus ataques, y las
  cuevas tienen variantes que no salen en ningún otro sitio.
- **Cada especie pelea a su manera**: tres habilidades por especie, ningún repertorio repetido y ataques que cambian el suelo.
- **Viven a su aire**: descansan, comen y defienden su nido en **catorce tipos de guarida** repartidos por el mundo.
- **Treinta voces de monstruo** y una **zona de golpe medida sobre el dibujo**: la espada acierta donde se ve el cuerpo.
- **Animales a escala real**: cada especie tiene la altura que le toca al lado de una persona.

### Tu base y tu aventura

- **Construir, sembrar, pescar, vecinos y asedios** con defensas, cuatro **monturas** y mascotas exóticas.
- **Estaciones** que se ven, **ocho enfermedades** con su médico en cada pueblo y el oficio de curar.
- **Mazmorras distintas en cada partida, cinco finales y Partida nueva+** (hasta +7). **Álbum** de colección (tecla **Y**).
- **Nivel máximo 100**, con un comienzo más fácil y recompensas más seguidas.

### Aspecto y sonido

- **Pantalla de inicio nueva**, animada y a pantalla completa.
- **Banda sonora de la Tierra rehecha**: música propia por región, de día y de noche, y para ciudades, interiores,
  combates y reinos.
- **Cajas de texto y diálogos rediseñados**. La lista de misiones es una **bandeja que se oculta** con **T**.

## Novedades de la 1.1.0

**Gatos, celular y el mundo más vivo.** Notas completas en
[Documentation/NOTAS_1.1.0.md](Documentation/NOTAS_1.1.0.md).

- **Gatos compañeros**: los gatos callejeros de los pueblos se domestican con carne; tu gato te sigue y araña a los
  monstruos. Ocho pelajes, hasta cuatro gatos y una tienda de mascotas «próximamente».
- **Menú de gráficos** distinto en PC y celular, calidad elegida según el dispositivo y auto-ajuste si bajan los FPS.
- **Controles táctiles nuevos**: solo iconos, todo abajo al alcance del pulgar, con tamaño, opacidad y modo zurdo.
- **Montañas escalables** con cumbres y cofres, nieve y veneno que se vadean, pantano transitable y más vegetación.
- **Diálogos rediseñados** y **editor de la barra rápida (G)**.

## Novedades de la 1.0.8

**Las Tierras del Sur, la caza y el Rey en su trono.** Notas completas en
[Documentation/NOTAS_1.0.8.md](Documentation/NOTAS_1.0.8.md).

- **Las Tierras del Sur**: un continente nuevo al otro lado del mar con **23 biomas** ordenados por clima y con
  fronteras que se funden (glaciar, cerezos, bosque otoñal, páramo embrujado, cristal, ruinas celestes, manglar,
  sabana, volcán, dunas con oasis...), seis aldeas vivas con construcciones propias, cuatro castillos y seis mazmorras
  ocultas con guardianes. Se llega en barco.
- **Crecidas en el Delta**: los ríos se desbordan, el agua te frena y te arrastra, y al bajar deja tesoros.
- **Caza y botín**: rachas de caza con cofres, maestría por tipo de enemigo, material propio de cada bioma, enemigos
  dorados, tres desafíos diarios y pilares de luz para el equipo épico y legendario.
- **Combate ajustado**: los enemigos pegan un 18 % menos, las trampas mucho más, y fuera hay menos enemigos.
- **Los esqueletos se reconstruyen**: hay que romper el montón de huesos para acabar con ellos.
- **Pantalla de carga**: se acabó el «No responde» de Windows al cargar el mundo. El juego solo se abre una vez y
  arranca con el logo de **TakerStudios**.
- **Pantano Venenoso**: nuevo bioma con ríos de veneno que hay que vadear para avanzar y efecto de veneno en pantalla.
- **La Ciénaga Hundida**: nueva mazmorra bajo el pantano con su jefa, **Vermis, Madre de la Ponzoña**.
- **Entradas de cueva de roca natural**, con musgo, raíces y estalactitas.
- **El Rey Aldric** te recibe en su trono dorado, en el Salón del Trono de la Ciudadela, con su guardia real.
- **Ciudades con vida:** mariposas, luciérnagas, pájaros, palomas y estandartes.
- **Los guardias atacan a los enemigos** que se acercan a su puesto.
- **Castillos decorados e iluminados:** antorchas, velas, sangre, huesos, ataúdes y jaulas.
- **Caer al abismo** quita un tercio de la vida y te devuelve a la entrada; **las trampas dañan a los enemigos**.
- **5 puntos por nivel**, más habilidades en las ramas, iconos en el árbol y pestaña de **objetos clave**.
- **Seis tipos de lluvia** que caen por zonas; el mapa se usa solo con el teclado.
- Arreglados el texto de la pantalla de muerte, el arco negro de las escaleras, las escaleras de los castillos en la
  boca de los pasillos y los iconos de las habilidades.

## Novedades de la 1.0.7

**Arreglo urgente.** En la 1.0.6 el juego se cerraba al pulsar «Continuar» o abrir una partida. Notas en
[Documentation/NOTAS_1.0.7.md](Documentation/NOTAS_1.0.7.md).

- Las trampas, rejas, llaves, muros secretos y acechadores de los castillos tienen cada uno su propio archivo
  (`Assets/Game/Scripts/World/Castle/`). Antes compartían archivo y el juego compilado no podía cargar el mundo.
- `ReleaseBuilder` se niega a compilar si una escena tiene componentes sin script.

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
- Web del juego con descarga directa: https://eryndorgame.netlify.app

---

## 1. Resumen

El Señor Demonio corrompió el reino de Eryndor y los demonios se han retirado al Infierno. El jugador elige uno de diez
héroes, le da un nombre y parte desde la Aldea del Valle hacia un mundo continuo: dos continentes unidos por barco, seis
capitales con su reino, el volcán sellado de Drakmor y un subsuelo de cuevas, catacumbas y mazmorras. Bajo la Tierra está
el Infierno, y más allá, el Vacío. La Tierra es **una única escena**, sin pantallas de carga entre lugares. Se juega en
solitario o **en línea con hasta 8 personas, en PC y Android** (ver [ONLINE.md](Documentation/ONLINE.md)).

El camino principal:
1. Derrotar a **El Invocador**, a **Gorgrak el Caudillo** y a **la Madre de Sangre**; los dos últimos sostienen el Sello del
   Monte Ceniza.
2. Reunir las **almas de los cuatro jefes de la Tierra**, contando también al **Coloso de Escarcha**.
3. Ofrecerlas en el altar de obsidiana del Monte Ceniza para abrir la **Puerta del Infierno**.
4. Cruzar el Infierno y vencer al **Diablo** en su trono.

| Magnitud | Valor |
|---|---|
| Tamaño del mapa | superficie de 960 × 1350 casillas, más el subsuelo, el Infierno y el Vacío (240 × 190) |
| Biomas | 10 en el continente original y 23 en las Tierras del Sur |
| Capitales | 6 (Valtherion, Aurelith, Noxheim, Valgrimm, Mirasol e Ytzalá), además de los pueblos y aldeas |
| Rutas en barco | 6, con tres islas de paso |
| Nivel máximo | 100 |
| Juego en línea | hasta 8 jugadores por mundo, PC y Android juntos |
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

Más de un centenar de personajes se generan a partir de packs de pago cuyas licencias no permiten compartir los sprites, ni siquiera
modificados. Por eso sus hojas de sprites y sus animaciones no están en el repositorio (ver `.gitignore`); el `.exe`
publicado en *Releases* sí los incluye.

| Pack | Personajes del juego |
|---|---|
| *Tiny RPG Character Asset Pack v1.03 – Full 20 Characters* | los 9 héroes, goblins, esqueletos, lobos, hombre lobo, limo |
| *Tiny RPG Character Asset Pack 02 – Full 20 Characters* | las 20 criaturas del Infierno |
| *AW – Lich King v1.0* (artistworld) | los 5 Lich |
| *Tiny RPG Character Asset Pack 01 v2.0* y sus packs hermanos | orcos, minotauro, monstruos de sangre, gólem de lava, ojo vigía, segador y sus variantes de cueva y de guerra |

Las poses de descanso y comida que salen de esos personajes (`Resources/Natural`) y las hojas de héroes de la web tampoco se incluyen.
Los 27 jefes, el bestiario nuevo, los gigantes y El Invocador se dibujan con las herramientas de `Tools/` y sí están en el repositorio.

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
| Arco (Arquera) / técnica del libro (Mago, Maga, Sacerdotisa, Mercenario, Samurái, Espadachina y Caballero) | L (con ratón, también X) |
| Cambiar de técnica | mantener L o rueda del ratón |
| Habilidades activas del árbol | 1 / 2 / 3 |
| Voltereta con invulnerabilidad | Espacio |
| Bloquear / parry | Ctrl / F |
| Interactuar: hablar, abrir, entrar, dormir, descansar, disparar un cañón del barco | E |
| Talar un árbol / picar una roca | golpearlos con el arma (J) |
| Modo construcción | B (R o rueda: elegir pieza · J: construir · E: desmontar · B o Esc: salir) |
| Usar / cambiar objeto rápido | Q / R |
| Ficha del héroe (W/S elegir atributo, Enter o «+» subirlo) | C |
| Inventario (R: cambia entre Equipo y Bolsa) | I |
| Árbol de habilidades (W/A/S/D moverse, Enter aprender, 1/2/3 asignar) | H |
| Invocar / dar órdenes (tras derrotar a El Invocador) | V |
| Subir o bajar de la montura | N |
| Álbum | Y |
| Mapa / diario de misiones | M / Tab |
| Ocultar o mostrar la bandeja de misiones | T |
| Editor de la barra rápida | G |
| En línea: viajar junto al primer compañero (o clic en su nombre) | 0 |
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

La tabla recoge el continente original. Las **Tierras del Sur** añaden 23 biomas más (glaciar, cerezos, manglar, sabana,
cristal, dunas...), descritos en las [notas de la 1.0.8](Documentation/NOTAS_1.0.8.md). Los mapas y las cifras de esta
sección son anteriores a la ampliación de la 1.2.0.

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

### Las seis capitales (1.2.0)

| Reino | Territorio | Orden de caballería |
|---|---|---|
| **Valtherion** | la corona, en el centro del continente | Orden del León Azul |
| **Aurelith** | la ciudad sagrada y sus terrazas | Orden del Alba Serena |
| **Noxheim** | las tierras de sombras y sus faroles | Orden del Velo |
| **Valgrimm** | las tierras heladas y sus fiordos | Hermandad del Lobo |
| **Mirasol** | las llanuras doradas del sur | Orden del Girasol |
| **Ytzalá** | la selva del sur | Orden del Jaguar |

Todas están en el mundo abierto: se entra andando por sus puertas. Dentro hay barrios, castillo con salón del trono, corte
y audiencias. El código está en `Assets/Game/Scripts/Kingdoms` y sus generadores en `Tools/reinos`.

### Pueblos y ciudades del continente original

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

El Mago puede jugarse también como **Maga**, con su propio libro. Los combos y los libros de técnicas están en las
[novedades de la 1.2.2](#combos).

**Restricciones de equipo.** Los bastones son exclusivos del Mago, y los arcos, de la Arquera (que también usa dagas); el Samurái
dispara el suyo como técnica. El resto de clases emplea cualquier arma cuerpo a cuerpo salvo bastones.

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

### Identidad de cada especie (1.2.0)

- **Habilidades propias.** Cada especie tiene tres, y no hay dos con el mismo repertorio. Veinticuatro ataques salen de su anatomía:
  el gusano muerde desde abajo, la araña teje, el cangrejo atrapa con la pinza, el sapo tira con la lengua y el limo se parte en dos.
- **Suelo que cambia.** El hielo hace resbalar, la telaraña frena, el veneno y las esporas envenenan, el fuego quema y los
  excavadores dejan agujeros. El fuego derrite el hielo y quema la seda; el hielo apaga el fuego.
- **Vida propia.** Descansan, comen, patrullan y defienden su guarida, con poses dibujadas para cada especie.
- **Guaridas.** Catorce tipos (nidos de tejedoras, cavernas de esporas, geodas, osarios, ciénagas...), con 95 repartidas por el mundo.
- **Zona de golpe real.** El cuerpo de cada enemigo se mide sobre su dibujo y su alcance es el de su arma.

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

### Los 27 jefes de cuevas, castillos y calabozos

<p align="center"><img src="Documentation/readme/jefes27.webp" alt="Los 27 jefes redibujados" width="100%"></p>
<p align="center"><sub>Figura 8c. Los 27 jefes de la 1.2.0, dibujados para el juego desde cero.</sub></p>

Cada uno tiene doce animaciones, tres habilidades que va alternando, su proyectil, su erupción, su tajo y su voz. Al perder
cada tercio de su vida ruge y su poder estalla a su alrededor.

<details>
<summary><b>Quiénes son y dónde esperan</b></summary>

| Jefe | Lugar | Zona |
|---|---|---|
| Fenrak, el Alfa de la Guarida | Guarida de los Lobos | Las cuevas |
| Grommash, Capataz de las Minas | Minas Abandonadas | Las cuevas |
| El Centinela del Lago | Gruta del Lago Sagrado | Las cuevas |
| El Senescal Caído de Valtherion | Cripta Real de Valtherion | Las cuevas |
| El Minotauro de Escarcha | Caverna de Hielo Eterno | Las cuevas |
| Asterión, Señor de las Tumbas | Tumbas bajo la Arena | Las cuevas |
| El Corazón de Magma | Grieta de Magma | Las cuevas |
| Morgra, Reina de los Corsarios | Cueva de los Corsarios | Las cuevas |
| El Rey Lobo de Eldoria | Fortaleza de las Raíces | Los diez castillos |
| Asterión el Eterno | Alcázar de las Arenas | Los diez castillos |
| El Infernal de Drakmor | Fortaleza de Ceniza | Los diez castillos |
| El Señor Demonio de la Torre | Torre Negra del Brujo | Los diez castillos |
| El Rey Caído de Valtherion | Castillo Real Maldito | Los diez castillos |
| Itzamá, el Sacerdote Jaguar | Templo-Fortaleza de Ytzal | Las Tierras del Sur |
| El Arconte de Obsidiana | Ciudadela de Obsidiana | Las Tierras del Sur |
| La Dama de Brumagris | Castillo de Brumagris | Las Tierras del Sur |
| Úrsula, la Loba de las Raíces | Raíces del Árbol Madre | Las Tierras del Sur |
| Micelia, la Espora Reina | Gruta Micelial | Las Tierras del Sur |
| Kragg, Capataz de Rocaroja | Minas Profundas de Rocaroja | Las Tierras del Sur |
| El Rey de Bruma | Cripta de los Reyes de Bruma | Las Tierras del Sur |
| Escamas, Capitán de las Mareas | Cueva de las Mareas | Las Tierras del Sur |
| La Reina Escarabajo | Nido de la Reina Escarabajo | Las Tierras del Sur |
| El Archibrujo | Las Cámaras del Brujo | El Infierno |
| El Minotauro del Abismo | El Laberinto del Minotauro | El Infierno |
| La Guardiana de los Libros | La Biblioteca Prohibida | El Infierno |
| El Carcelero de Almas | Las Catacumbas del Silencio | El Infierno |
| El Capataz de Magma | La Mina del Azufre | El Infierno |

</details>

Los dibujos se generan con `Tools/CharAnim`, se cargan al acercarte y se sueltan al alejarte para no ocupar memoria.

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
| Nube | con cuenta e internet, las tres ranuras se guardan también en Supabase y siguen en otro PC o teléfono |
| En línea | cada jugador guarda su propia partida, también en el mundo de un amigo |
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
| `Assets/Game/Scripts/Online` | juego en línea: conexión, sala, enemigos compartidos, héroes de otros jugadores |
| `Assets/Game/Scripts/Kingdoms` | reinos, capitales, corte y rutas en barco |
| `Assets/Game/Editor` | constructor de escenas y prefabs, reconstrucción automática |
| `Assets/Editor/ArtPipeline` | importación de sprites y construcción de animadores |
| `Assets/Game/Levels` | datos del mapa |
| `Assets/Game/Audio` | música, ambientes y efectos |
| `Assets/Art` | arte: personajes, mundo, suelo pintado, utilería, interfaz, efectos |
| `Tools/GameGen` | mundo, fusión, catacumbas, música, efectos, auditoría del mapa |
| `Tools/ArtGen2` | pintores de suelo, estructuras, naturaleza, interiores, guaridas, auditoría de objetos |
| `Tools/CharAnim` | esqueletos, animaciones, variantes, armas, acciones de héroes, auditoría de sprites |
| `Tools/reinos`, `Tools/banda` | terreno de los reinos y banda sonora |
| `Tools/online` | servidor local para probar el juego en línea |
| `supabase` | SQL de cuentas, partidas en la nube, salas y juego en vivo |
| `Documentation` | guía, auditorías, informes de arte, láminas y capturas |
| `SourceArt` | paquetes de arte originales (Tiny RPG v1.03 y 02, AW Lich King, pixel 16 woods, Catacumbas) y referencias; solo los leen las herramientas de `Tools/`, no entran en el juego |
| `ERYNDOR` | el juego compilado (`ERYNDOR.exe`), generado por `Tools → Release → Compilar Windows`; no se sube al repositorio |
| `Builds` | los .zip de cada versión para subir a GitHub; no se sube al repositorio |
| `web` | la web del juego (HTML, CSS y JS sin dependencias), publicada en Netlify: https://eryndorgame.netlify.app |
| `Tools/Web` | `build_assets.py`: genera la fuente, los sprites y las capturas de la web a partir del arte del juego |

Cómo compilar el .exe y publicar actualizaciones automáticas: [ACTUALIZACIONES.md](Documentation/ACTUALIZACIONES.md).

**Web del juego.** Está en `web/` y publicada en Netlify en **https://eryndorgame.netlify.app** (proyecto `eryndorgame`).
Para publicar cambios se sube la carpeta `web/`, sin los archivos `.env`. El botón de descarga apunta siempre al `.zip` de la última
Release, así que publicar una versión del juego no requiere tocar la web. Para verla en local:
`python -m http.server 8765 --directory web`. Si cambia el arte del juego: `python Tools/Web/build_assets.py`
(necesita `pip install pillow fonttools brotli soundfile`): regenera la fuente, los sprites, la música y los efectos de la web.

---

## 21. Estado del proyecto y limitaciones

**Estado (1.2.3, 29 de diciembre de 2026): en preparación, sin compilar ni publicar.** La última versión publicada es la 1.2.1.

- **Comprobado con pruebas automáticas:** la ley de las capitales, los reyes y su corte, el escuadrón de la guardia, los juegos de los biomas,
  los enemigos de cristal y las emboscadas del mapa.
- **Pendiente de confirmar:** los diez combos largos (fallaban; el último arreglo no se ha vuelto a probar), la vida de los animales, el
  remate de ejecución, que hiere a dos enemigos en vez de a uno, y el juego en un teléfono antiguo de verdad.
- **Repositorio:** aquí está el código de la 1.2.3 (juego, pruebas, editor y herramientas). El arte y el sonido posteriores a la 1.0.6 no
  están incluidos, así que un clon no basta para compilar esta versión.

**Estado de la 1.2.0 (26 de diciembre de 2026).** El código compila contra Unity 6000.6.4f1. Las pruebas automáticas recorren las
seis capitales, los caminos, las rutas en barco, el trono y el juego en línea con un segundo jugador simulado y un servidor
local, los 27 jefes (aparecen, pelean, reciben los golpes y mueren), los 24 ataques de especie y las guaridas. Falta
jugarlo entre dos equipos de verdad, sobre todo entre PC y teléfono, y repasar la caza de animales por parte de los depredadores.

**Limitaciones conocidas**

- En línea, los siervos invocados, las mascotas y los colores del héroe solo los ve su dueño, y con más de cuatro personas
  el movimiento de los demás se ve menos fino. Más detalles en [ONLINE.md](Documentation/ONLINE.md#límites).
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
