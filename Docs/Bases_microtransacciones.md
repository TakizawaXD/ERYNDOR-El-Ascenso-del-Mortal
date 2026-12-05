# ERYNDOR · Bases para micro-transacciones

> Documento de diseño. **Nada de esto está en el juego todavía.** Sirve para decidir qué vender, cómo y con qué reglas antes de escribir una sola línea de código.

---

## 1. La idea en una frase

**Que pagar se sienta como regalarle algo bonito a tu héroe, no como comprar una ventaja.** El jugador que no paga juega exactamente el mismo ERYNDOR. El que paga se ve, se expresa y se organiza mejor.

---

## 2. Las reglas de oro (no se negocian)

1. **Nada de pagar para ganar.** No se venden daño, vida, niveles, botín, monedas del juego ni jefes más fáciles.
2. **Sin cajas de botín.** El jugador ve siempre lo que compra antes de pagar. No hay sobres sorpresa ni ruletas.
3. **Precios en dinero real y a la vista.** Si existe una moneda propia, debe convertirse de forma limpia (100 gemas = 1 USD) y vender paquetes que encajen con los precios. Nunca puede sobrar un resto que obligue a comprar otra vez.
4. **Sin presión.** No hay cuentas atrás falsas, ofertas de «solo hoy» que reaparecen cada día ni ventanas que interrumpan una partida.
5. **Lo comprado es para siempre.** Queda en la cuenta (nube) y funciona en cualquier partida o héroe.
6. **Nada se le quita a quien no paga.** Lo que ya es gratis nunca pasa a ser de pago.
7. **Se puede regalar.** Si juegas en línea con alguien, puedes comprarle algo a él.
8. **Arte propio.** Todo lo que se venda debe estar hecho por nosotros: el pack Cute Fantasy es no comercial y los packs comprados no se pueden revender. Esta es una regla legal, no de estilo.

---

## 3. Qué vender: cosas que ayudan y que da gusto comprar

### A. Apariencia del héroe (el núcleo)
Se aprovecha **Personalizar héroe**, que ya existe.
- **Capas y estandartes:** con el escudo de cada reino y en colores que no se consiguen jugando.
- **Estelas de rodada:** pétalos, ceniza, escarcha o chispas. La rodada nueva pide a gritos una estela bonita.
- **Auras suaves:** un brillo a los pies que reacciona a la luz del día y la noche.
- **Antorchas:** su llama en otro color dentro de los castillos oscuros, como fuego azul o verde espectral.

### B. Compañeros (mascotas sin combate)
- Un búho, un zorro, una luciérnaga o un cuervo que te siguen por el mundo, duermen cuando paras y reaccionan si te golpean.
- **No pelean ni recogen botín.** Solo hacen compañía.
- Son ideales para regalar en línea.

### C. Expresión en línea
- Gestos o emotes como saludar, reverencia, bailar o sentarse junto al fuego.
- Color del nombre y un pequeño marco para el código de amigo.
- Estandarte que se planta en el campamento cuando invitas a alguien a tu mundo.

### D. La muerte con estilo
Se aprovecha la pantalla «HAS CAÍDO».
- Epitafios especiales y lápidas para tu cadáver saqueable.
- Efecto del alma al caer: polillas, cuervos o llamas.

### E. Comodidad que ayuda sin romper nada
- **Más ranuras de partida en la nube.** Las ranuras básicas siguen siendo gratis y generosas.
- **Conjuntos guardados:** cambiar de apariencia completa con una tecla.
- **Diario ilustrado:** una versión bonita del bestiario y del mapa con arte extra.

### F. Paquete de apoyo («Mecenas de Eryndor»)
Una compra única que incluye:
- Un set cosmético exclusivo.
- El nombre del jugador en los créditos.
- El fondo de pantalla y la banda sonora del juego (las piezas de `music.py`) en descarga.

Es lo más directo para quien ya quería donar y prefiere recibir algo a cambio.

### Lo que NO vendemos
- Pociones, revivir al morir o saltarse jefes.
- Experiencia doble y monedas del juego.
- Recuperar el alma perdida o espacio de inventario que dé ventaja.
- Energía o vidas con espera.

---

## 4. Precios orientativos (USD)

| Artículo | Precio |
|---|---|
| Gesto suelto | 0,99 |
| Estela, aura o antorcha | 1,99 |
| Capa o estandarte | 2,99 |
| Compañero | 3,99 |
| Set temático (capa + estela + aura + epitafio) | 5,99 (más barato que suelto) |
| Mecenas de Eryndor | 9,99 |

Notas sobre los precios:
- Se recomienda vender **sin moneda propia**, pagando directamente con precios reales: es más honesto y más fácil de mantener.
- Si algún día se crea una moneda propia, debe cumplir la regla 3.

---

## 5. Cómo se ve la tienda (para que sea bonita)

- **Ubicación:** una tienda dentro del mundo, por ejemplo **«El Bazar de la Linterna»**, un mercader nocturno en la aldea inicial. No es un menú frío. Al entrar se escucha la música de la aldea con un toque de caja de música.
- **Vitrina viva:** cada objeto se prueba sobre tu propio héroe antes de comprar. Se ve rodar con la estela o caminar con el compañero.
- **Sin gritos:** no hay globos rojos de notificación ni banners en el menú de pausa. La tienda se visita si quieres.
- **Al comprar:** un efecto pequeño y cálido (destello dorado y el mismo «¡Gracias, héroe!» del botón Donar) y el objeto se equipa al momento.
- **Colección:** se ve lo que tienes, lo que hay y lo que se consigue jugando, para que lo gratis también luzca.

---

## 6. Base técnica (cuando toque implementarlo)

- **Derechos en la nube:** se añade una tabla `entitlements` (cuenta, artículo, fecha y origen: compra o regalo) en el mismo backend de las cuentas y partidas en la nube. Se protege con RLS para que solo el servidor escriba.
- **El juego solo lee:** al iniciar sesión baja la lista de artículos y los desbloquea. El servidor nunca confía en lo que diga el cliente.
- **Pagos según la plataforma:**
  - **Steam:** el API de micro-transacciones de Steam, obligatorio en esa tienda.
  - **itch.io o la web:** checkout de Stripe o PayPal, y un webhook que escribe en `entitlements`.
  - **Móvil (si llega):** la tienda de Google o Apple, obligatorio en esas plataformas.
- **Catálogo en datos:** un JSON con id, nombre, precio, sprite y tipo. Así se añaden artículos sin recompilar.
- **Sin conexión:** lo comprado se guarda en caché local firmada, para que funcione aunque no haya internet.
- **Reembolsos:** si se devuelve un pago, se marca el derecho como revocado y el objeto se desequipa sin borrar nada de la partida.

---

## 7. Legal y confianza

- Hacen falta **términos de compra y política de reembolsos** visibles en la tienda y en la web.
- Hay que fijarse en la edad mínima y las leyes de cada país. Sin cajas de botín se evitan la mayoría de problemas, como en Bélgica o Países Bajos.
- Conviene publicar en la web la promesa «Nunca pagar para ganar» con estas reglas. Genera confianza y es buena publicidad.

---

## 8. Orden sugerido

1. Botón **Donar** (ya hecho, sin recompensa).
2. **Mecenas de Eryndor**: un solo producto que sirve para probar los pagos de punta a punta.
3. Estelas de rodada y capas, que es lo más visible y barato de dibujar.
4. Compañeros y gestos en línea.
5. El Bazar de la Linterna como tienda dentro del mundo.
