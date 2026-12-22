# Jefe VR en GitHub: compilar los APK en la nube

Objetivo: como SaberLights, subir el proyecto a GitHub y que GitHub
Actions compile los dos APK (Quest y móvil) para descargarlos y
probarlos, sin compilar en tu PC.

## Lo honesto antes de empezar

- **Unity necesita licencia también en la nube.** La licencia
  **Personal es gratuita** y sirve, pero hay que activarla con tu
  cuenta de Unity y guardar tres secretos en GitHub (abajo). Sin eso,
  la compilación falla en el primer paso. Nadie puede hacerlo por ti:
  son tu cuenta y tu contraseña, y **nunca** las pegues en el chat ni
  en el repositorio, solo en los secretos de GitHub.
- **Coste de GitHub:** en repo privado, el plan gratuito incluye cada
  mes unos 2.000 minutos de Linux; cada compilación de Unity puede
  tardar 15–40 min y son dos APK, así que da para unas cuantas
  pruebas al mes. Sin método de pago, al agotarse simplemente se para
  hasta el mes siguiente, no te cobran.
- **Primera compilación incierta:** el proyecto nunca se abrió en
  Unity. Puede fallar por la escena, por paquetes XR o por errores
  pequeños de código. Se corrige con el log de Actions, por partes.
- **XR en Quest:** el proyecto aún no lleva los paquetes
  OpenXR/Meta ni su configuración guardada (eso se genera al abrirlo
  en Unity en un PC). Hasta que esa configuración se suba al repo, el
  APK de Quest puede compilar pero verse en 2D en el visor. El APK
  del móvil no tiene ese problema.

## Tus pasos, Jonathan (una sola vez)

### 1. Crear el repositorio
1. En GitHub: **New repository** → nombre `JefeVR`, **Private**,
   **sin** README, sin .gitignore y sin licencia (vacío del todo).
2. Añade `JefeVR` a los repositorios seleccionados de la app de Muse
   (GitHub → Settings → Applications → Muse → Repository access).
3. Avísame y subo el proyecto. Ojo: el conector de Muse **no puede
   subir archivos en `.github/workflows/`** (GitHub lo rechaza), así
   que ese único archivo lo pegas tú: en el repo, **Add file →
   Create new file**, nombre `.github/workflows/build-apks.yml`, y
   pegas el contenido de ese archivo del proyecto (te lo paso listo
   para copiar). El resto lo subo yo.

### 2. Cuenta y licencia Unity (gratis)
1. Crea tu cuenta en unity.com si no la tienes.
2. Instala **Unity Hub** en tu PC, inicia sesión y en
   **Preferences → Licenses → Add → Get a free personal license**.
3. Busca el archivo de licencia `.ulf` que se crea:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
4. Abre ese archivo con el bloc de notas y copia **todo** su
   contenido. No lo subas al repo.

### 3. Secretos en GitHub
En el repo `JefeVR`: **Settings → Secrets and variables → Actions →
New repository secret**, crea estos tres, con el nombre exacto:

| Secreto | Valor |
|---|---|
| `UNITY_LICENSE` | Todo el contenido del archivo `.ulf` |
| `UNITY_EMAIL` | El correo de tu cuenta Unity |
| `UNITY_PASSWORD` | La contraseña de tu cuenta Unity |

Consejo de GameCI: si tu contraseña tiene caracteres especiales
raros puede dar problemas en la nube; una contraseña alfanumérica
funciona mejor. Si tu cuenta usa verificación en dos pasos y la
activación falla, dímelo y lo vemos.

### 4. Compilar y descargar
1. Pestaña **Actions** del repo → **Compilar APKs Jefe VR** →
   **Run workflow**. También se compila solo al subir cambios a
   `main`.
2. Al terminar en verde, dentro de la ejecución están los artefactos
   `JefeVR-Quest-apk` y `JefeVR-Movil-apk` para descargar (caducan a
   los 14 días).
3. Instala el de Quest con el modo desarrollador activado (por
   SideQuest o `adb install`) y el del móvil abriendo el APK.
4. Si sale en rojo, cópiame el error del log y lo corregimos.

## Qué hace el workflow

`.github/workflows/build-apks.yml` usa `game-ci/unity-builder@v4`
con dos trabajos en paralelo (Quest y móvil). Cada uno llama a
`Assets/Editor/CIBuild.cs` con `-jefeRole quest` o `-jefeRole movil`,
que pone el símbolo `JEFE_QUEST`/`JEFE_MOVIL`, API mínima 29, ARM64,
permiso de internet y nombre de paquete distinto por APK.
