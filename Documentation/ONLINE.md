# Juego en línea entre PC y teléfono

Hasta **8 aventureros** en el mismo mundo, mezclando Windows y Android. No hace falta abrir puertos ni estar en el mismo
wifi: todos se conectan al servidor del juego (Supabase Realtime) por una conexión segura.

## Qué se comparte y qué no

| Se comparte | Es de cada uno |
|---|---|
| Los héroes: posición, clase, arma, animaciones y vida | La partida guardada, el nivel y la bolsa |
| Los enemigos y jefes cercanos, y los golpes que reciben y dan | La experiencia y el botín: cada uno recibe lo suyo |
| La hora del día y el clima, que son los del anfitrión | La historia, las misiones y los jefes ya vencidos |

## A. Preparar el servidor (una sola vez)

El juego y la web usan el proyecto **ERYNDOR** de Supabase (`iftkeqcejulgmbdyiyli`).

1. Entra en <https://supabase.com/dashboard> y abre el proyecto **ERYNDOR**. Si pone **Paused**, pulsa **Restore project**:
   los proyectos gratuitos se pausan solos si pasan días sin uso.
2. **SQL Editor → New query**: pega entero `supabase/servidor_eryndor.sql` y pulsa **Run**. Solo añade cosas y se puede
   repetir. Los otros `.sql` de la carpeta son del servidor antiguo: no los uses aquí.
3. **Authentication → URL Configuration**:
   - *Site URL*: `https://eryndor-mu.vercel.app`
   - *Redirect URLs*: añade `https://eryndor-mu.vercel.app/**`
4. **Authentication → Email Templates → Confirm signup**: pega `supabase/correo_confirmacion.html`. El correo gratuito de
   Supabase envía muy pocos mensajes por hora; para muchos registros hace falta configurar un SMTP propio.
5. **Realtime → Settings**: comprueba que está activado. Puedes quitar *Allow public access*, porque el juego solo usa salas
   privadas.
6. Publica la web, que ya apunta a este proyecto: `cd web` y `npx vercel deploy --prod`.

> Las cuentas del servidor antiguo no pasan al nuevo: cada jugador crea la suya otra vez en la web. Las partidas guardadas en
> cada equipo no se pierden. Nunca pongas en el juego ni en la web la clave secreta (`service_role` o `sb_secret_…`).

## B. Compilar las dos versiones

Las dos tienen que salir **del mismo proyecto y con el mismo número de versión**.

- **PC:** `Tools → Release → Compilar Windows (.exe + zip para GitHub)`.
- **Teléfono:** `Tools → Release → Compilar Android (.apk para móviles)`.
  - Antes, en **Unity Hub → Installs → 6000.6.4f1 → Add modules**, instala **Android Build Support** con *OpenJDK* y
    *Android SDK & NDK Tools*.
  - Firma siempre con el mismo *keystore* (ver [ACTUALIZACIONES.md](ACTUALIZACIONES.md)). Guárdalo fuera del repositorio.

## C. Jugar juntos

**Cada jugador necesita su propia cuenta**, creada en la web y con la sesión iniciada en el juego.

**Quien invita**

1. Menú principal → **Cooperativo → Mi mundo**.
2. Elige **Sala: Pública** (la ve todo el mundo) o **Solo con código**.
3. Pulsa **Abrir mi mundo y jugar** y pasa tu código (por ejemplo `K7QX-29`).

**Quien entra**

1. Menú principal → **Cooperativo**.
2. Elige la sala en **Salas abiertas**, o escribe el código en **Unirse con código**.
3. Tu partida se carga y apareces al lado de tu amigo.

**Dentro del mundo**

- A la izquierda sale la lista de compañeros con su vida, su nivel y la distancia.
- **Toca o haz clic en un nombre** para viajar junto a esa persona. En PC, la tecla **0** te lleva con la primera.
  No funciona en pleno combate, ni si está en una casa, en el mar o en otra dimensión.
- Si se corta internet, el juego intenta volver a la sala solo durante un minuto.
- Al salir al menú principal dejas la sala. Si se va el anfitrión, sigues jugando en tu propio mundo.

## D. Lista de comprobación antes de publicar

1. Abre un mundo en el PC y entra desde el teléfono con otra cuenta.
2. Repítelo al revés: abre en el teléfono y entra desde el PC.
3. Haz una prueba con el teléfono en **datos móviles**, no en el wifi de casa.
4. Pelead juntos contra un enemigo: los dos tenéis que verlo caer y recibir experiencia.
5. Usad «viajar con el amigo» y cerrad el mundo.

## Si algo falla

| Mensaje | Qué hacer |
|---|---|
| «Sin conexión. Revisa tu internet.» y el internet va bien | El proyecto de Supabase está pausado: paso A1 |
| «Falta preparar…» | Falta ejecutar el SQL: paso A2 |
| «El servidor no deja abrir la sala» | Ejecuta `servidor_eryndor.sql`: paso A2 |
| «Tenéis versiones distintas del juego» | Instalad la misma versión los dos |
| «Tu amigo no responde» | Tiene que estar con el juego abierto y su mundo abierto |

## Límites

- El plan gratuito de Supabase permite unas 200 personas conectadas a la vez y unos 100 mensajes por segundo **entre todas
  las salas**. El juego envía menos cuantos más sois: 8 veces por segundo con 2 o 3 personas y algo más de una con 8. Con
  grupos grandes el movimiento de los demás se ve menos fino. Para muchas salas a la vez hace falta el plan Pro.
- Los siervos invocados, las mascotas y los colores del héroe solo los ve su dueño.
- Cada equipo calcula sus propios golpes, así que en una sala pública alguien podría hacer trampas.

## Para desarrollar

| Archivo | Qué hace |
|---|---|
| `Assets/Game/Scripts/Online/LiveSocket.cs` | La conexión: WebSocket y protocolo de Realtime |
| `Assets/Game/Scripts/Online/LiveCoop.cs` | La sala: entrar, reconectar, enviar y recibir |
| `Assets/Game/Scripts/Online/LiveCoop.Foes.cs` | Los enemigos compartidos |
| `Assets/Game/Scripts/Online/RemoteHero.cs` | El héroe de otro jugador |
| `Assets/Game/Scripts/Online/CoopHud.cs` | Nombres y lista de compañeros |

Al cambiar lo que se envía, sube `LiveCoop.Protocol`: así las versiones viejas reciben un aviso en vez de fallar.
Las pruebas `CoopLiveTests` usan un servidor local; arráncalo antes con `python Tools/online/relevo.py`.
