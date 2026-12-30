# ERYNDOR 1.2.3

## Teléfonos
- Arreglado el cierre con pantalla negra al abrir el juego: ahora los personajes se cargan solo cuando están cerca (de 1.627 MB a 27 MB al empezar).
- Funciona en más teléfonos antiguos: procesadores de 32 bits y gráficos OpenGL ES 3.
- La primera vez, el juego mira la memoria, el procesador y los gráficos del teléfono y se ajusta solo antes de entrar.
- Si el teléfono se queda sin memoria, el juego baja la calidad en vez de cerrarse.

## Con el ratón y con el dedo
- Mapa: zoom con la rueda o con dos dedos, y se mueve arrastrando.
- Todas las ventanas se cierran con su X, tocando fuera o con el botón derecho.

## Mundo
- Monturas con silla y riendas nuevas, y el jinete bien sentado.
- Pesca nueva: con la caña en la bolsa, pulsa E junto al agua; cuando pique, pulsa E otra vez.
- Biomas de setas y de cristal con vida propia, alcantarillas, cosas para hacer repartidas por el campo (sin sendas ni marcas: se encuentran explorando) y enemigos de cristal.
- Música propia para cada tierra.
- Las cuevas ya no están en los caminos ni junto a las capitales.

## Armas a la espalda, guardia propia y aviso de versión (2026-12-29)
- Los 14 héroes enfundan para pescar y siguen andando, corriendo y rodando con el arma (y el escudo) a la espalda hasta que atacan o se cubren. Caballero y Mercenarios: espada recta; Samurái: katana en su vaina.
- La caña se sujeta con las dos manos del propio héroe.
- Cada uno se defiende a su manera: escudo, su arma, o un campo de fuerza (magos y sacerdotisa) que para los golpes de todos los lados.
- En el móvil, el aviso de versión nueva tiene botones: DESCARGAR abre el enlace directo del APK; AHORA NO deja jugar.
- Herramientas: `Tools/CharAnim/enfundar.py`, `Tools/CharAnim/guardia.py`; código: `GuardField.cs`, `HeroSkin.Bare`, `UpdateNotice.Offer`.

## Decoraciones finas
- Antorchas, braseros, faroles, velas, columnas, estatuas, campana, carteles, espantapájaros y tótem, redibujados con el píxel del héroe; el fuego tiene forma de llama y se mueve.
- Muebles, jardines, fuentes y puestos de las seis capitales, con su dibujo fino.
- Bocas de cueva (hielo, roca y tóxica), mina y cráneo del infierno: el mismo diseño, con bordes redondos, grietas, nieve o musgo a mechones y carámbanos en punta.

## Interfaz ordenada
- Vida, energía, monedas y comida en una sola tarjeta; fecha y amenaza en otra; las teclas en otra.
- La barra del jefe es una línea fina pegada al borde de abajo, con su nombre y sus fases.

## Ley de las capitales
- Dentro de las seis capitales el arma va a la espalda. Se guarda y se saca con la tecla 4 (o su botón en el móvil), en cualquier sitio.
- Con el arma fuera, la guardia avisa. A la tercera, un soldado se acerca, da un solo golpe y dice por qué.
- Si pegas a un guardia, el primero es un aviso; al segundo acuden los caballeros y la ciudad te cierra las puertas.
- Matar guardias da karma. La ciudad escribe a las demás: allí tienen menos paciencia, y con mucho karma tampoco te dejan entrar.
- Para volver: pagar la multa en la puerta y pedir perdón al rey en la sala del trono.
- No cuenta sacar el arma en un asedio, un torneo, una persecución de ladrones o con enemigos cerca.
- Código: `Kingdoms/CityLaw.cs`; prueba: `LawTests`.

## Las seis cortes y la guardia
- Reyes, reinas, consortes, herederos y consejeros de las seis capitales tienen su propia figura: corona de su reino, manto de armiño, cetro, mitra, hábito... y también se ve en su retrato al hablar.
- La guardia pelea como un escuadrón: escudos delante, espadas por la espalda, arqueras y una sanadora que los cura. Quien manda va cambiando el plan y, si te ven débil o curándote, van a por ti todos a la vez. Pegar a la gente de la calle también los llama.
- Golpear a la sanadora mientras reza corta la cura.
- Los bocadillos de la gente son más pequeños y las escaleras de los castillos quedan libres de muebles.
- Antes de crear cada versión del juego se comprueba que lleva todas las animaciones.

## Combos y criaturas
- Las teclas pulsadas durante un remate ya no se pierden y se cumplen en el orden en que se pulsan. **Sin confirmar:** las diez pruebas de combos largos fallaban y no se han repetido con este último arreglo.
- Los enemigos de cristal tienen una tercera habilidad, y descansan y comen con su propio cuerpo.
- Los animales que cavan usan su habilidad aunque estés pegado a ellos. **Sin confirmar:** que esperen de verdad bajo tierra.
- Los vecinos y la corte vuelven a andar y a moverse con su propia ropa.
- **Pendiente:** el remate J · J · J · K hiere a dos enemigos en la prueba y debería herir a uno; y un murciélago muere en la prueba antes de atacar.
