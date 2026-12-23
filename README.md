# Cubitos Rebeldes — móvil contra el jefe VR

Juego de Jonathan: **1 Quest (el jefe) + 1 móvil (el héroe)** en la
misma WiFi. Un solo proyecto Unity, **dos APK**.

## Prueba real 2026-12-22 y arreglos de esta versión

Jonathan ya compiló e instaló los dos APK. Funcionaba: conexión
WiFi móvil↔Quest, vidas Jefe 300 / Héroe 100, joystick y láser
amarillo en el móvil, y Quest en inmersivo tras activar OpenXR.

Fallaba: ventana negra flotante en Quest, suelo/bulto morado,
mandos invisibles y sin efecto en Quest, joystick chiquito.

Arreglos en el código:

- **Rol automático:** en dispositivo, si XR está activo o es una
  Quest → jefe; si no → héroe. Ya no dependes solo del símbolo
  `JEFE_QUEST`/`JEFE_MOVIL` (antes, sin símbolo, el rol quedaba
  sin elegir y salía la ventana negra 2D en VR).
- **Sin ventana negra en Quest:** nada de OnGUI/Canvas overlay en
  VR; las vidas van en carteles 3D en los dos muros de la arena.
- **Manos de jefe grandes y rojas** siguiendo los mandos
  (OpenXR / Touch Plus). Si un mando aún no da pose, la mano se
  ve delante de ti. **Gatillo o botón principal = aplastón** con
  anillo naranja; también golpe rápido hacia abajo.
- **Cámara Quest** con `TrackedPoseDriver` (Input System nuevo).
- **Entrada compatible** con Active Input Handling =
  **Input System Package** (`InputCompat.cs`); ya no se usa el
  `Input` antiguo que dejaba de funcionar con ese ajuste.
- **Arena clara** a cuadros verde/crema, muros naranjas, cielo
  claro. El héroe que ve el jefe es un **cuadrito cian con ojos
  y cartel HEROE**; el jefe que ve el móvil es un cuadrito rojo
  grande con corona.
- **Joystick móvil grande y opaco**, siempre visible, y botón
  DISPARO grande.
- Paquetes en `Packages/manifest.json`: Input System, XR Plugin
  Management y OpenXR.


## Segunda prueba real 2026-12-23 y arreglos

Funcionaba: conexión WiFi, héroe moviéndose visto desde Quest
(tras añadir **Main** a la Scene List; antes estaba vacía y el
móvil solo veía el escenario infinito).

Fallaba: profundidad 3D fatal en Quest, manos rosadas que no
seguían los mandos, y ventana negra flotante que al cerrarla
cierra el juego.

Causas probables y arreglos en el código:

- **Ajustes XR locales:** los ajustes de OpenXR (perfil Touch
  Plus, Meta Quest Support, etc.) viven en ProjectSettings de
  TU PC y **no viajan en el repo**. En el clon nuevo hay que
  rehacerlos todos (lista abajo). Sin perfil Touch Plus los
  mandos no dan pose; sin Meta Quest Support la app puede
  arrancar como panel con ventana negra.
- **Cámara XR:** TrackedPoseDriver ahora con acciones
  explícitas `<XRHMD>/centerEyePosition|Rotation`, una sola
  cámara estéreo (Both), near 0.03/far 100, sin FOV manual,
  origen de tracking Floor (con levantada automática del rig
  si el origen es "device", para no ver desde el suelo).
- **Manos:** material Unlit rojo sólido (el Standard con luz
  y Gamma lo lavaba a rosa), tamaño moderado, y pose por dos
  vías: InputDevices (XRNode) e Input System XRController.
  El cartel 3D dice **MANDOS: OK** o **MANDOS SIN POSE**.
- **Ventana negra / cierre al abrir (2026-12-23):** nada de
  OnGUI para el jefe nunca. El manifest custom que añadimos
  (`Assets/Plugins/Android/AndroidManifest.xml`, actividad
  GameActivity) hacía que la APK **móvil se cerrara al abrir**
  (compilaba e instalaba bien): si el Application Entry Point
  de tu PC no coincide con la actividad del manifest, Android
  mata la app al instante. **Retirado**: no hay manifest custom;
  Unity genera el suyo según tus ajustes y **Meta Quest
  Support** (OpenXR) inyecta la categoría VR al compilar para
  Quest. No vuelvas a añadir manifest custom sin comprobar
  antes el entry point. Además: cámara de arranque inmediata
  y cualquier error de inicio se pinta en rojo en pantalla en
  el móvil, para no cerrarse sin decir por qué.
- Colores de arena/avatares en Unlit: se ven tal cual.

### Checklist completo en el clon Coop (rehacer en tu PC)

1. Scene List con **Main** marcada (Build Profiles → Android).
2. XR Plug-in Management → Android: **OpenXR** +
   **Initialize XR on Startup** marcados.
3. OpenXR → Interaction Profiles: **Meta Quest Touch Plus**
   (añádelo con + si la lista está vacía).
4. OpenXR → Feature Groups: **Meta Quest Support** marcado.
5. Player → Other: **Active Input Handling = Input System
   Package**, **Minimum API 24**, **Color Space = Linear**
   (Gamma no vale para OpenXR y lava los colores), ARM64,
   Internet Access = Require.
6. APK Quest con OpenXR marcado; APK móvil con OpenXR
   desmarcado. Antes de entrar en Quest, cierra las apps
   abiertas para descartar la ventana fantasma del sistema.
7. Al entrar: cartel **MANDOS: OK**, manos rojas siguiendo
   los mandos, profundidad normal, sin ventana negra.

## Ajustes de Unity que ya tienes (no tocar)

Confirmados en tu PC el 2026-12-22:

- XR Plug-in Management → Android: **OpenXR** marcado e
  **Initialize XR on Startup** marcado.
- OpenXR → Interaction Profiles: **Meta Quest Touch Plus
  Controller Profile** (el de Quest 3; el Pro no hace falta).
- OpenXR Feature Groups: **Meta Quest Support** marcado.
- Player → Other Settings → **Active Input Handling: Input
  System Package**.
- Player → Other Settings → **Minimum API Level: 24** o más
  (OpenXR no compila con 23: error `minSdkVersion 23 cannot be
  smaller than version 24`).
- Target Architectures: **ARM64**. Internet Access: **Require**.

## Recompilar tras hacer pull (por partes)

1. **Pull** en tu carpeta del proyecto (TortoiseGit → Pull).
   - Si Git avisa de conflicto en `Packages/manifest.json` o
     `packages-lock.json` (porque instalaste paquetes a mano),
     elige la versión que trae el pull / la más nueva; Unity
     reinstalará los paquetes al abrir. Tus ajustes de
     ProjectSettings (OpenXR etc.) son locales y no se borran.
2. Abre el proyecto en Unity y la escena `Assets/Scenes/Main`.
   Espera a que termine de importar (barra de abajo).
3. **APK Quest:** deja OpenXR marcado (Android). El símbolo ya
   no es obligatorio, pero puedes dejar `JEFE_QUEST` en
   Player → Scripting Define Symbols. File → Build Profiles →
   Android → escena Main marcada → **Build**, guarda como
   `CubitosRebeldes-Quest.apk` e instálalo en las Quest.
4. **APK móvil:** desmarca **OpenXR** en XR Plug-in Management →
   Android (para que no arranque como VR). Símbolo opcional
   `JEFE_MOVIL`. **Build**, guarda como
   `CubitosRebeldes-Movil.apk` e instálalo en el móvil.
5. Al volver a compilar para Quest, marca OpenXR otra vez.
   Ese es el único cambio entre un APK y otro.

## Qué debes ver en esta prueba

1. Misma WiFi en Quest y móvil. Abre primero el juego en Quest.
2. **En Quest:** arena clara a cuadros, cielo claro, cartel
   «Esperando al heroe en la WiFi...», **tus dos manos rojas
   grandes** moviéndose con los mandos y **ninguna ventana
   negra**. Al apretar el gatillo sale un anillo naranja en el
   suelo aunque aún no esté el héroe.
3. **En el móvil:** «Buscando al jefe...» y luego «Conectado al
   jefe», joystick grande abajo a la izquierda, botón DISPARO
   grande, y el jefe rojo con corona enfrente.
4. Al conectar, el cartel pasa a «JEFE 300 HEROE 100». En Quest
   verás al **cuadrito cian HEROE** moverse cuando muevas el
   joystick del móvil: ese eres tú desde el móvil, no tu cabeza.
5. Dispara desde el móvil apuntando al jefe: su vida baja de
   10 en 10. En Quest, gatillo cerca del héroe: su vida baja
   de 20 en 20 y se ve el anillo naranja en los dos.
6. Alguien llega a 0 → cartel de ganador; gatillo en Quest
   para la revancha.
7. Cuéntame qué ves y qué falla (foto si puedes).

## Menú de inicio (rama `nico/menu-inicio`)

Al abrir el juego sale primero el menú **CUBITOS REBELDES**
con tres botones grandes, en el móvil y en Quest:

- **JUGAR** — empieza la partida como hasta ahora (móvil
  héroe / Quest jefe, misma WiFi). Hay que darle en los dos
  aparatos; la conexión se prepara ya con el menú abierto.
- **OPCIONES** — sensibilidad de mirada del móvil (se guarda)
  y aviso de misma WiFi, con **VOLVER**.
- **SALIR** — cierra la aplicación.

En el móvil los botones son táctiles. En Quest es un panel 3D
inmersivo delante de ti (nada de ventana 2D): mira un botón
para iluminarlo y pulsa el gatillo de cualquier mando.

### Cómo probarlo

1. Rama de integración `nico/fusion-menu-materiales`: junta
   el menú de `nico/menu-inicio` con los materiales sin rosa
   de `claude/materiales-sin-rosa` (suelo tierra, jefe
   blanco, rayo amarillo, controles táctiles arreglados).
   Con Unity cerrado, cambia a esa rama (TortoiseGit →
   Switch/Checkout) y haz pull. `main` no se ha tocado.
2. Cierra y reabre Unity para que importe `MainMenu.cs`.
   Scene List con **Main** marcada, como siempre.
3. APK móvil: Android con **OpenXR desmarcado** → Build and
   Run. Debe salir el menú sin nada rosado; prueba OPCIONES
   (mueve la sensibilidad), VOLVER y JUGAR: suelo tierra,
   jefe blanco, joystick, mirada y DISPARO con rayo
   amarillo. SALIR cierra la app.
4. APK Quest: Android con **OpenXR marcado** + **Meta Quest
   Support** marcado + perfil Touch Plus → compila e instala.
   Al entrar, panel del menú delante: mira JUGAR (se ilumina)
   y pulsa el gatillo. Sin ventana negra ni panel 2D.
5. Partida completa: JUGAR en los dos, misma WiFi, vidas
   Jefe 300 / Héroe 100 como antes.

## Si algo falla

- **Manos quietas delante de ti:** los mandos no dan pose;
  revisa Touch Plus en Interaction Profiles y que los mandos
  estén despiertos (aprieta un botón antes de abrir el juego).
- **En Quest se ve 2D:** OpenXR sin marcar en Android.
- **En el móvil arranca como VR:** desmarca OpenXR y recompila.
- **El móvil no encuentra al jefe:** misma WiFi, sin VPN,
  abre primero Quest; algunos routers bloquean el broadcast
  («aislamiento de clientes»).
- **Errores rojos al abrir:** cópiame el texto exacto.

## Qué NO está hecho todavía

Sin sonido, sin más de 1 héroe, sin online fuera de casa.
Personajes cuadritos básicos (ojos y corona), sin animaciones.
Idea futura guardada (no construir aún): modo tipo Among Us
móvil + Quest, VR como impostor y móviles como buenos.

## Estructura

- `Assets/Scripts/GameManager.cs` — partida, rol automático,
  arena, carteles, avatares cuadrito.
- `Assets/Scripts/BossController.cs` — jefe Quest (cámara XR,
  manos/mandos, aplastón).
- `Assets/Scripts/HeroController.cs` — héroe móvil (joystick,
  disparo).
- `Assets/Scripts/MainMenu.cs` — menú de inicio
  JUGAR/OPCIONES/SALIR (móvil táctil, Quest panel 3D con
  mirada + gatillo).
- `Assets/Scripts/InputCompat.cs` — entrada Input System nuevo
  y antiguo.
- `Assets/Scripts/LanLink.cs` — red local UDP (puerto 47831).
- `Assets/Scripts/NetUtil.cs` — formato de mensajes.
- `Assets/Scenes/Main.unity` — escena con el objeto Bootstrap.
