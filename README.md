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
- `Assets/Scripts/InputCompat.cs` — entrada Input System nuevo
  y antiguo.
- `Assets/Scripts/LanLink.cs` — red local UDP (puerto 47831).
- `Assets/Scripts/NetUtil.cs` — formato de mensajes.
- `Assets/Scenes/Main.unity` — escena con el objeto Bootstrap.
