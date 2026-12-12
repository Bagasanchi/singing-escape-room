using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

// Builds a Development player for the speed test (run it with -perfbench). Not used for normal builds.
public static class PerfBuild
{
    public static void Build()
    {
        bool timing = PlayerSettings.enableFrameTimingStats;
        PlayerSettings.enableFrameTimingStats = true;
        try {
            string output = Environment.GetEnvironmentVariable("PERF_BUILD") ?? "Builds/Perf/Singing Escape Room.exe";
            var report = BuildPipeline.BuildPlayer(EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes), output,
                BuildTarget.StandaloneWindows64, BuildOptions.Development);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
        } finally {
            PlayerSettings.enableFrameTimingStats = timing;
        }
    }
}
