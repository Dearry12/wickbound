using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Menu Wickbound > Build Mac. Hasilnya di folder Wickbound-build, di sebelah folder proyek,
// jadi tidak pernah ikut masuk ke git.
public static class WickboundBuild
{
    [MenuItem("Wickbound/Build Mac")]
    public static void BuildMac()
    {
        string projects = Directory.GetParent(Application.dataPath).Parent.FullName;
        string output = Path.Combine(projects, "Wickbound-build", "Wickbound.app");

        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
            locationPathName = output,
            target = BuildTarget.StandaloneOSX,
        };

        BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
        if (summary.result != BuildResult.Succeeded) throw new BuildFailedException($"Build gagal: {summary.totalErrors} error");

        Debug.Log($"Build selesai: {output}");
    }
}
