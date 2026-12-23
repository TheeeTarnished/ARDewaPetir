using UnityEditor;
using UnityEngine;

public static class BuildProjek
{
    [MenuItem("Build/iOS (project Xcode)")]
    public static void IOS() => Jalankan("Build_iOS", BuildTarget.iOS);

    [MenuItem("Build/Android (APK)")]
    public static void Android() => Jalankan("ARDewaPetir.apk", BuildTarget.Android);

    static void Jalankan(string keluaran, BuildTarget target)
    {
        var laporan = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, keluaran, target, BuildOptions.None);
        Debug.Log($"BUILD_HASIL {target}: {laporan.summary.result}, error {laporan.summary.totalErrors}");
        if (Application.isBatchMode && laporan.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
