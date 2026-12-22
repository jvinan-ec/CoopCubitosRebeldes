using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace JefeVR.Editor
{
    /// <summary>
    /// Compilación para GitHub Actions (game-ci/unity-builder).
    /// Uso: -jefeRole quest  -> APK Quest con símbolo JEFE_QUEST
    ///      -jefeRole movil  -> APK móvil con símbolo JEFE_MOVIL
    /// El símbolo se pasa con extraScriptingDefines, así no hace falta
    /// recompilar el Editor entre un APK y otro.
    /// </summary>
    public static class CIBuild
    {
        public static void Build()
        {
            string rol = GetArg("-jefeRole") ?? "quest";
            bool esQuest = string.Equals(rol, "quest", StringComparison.OrdinalIgnoreCase);
            string simbolo = esQuest ? "JEFE_QUEST" : "JEFE_MOVIL";
            string nombre = esQuest ? "JefeVR-Quest" : "JefeVR-Movil";

            PlayerSettings.companyName = "Jonathan";
            PlayerSettings.productName = esQuest ? "Jefe VR" : "Jefe VR Movil";
            PlayerSettings.SetApplicationIdentifier(
                BuildTargetGroup.Android,
                esQuest ? "com.jonathan.jefevr.quest" : "com.jonathan.jefevr.movil");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;

            // GameCI pasa -customBuildPath (carpeta) y -customBuildName.
            string carpeta = GetArg("-customBuildPath");
            if (string.IsNullOrEmpty(carpeta))
                carpeta = Path.Combine("build", "Android");
            Directory.CreateDirectory(carpeta);
            string salida = Path.Combine(carpeta, nombre + ".apk");

            var opciones = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = salida,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
                extraScriptingDefines = new[] { simbolo }
            };

            Debug.Log($"[CIBuild] Rol={rol} símbolo={simbolo} salida={salida}");
            BuildReport informe = BuildPipeline.BuildPlayer(opciones);
            if (informe.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[CIBuild] Compilación fallida: {informe.summary.result}");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log($"[CIBuild] APK listo: {salida} ({informe.summary.totalSize} bytes)");
        }

        private static string GetArg(string nombre)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == nombre) return args[i + 1];
            return null;
        }
    }
}
