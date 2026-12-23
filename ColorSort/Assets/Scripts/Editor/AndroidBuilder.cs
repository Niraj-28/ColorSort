using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ColorSortMaster.EditorTools
{
    /// <summary>
    /// Builds a sideloadable development APK. Intended for quick device testing of the
    /// rebuilt scenes; store releases should use a signed AAB from Build Profiles.
    /// </summary>
    public static class AndroidBuilder
    {
        private const string OutputFolder = "Builds";
        private const string OutputFile = "ColorSortMaster-dev.apk";

        [MenuItem("Tools/Color Sort Master/Build Development APK", priority = 20)]
        public static void BuildMenu()
        {
            string report = BuildDevelopmentApk(string.Empty);
            Debug.Log(report);
            EditorUtility.DisplayDialog("Android Build", report, "OK");
        }

        /// <summary>Builds the APK and returns a human-readable report.</summary>
        public static string BuildDevelopmentApk(string outputFileName)
        {
            var log = new StringBuilder();
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                return "ERROR: Build Settings has no enabled scenes. Run the rebuild command first.";
            }

            string fileName = string.IsNullOrEmpty(outputFileName) ? OutputFile : outputFileName;
            if (!fileName.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            {
                fileName += ".apk";
            }

            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Environment.CurrentDirectory;
            string outputDirectory = Path.Combine(projectRoot, OutputFolder);
            Directory.CreateDirectory(outputDirectory);
            string outputPath = Path.Combine(outputDirectory, fileName);

            bool previousAppBundle = EditorUserBuildSettings.buildAppBundle;
            EditorUserBuildSettings.buildAppBundle = false; // AABs cannot be sideloaded.

            try
            {
                log.AppendLine("Active target: " + EditorUserBuildSettings.activeBuildTarget +
                               " (BuildPipeline switches to Android if needed).");
                log.AppendLine("Scenes: " + string.Join(", ", scenes));
                log.AppendLine("Output: " + outputPath);

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.Development
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                log.AppendLine("Result: " + summary.result);
                log.AppendLine("Size: " + (summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB");
                log.AppendLine("Errors: " + summary.totalErrors + ", warnings: " + summary.totalWarnings);

                if (summary.result != BuildResult.Succeeded)
                {
                    log.AppendLine("ERROR: Build did not succeed. Inspect the Editor log for details.");
                }

                return log.ToString();
            }
            catch (Exception exception)
            {
                log.AppendLine("ERROR: " + exception.GetType().Name + ": " + exception.Message);
                return log.ToString();
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previousAppBundle;
            }
        }
    }
}
