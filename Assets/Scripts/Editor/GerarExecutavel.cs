#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Gera o jogo para Windows (.exe) fora do Unity, numa pasta ao lado do projeto:
//   Desktop\Alchemist\Grandmaster Alchemist (Build)\Grandmaster Alchemist.exe
// Usa as cenas marcadas em File > Build Profiles (MainMenu primeiro).
// Menu Ferramentas/Build/Gerar .exe (Windows); também dispara sozinho se existir Temp/gerar_exe.txt
// (fora do Play). Resultado em Prints/build.txt.
[InitializeOnLoad]
public static class GerarExecutavel
{
    private const string NomePasta = "Grandmaster Alchemist (Build)";
    private const string NomeExe = "Grandmaster Alchemist.exe";
    private static readonly string Gatilho = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "gerar_exe.txt");

    static GerarExecutavel()
    {
        EditorApplication.update += Vigiar;
    }

    private static void Vigiar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || !File.Exists(Gatilho)) return;
        File.Delete(Gatilho);
        // espera o editor terminar o quadro atual antes de travar no build
        EditorApplication.delayCall += Gerar;
    }

    // A pasta "Alchemist" da Área de Trabalho, que guarda o projeto.
    public static string PastaSaida => Path.Combine(Directory.GetParent(Directory.GetCurrentDirectory()).FullName, NomePasta);

    [MenuItem("Ferramentas/Build/Gerar .exe (Windows)")]
    public static void Gerar()
    {
        string[] cenas = EditorBuildSettings.scenes.Where(c => c.enabled).Select(c => c.path).ToArray();
        string exe = Path.Combine(PastaSaida, NomeExe);
        Directory.CreateDirectory(PastaSaida);
        Log($"== build {DateTime.Now:dd/MM HH:mm:ss} ==\ncenas: {string.Join(", ", cenas)}\nsaída: {exe}");

        var opcoes = new BuildPlayerOptions
        {
            scenes = cenas,
            locationPathName = exe,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };
        BuildReport relatorio = BuildPipeline.BuildPlayer(opcoes);
        BuildSummary r = relatorio.summary;
        Log($"resultado: {r.result} · {r.totalErrors} erro(s) · {r.totalWarnings} aviso(s) · {r.totalSize / (1024f * 1024f):0.0} MB · {r.totalTime.TotalSeconds:0} s");
        foreach (var passo in relatorio.steps)
            foreach (var msg in passo.messages)
                if (msg.type == LogType.Error || msg.type == LogType.Exception) Log("ERRO " + msg.content);
        if (r.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(exe);
    }

    private static void Log(string texto)
    {
        Debug.Log("[Build] " + texto);
        Directory.CreateDirectory("Prints");
        File.AppendAllText(Path.Combine("Prints", "build.txt"), texto + Environment.NewLine);
    }
}
#endif
