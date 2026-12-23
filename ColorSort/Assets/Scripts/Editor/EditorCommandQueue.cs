using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ColorSortMaster.EditorTools
{
    /// <summary>
    /// Lets an external process drive the open Unity Editor without touching the UI.
    ///
    /// The project is normally opened through Unity Hub (which supplies the licence token).
    /// While that Editor is open, this poller watches
    /// <c>Library/ColorSortAutomation/command.txt</c> once per second. Writing a command there
    /// (for example <c>rebuild</c>) executes it and writes a report to
    /// <c>Library/ColorSortAutomation/result.txt</c>. Editor-only and inert in player builds.
    ///
    /// Supported commands:
    ///   rebuild          - regenerate art + prefab + all scenes + player settings
    ///   rebuild_scenes   - rebuild scenes only (keeps the generated art)
    ///   art              - regenerate procedural art only
    ///   validate         - run the AdMob/Play readiness checks
    ///   build_android    - build a development APK to Builds/ColorSortMaster-dev.apk
    ///   exit             - close the Editor
    /// </summary>
    [InitializeOnLoad]
    internal static class EditorCommandQueue
    {
        private const string CommandRelativePath = "Library/ColorSortAutomation/command.txt";
        private const string ResultRelativePath = "Library/ColorSortAutomation/result.txt";

        private static double _nextPoll;
        private static bool _busy;

        static EditorCommandQueue()
        {
            EditorApplication.update += Poll;
        }

        private static string ProjectRoot =>
            Directory.GetParent(Application.dataPath)?.FullName ?? Environment.CurrentDirectory;

        private static string CommandPath => Path.Combine(ProjectRoot, CommandRelativePath);
        private static string ResultPath => Path.Combine(ProjectRoot, ResultRelativePath);

        private static void Poll()
        {
            if (_busy) return;

            double now = EditorApplication.timeSinceStartup;
            if (now < _nextPoll) return;
            _nextPoll = now + 0.75;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!File.Exists(CommandPath)) return;

            string raw;
            try
            {
                raw = File.ReadAllText(CommandPath).Trim();
                File.Delete(CommandPath);
            }
            catch (IOException)
            {
                return; // Still being written; try again next tick.
            }

            if (string.IsNullOrEmpty(raw)) return;

            _busy = true;
            Execute(raw);
        }

        private static void Execute(string raw)
        {
            string[] parts = raw.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
            string command = parts.Length > 0 ? parts[0].ToLowerInvariant() : string.Empty;
            string argument = parts.Length > 1 ? parts[1].Trim() : string.Empty;

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                // Leave play mode, then put the command back so it runs once the Editor is idle.
                EditorApplication.isPlaying = false;
                File.WriteAllText(CommandPath, raw);
                _busy = false;
                return;
            }

            var report = new StringBuilder();
            report.AppendLine("COMMAND: " + command);
            report.AppendLine("STARTED: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            int exitCode = 0;
            try
            {
                switch (command)
                {
                    case "rebuild":
                        PrepareScenesForRebuild();
                        ColorSortSetupWizard.BuildAll();
                        report.AppendLine("RESULT: OK - art, prefab, scenes and player settings rebuilt.");
                        break;

                    case "rebuild_scenes":
                        PrepareScenesForRebuild();
                        ColorSortSetupWizard.RebuildScenesOnly();
                        report.AppendLine("RESULT: OK - scenes rebuilt.");
                        break;

                    case "art":
                        ProceduralArt.GenerateAll();
                        report.AppendLine("RESULT: OK - procedural art regenerated.");
                        break;

                    case "validate":
                        report.AppendLine(AdMobValidator.ValidateAndFormat());
                        report.AppendLine("RESULT: OK - validation finished (read the lines above).");
                        break;

                    case "build_android":
                        report.AppendLine(AndroidBuilder.BuildDevelopmentApk(argument));
                        report.AppendLine("RESULT: OK - build finished (read the lines above).");
                        break;

                    case "exit":
                        report.AppendLine("RESULT: OK - closing Editor.");
                        WriteReport(report);
                        EditorApplication.Exit(0);
                        return;

                    default:
                        report.AppendLine("RESULT: ERROR - unknown command '" + command + "'.");
                        exitCode = 2;
                        break;
                }
            }
            catch (Exception exception)
            {
                report.AppendLine("RESULT: FAILED - " + exception.GetType().Name + ": " + exception.Message);
                report.AppendLine(exception.StackTrace);
                exitCode = 1;
                Debug.LogException(exception);
            }

            ColorSortSetupWizard.AutomationMode = false;
            report.AppendLine("FINISHED: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            WriteReport(report);
            _busy = false;

            if (exitCode != 0)
            {
                Debug.LogError("[CommandQueue] Command '" + command + "' failed. See Library/ColorSortAutomation/result.txt.");
            }
        }

        private static void PrepareScenesForRebuild()
        {
            // The wizard must never block on a "save modified scenes?" dialog during automation.
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty && !string.IsNullOrEmpty(scene.path))
                {
                    EditorSceneManager.SaveScene(scene);
                }
            }

            // Suppress the wizard's "save modified scenes?" dialog while driven externally.
            ColorSortSetupWizard.AutomationMode = true;
        }

        private static void WriteReport(StringBuilder report)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ResultPath) ?? ProjectRoot);
                File.WriteAllText(ResultPath, report.ToString());
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[CommandQueue] Could not write result file: " + exception.Message);
            }

            Debug.Log("[CommandQueue]\n" + report);
        }
    }
}
