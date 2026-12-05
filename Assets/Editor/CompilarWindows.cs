using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Menú  Solar Adventure > Compilar  : genera el ejecutable de Windows (.exe) del juego.
///   Windows (.exe)              build final en  Builds/Windows/  (carpeta completa: .exe + _Data + dlls).
///   Windows (.exe) desarrollo   igual, con consola de errores y profiler (para probar, no para entregar).
///   Windows + ZIP para entregar build final y además  Builds/AventuraSolar_Windows_vX.zip  listo para compartir.
///   Abrir carpeta de builds     abre  Builds/  en el explorador de archivos.
/// Usa las escenas activas de File > Build Profiles (MainMenu primero). La carpeta Builds/ está en .gitignore.
/// También se puede llamar sin abrir el editor:
///   Unity -batchmode -quit -projectPath . -executeMethod CompilarWindows.CompilarDesdeConsola
/// </summary>
public static class CompilarWindows
{
    private const string Menu = "Solar Adventure/Compilar/";
    private const string CarpetaBuilds = "Builds";
    private const string NombreExe = "AventuraSolar.exe";

    private static string CarpetaWindows => Path.Combine(CarpetaBuilds, "Windows");

    [MenuItem(Menu + "Windows (.exe)", false, 0)]
    public static void CompilarFinal() => Compilar(false, false, true);

    [MenuItem(Menu + "Windows (.exe) desarrollo", false, 1)]
    public static void CompilarDesarrollo() => Compilar(true, false, true);

    [MenuItem(Menu + "Windows + ZIP para entregar", false, 2)]
    public static void CompilarYEmpaquetar() => Compilar(false, true, true);

    [MenuItem(Menu + "Abrir carpeta de builds", false, 20)]
    public static void AbrirCarpeta()
    {
        Directory.CreateDirectory(CarpetaBuilds);
        EditorUtility.RevealInFinder(Path.GetFullPath(CarpetaBuilds));
    }

    /// <summary>Para -executeMethod: build final + zip, y código de salida 1 si falla.</summary>
    public static void CompilarDesdeConsola()
    {
        bool ok = Compilar(false, true, false);
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
    }

    private static bool Compilar(bool desarrollo, bool zip, bool interactivo)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            Avisar(interactivo, "Falta el módulo \"Windows Build Support (Mono)\".\n\n" +
                                "Instálalo desde Unity Hub > Installs > " + Application.unityVersion +
                                " > Add modules.");
            return false;
        }

        string[] escenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (escenas.Length == 0)
        {
            Avisar(interactivo, "No hay escenas activas en File > Build Profiles.");
            return false;
        }

        if (interactivo && !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return false;

        // Se borra la build anterior para no dejar archivos viejos mezclados.
        if (Directory.Exists(CarpetaWindows)) Directory.Delete(CarpetaWindows, true);
        Directory.CreateDirectory(CarpetaWindows);

        var opciones = new BuildPlayerOptions
        {
            scenes = escenas,
            locationPathName = Path.Combine(CarpetaWindows, NombreExe),
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = desarrollo ? BuildOptions.Development | BuildOptions.AllowDebugging : BuildOptions.None
        };

        BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
        BuildSummary r = reporte.summary;

        if (r.result != BuildResult.Succeeded)
        {
            Avisar(interactivo, $"La build falló ({r.result}) con {r.totalErrors} error(es).\n" +
                                "Revisa la consola para ver el detalle.");
            return false;
        }

        string mensaje = $"Build lista en {r.totalTime.TotalSeconds:0}s " +
                         $"({r.totalSize / (1024f * 1024f):0.0} MB).\n\n{Path.GetFullPath(CarpetaWindows)}";

        if (zip)
        {
            string rutaZip = Path.Combine(CarpetaBuilds, $"AventuraSolar_Windows_v{PlayerSettings.bundleVersion}.zip");
            Empaquetar(CarpetaWindows, rutaZip);
            mensaje += $"\n\nZIP para compartir:\n{Path.GetFullPath(rutaZip)}";
        }

        Debug.Log("[CompilarWindows] " + mensaje);
        if (interactivo && EditorUtility.DisplayDialog("Compilar Windows", mensaje, "Abrir carpeta", "Cerrar"))
            AbrirCarpeta();
        return true;
    }

    /// <summary>Comprime la build sin las carpetas de depuración que Unity marca como "no distribuir".</summary>
    private static void Empaquetar(string carpeta, string rutaZip)
    {
        if (File.Exists(rutaZip)) File.Delete(rutaZip);
        string raiz = Path.GetFullPath(carpeta);

        using ZipArchive archivo = ZipFile.Open(rutaZip, ZipArchiveMode.Create);
        foreach (string f in Directory.GetFiles(raiz, "*", SearchOption.AllDirectories))
        {
            string relativo = f.Substring(raiz.Length + 1).Replace('\\', '/');
            if (relativo.Contains("_DoNotShip") || relativo.Contains("_BackUpThisFolder")) continue;
            archivo.CreateEntryFromFile(f, "AventuraSolar/" + relativo, System.IO.Compression.CompressionLevel.Optimal);
        }
    }

    private static void Avisar(bool interactivo, string texto)
    {
        Debug.LogError("[CompilarWindows] " + texto);
        if (interactivo) EditorUtility.DisplayDialog("Compilar Windows", texto, "OK");
    }
}
