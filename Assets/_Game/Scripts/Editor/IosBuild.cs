using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BottleSort.Editor
{
    public static class IosBuild
    {
        const string TeamId = "R5XS5RNF88";
        const string OutputPath = "Builds/iOS";

        [MenuItem("Bottle Sort/Build iOS (Xcode)")]
        public static void Build()
        {
            PlayerSettings.iOS.appleDeveloperTeamID = TeamId;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.iOS,
                options = BuildOptions.None
            });

            Debug.Log($"iOS build: {report.summary.result}, {report.summary.totalErrors} errors");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
