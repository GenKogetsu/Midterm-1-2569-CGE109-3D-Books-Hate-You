#region Imports
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#endregion

public sealed class WindowsBuildSetup : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        var target = report.summary.platform;
        if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.StandaloneWindows)
            return;

        try
        {
            WindowsSession.Clear();
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            throw new BuildFailedException($"Could not clear the saved Windows login: {error.Message}");
        }
    }

    // For machines with Windows Mono support only. The release profile stays unchanged.
    public static void BuildMonoPlayer()
    {
        var arguments = Environment.GetCommandLineArgs();
        int option = Array.IndexOf(arguments, "-buildOutput");
        if (!Application.isBatchMode || option < 0 || option + 1 >= arguments.Length)
            throw new InvalidOperationException("Run with unity build and specify --output.");

        var output = Path.GetFullPath(arguments[option + 1]);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var target = NamedBuildTarget.Standalone;
        var previous = PlayerSettings.GetScriptingBackend(target);
        try
        {
            PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.Mono2x);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled)
                    .Select(scene => scene.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows build failed: {report.summary.result}");
            Debug.Log($"Windows player built: {output}");
        }
        finally
        {
            PlayerSettings.SetScriptingBackend(target, previous);
        }
    }
}
