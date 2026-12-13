using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Kogetsu.Library.Editor;

internal enum GitAssetState { Clean, Ignored, Untracked, Modified, Renamed, Added, Deleted, Conflicted }

internal sealed class GitStatusSnapshot
{
    internal readonly Dictionary<string, GitAssetState> States = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, GitAssetState> DirectoryStates = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, string> Details = new(StringComparer.Ordinal);
    internal string Error;
    internal string RepositoryRoot;

    internal GitAssetState GetState(string path)
    {
        if (States.TryGetValue(path, out var state)) return state;
        for (var parent = path; !string.IsNullOrEmpty(parent); parent = Parent(parent))
            if (DirectoryStates.TryGetValue(parent, out state)) return state;
        return GitAssetState.Clean;
    }

    internal static string Parent(string path)
    {
        var slash = path.LastIndexOf('/');
        return slash < 0 ? string.Empty : path.Substring(0, slash);
    }

    internal static GitAssetState Classify(char index, char workingTree)
    {
        if (index == '?' && workingTree == '?') return GitAssetState.Untracked;
        if (index == '!' && workingTree == '!') return GitAssetState.Ignored;
        var pair = new string(new[] { index, workingTree });
        if (index == 'U' || workingTree == 'U' || pair == "AA" || pair == "DD") return GitAssetState.Conflicted;
        if (index == 'D' || workingTree == 'D') return GitAssetState.Deleted;
        if (index == 'A' || index == 'C') return GitAssetState.Added;
        if (index == 'R' || workingTree == 'R') return GitAssetState.Renamed;
        return GitAssetState.Modified;
    }

    internal static GitStatusSnapshot Parse(string output, string repositoryRoot, string projectRoot)
    {
        var result = new GitStatusSnapshot { RepositoryRoot = repositoryRoot };
        var prefix = projectRoot.Replace('\\', '/').TrimEnd('/') + "/";
        var entries = output.Split('\0');
        for (var i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            if (entry.Length < 4) continue;
            var x = entry[0];
            var y = entry[1];
            var path = entry.Substring(3);
            var original = string.Empty;
            // Porcelain -z emits destination first, then the source as a separate NUL record.
            if ((x == 'R' || x == 'C' || y == 'R' || y == 'C') && i + 1 < entries.Length)
                original = entries[++i];
            var fullPath = repositoryRoot.Replace('\\', '/').TrimEnd('/') + "/" + path;
            if (!fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            path = fullPath.Substring(prefix.Length);
            var isDirectory = path.EndsWith("/", StringComparison.Ordinal);
            path = path.TrimEnd('/');
            var isMeta = path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase);
            if (isMeta) path = path.Substring(0, path.Length - 5);
            var state = Classify(x, y);
            var detail = $"Git: {state}\nIndex: {Describe(x)}; Working tree: {Describe(y)}";
            if (isMeta) detail += "\nIncludes .meta changes";
            if (original.Length > 0) detail += "\nFrom: " + original;
            if (!result.States.TryGetValue(path, out var previous) || state >= previous)
            {
                result.States[path] = state;
                result.Details[path] = detail;
            }
            else if (isMeta) result.Details[path] += "\nIncludes .meta changes";
            if (isDirectory && (state == GitAssetState.Ignored || state == GitAssetState.Untracked))
                result.DirectoryStates[path] = state;
            if (state == GitAssetState.Ignored) continue;
            for (var parent = Parent(path); parent.Length > 0; parent = Parent(parent))
            {
                var aggregate = state == GitAssetState.Conflicted ? state : GitAssetState.Modified;
                if (result.States.TryGetValue(parent, out previous) && previous >= aggregate) continue;
                result.States[parent] = aggregate;
                result.Details[parent] = "Git: Contains changes";
            }
        }
        return result;
    }

    private static string Describe(char value) => value switch
    {
        ' ' => "unchanged", 'M' => "modified", 'A' => "added", 'D' => "deleted",
        'R' => "renamed", 'C' => "copied", 'U' => "unmerged", '?' => "untracked",
        '!' => "ignored", 'T' => "type changed", _ => value.ToString()
    };
}

internal static class GitStatusReader
{
    internal static GitStatusSnapshot Read(string projectRoot, CancellationToken cancellation)
    {
        try
        {
            var root = Run(projectRoot, "rev-parse --show-toplevel", cancellation).TrimEnd('\r', '\n');
            var status = Run(projectRoot,
                "-c core.quotepath=false --no-optional-locks status --porcelain=v1 -z --ignored=matching --untracked-files=normal -- .",
                cancellation);
            return GitStatusSnapshot.Parse(status, root, projectRoot);
        }
        catch (Exception exception) when (!(exception is OperationCanceledException))
        {
            return new GitStatusSnapshot { Error = exception.Message };
        }
    }

    private static string Run(string directory, string arguments, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = directory, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            }
        };
        process.Start();
        using var registration = cancellation.Register(() =>
        {
            try { if (!process.HasExited) process.Kill(); }
            catch (InvalidOperationException) { }
        });
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(15000))
        {
            process.Kill();
            throw new TimeoutException("Git status timed out after 15 seconds.");
        }
        cancellation.ThrowIfCancellationRequested();
        if (process.ExitCode != 0) throw new IOException(error.GetAwaiter().GetResult().Trim());
        return output.GetAwaiter().GetResult();
    }
}
