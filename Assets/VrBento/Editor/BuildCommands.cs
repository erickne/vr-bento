using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace VrBento.EditorTools
{
    /// <summary>Builds por linha de comando (ver README).</summary>
    public static class BuildCommands
    {
        [MenuItem("VrBento/Build Android (APK)")]
        public static void Android() => Run(BuildTarget.Android, "Builds/vrbento.apk");

        [MenuItem("VrBento/Build iOS (projeto Xcode)")]
        public static void IOS() => Run(BuildTarget.iOS, "Builds/ios");

        private static void Run(BuildTarget target, string path)
        {
            ProjectSetup.Configure();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = path,
                target = target,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception($"Build {target} falhou: {report.summary.totalErrors} erro(s).");
        }
    }
}
