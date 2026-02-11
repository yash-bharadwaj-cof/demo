// ============================================================================
// GitTool.cs — Git Operations Tool (activated via @git command)
// ============================================================================
// PURPOSE:
//   Provides git operations that Copilot can invoke when the user prefixes
//   their message with "@git". Supports status, diff, log, branches,
//   stash, blame, and more.
//
// USAGE:
//   In General Chat mode, type:
//     @git show me the current status
//     @git what changed in the last 5 commits?
//     @git list all branches
//
// SECURITY NOTE:
//   All operations are read-only by default. Write operations (commit,
//   push, merge) require explicit confirmation patterns.
// ============================================================================

using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace CopilotApp.Tools;

/// <summary>
/// Contains git operations tools that Copilot can invoke when the user
/// uses the @git command prefix in General Chat mode.
/// </summary>
public static class GitTool
{
    private static readonly TimeSpan GitTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets the current git status (staged, unstaged, untracked files).
    /// </summary>
    [Description("Get the current git status showing staged, unstaged, and untracked files")]
    public static async Task<object> GetStatus(
        [Description("The directory path of the git repository (defaults to current directory)")] string directory = ".")
    {
        var statusOutput = await RunGit("status --porcelain", directory);
        var branchOutput = await RunGit("rev-parse --abbrev-ref HEAD", directory);

        if (statusOutput.error != null) return new { error = statusOutput.error };

        var staged = new List<string>();
        var unstaged = new List<string>();
        var untracked = new List<string>();

        foreach (var line in statusOutput.output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length < 3) continue;
            var indexStatus = line[0];
            var workTreeStatus = line[1];
            var fileName = line[3..].Trim();

            if (indexStatus != ' ' && indexStatus != '?') staged.Add($"{indexStatus} {fileName}");
            if (workTreeStatus != ' ' && workTreeStatus != '?') unstaged.Add($"{workTreeStatus} {fileName}");
            if (indexStatus == '?' && workTreeStatus == '?') untracked.Add(fileName);
        }

        return new
        {
            branch = branchOutput.output.Trim(),
            staged = staged.ToArray(),
            unstaged = unstaged.ToArray(),
            untracked = untracked.ToArray(),
            isClean = staged.Count == 0 && unstaged.Count == 0 && untracked.Count == 0,
            summary = $"Branch: {branchOutput.output.Trim()} | " +
                      $"{staged.Count} staged, {unstaged.Count} modified, {untracked.Count} untracked"
        };
    }

    /// <summary>
    /// Gets the git diff (staged or unstaged changes).
    /// </summary>
    [Description("Show git diff of changes — either staged (--cached) or unstaged working directory changes")]
    public static async Task<object> GetDiff(
        [Description("The directory path of the git repository")] string directory = ".",
        [Description("Set to true to show staged changes (git diff --cached), false for unstaged")] bool staged = false,
        [Description("Optional file path to limit diff to a specific file")] string? filePath = null)
    {
        var args = staged ? "diff --cached --stat" : "diff --stat";
        if (!string.IsNullOrEmpty(filePath)) args += $" -- {filePath}";

        var statOutput = await RunGit(args, directory);
        if (statOutput.error != null) return new { error = statOutput.error };

        // Get the full diff (limited)
        var fullArgs = staged ? "diff --cached" : "diff";
        if (!string.IsNullOrEmpty(filePath)) fullArgs += $" -- {filePath}";
        var diffOutput = await RunGit(fullArgs, directory);

        return new
        {
            type = staged ? "staged" : "unstaged",
            filePath = filePath ?? "(all files)",
            stats = statOutput.output.Trim(),
            diff = TruncateOutput(diffOutput.output, 8000),
            hasChanges = !string.IsNullOrWhiteSpace(diffOutput.output)
        };
    }

    /// <summary>
    /// Gets the git log (recent commit history).
    /// </summary>
    [Description("Show recent git commit history with hash, author, date, and message")]
    public static async Task<object> GetLog(
        [Description("The directory path of the git repository")] string directory = ".",
        [Description("Number of recent commits to show (default 10)")] int count = 10,
        [Description("Optional author name to filter commits")] string? author = null)
    {
        var args = $"log --oneline --pretty=format:\"%h|%an|%ar|%s\" -n {Math.Min(count, 50)}";
        if (!string.IsNullOrEmpty(author)) args += $" --author=\"{author}\"";

        var result = await RunGit(args, directory);
        if (result.error != null) return new { error = result.error };

        var commits = result.output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line =>
            {
                var parts = line.Split('|', 4);
                return new
                {
                    hash = parts.Length > 0 ? parts[0].Trim('"') : "",
                    author = parts.Length > 1 ? parts[1] : "",
                    date = parts.Length > 2 ? parts[2] : "",
                    message = parts.Length > 3 ? parts[3].Trim('"') : ""
                };
            }).ToArray();

        return new
        {
            commitCount = commits.Length,
            commits,
            summary = $"Showing {commits.Length} recent commit(s)"
        };
    }

    /// <summary>
    /// Lists all branches (local and remote).
    /// </summary>
    [Description("List all git branches — local and optionally remote branches")]
    public static async Task<object> GetBranches(
        [Description("The directory path of the git repository")] string directory = ".",
        [Description("Set to true to include remote branches")] bool includeRemote = false)
    {
        var args = includeRemote ? "branch -a" : "branch";
        var result = await RunGit(args, directory);
        if (result.error != null) return new { error = result.error };

        var currentResult = await RunGit("rev-parse --abbrev-ref HEAD", directory);

        var branches = result.output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(b => b.Trim().TrimStart('*').Trim())
            .Where(b => !string.IsNullOrEmpty(b))
            .ToArray();

        return new
        {
            currentBranch = currentResult.output.Trim(),
            branches,
            branchCount = branches.Length,
            includesRemote = includeRemote
        };
    }

    /// <summary>
    /// Shows git blame for a specific file (who changed each line).
    /// </summary>
    [Description("Show git blame for a file — who last modified each line and when")]
    public static async Task<object> GetBlame(
        [Description("The file path to blame")] string filePath,
        [Description("The directory path of the git repository")] string directory = ".",
        [Description("Starting line number (optional)")] int startLine = 0,
        [Description("Ending line number (optional)")] int endLine = 0)
    {
        var args = $"blame --line-porcelain \"{filePath}\"";
        if (startLine > 0 && endLine > 0)
            args = $"blame -L {startLine},{endLine} \"{filePath}\"";
        else if (startLine > 0)
            args = $"blame -L {startLine}, \"{filePath}\"";

        // Use short format for readability
        var shortArgs = startLine > 0 && endLine > 0
            ? $"blame -L {startLine},{endLine} \"{filePath}\""
            : $"blame \"{filePath}\"";

        var result = await RunGit(shortArgs, directory);
        if (result.error != null) return new { error = result.error };

        return new
        {
            filePath,
            blame = TruncateOutput(result.output, 6000),
            summary = $"Blame output for {filePath}"
        };
    }

    /// <summary>
    /// Shows the stash list.
    /// </summary>
    [Description("List all git stashes with their descriptions")]
    public static async Task<object> GetStashList(
        [Description("The directory path of the git repository")] string directory = ".")
    {
        var result = await RunGit("stash list", directory);
        if (result.error != null) return new { error = result.error };

        var stashes = result.output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .ToArray();

        return new
        {
            stashCount = stashes.Length,
            stashes,
            isEmpty = stashes.Length == 0
        };
    }

    /// <summary>
    /// Shows details of a specific commit.
    /// </summary>
    [Description("Show detailed information about a specific git commit including files changed")]
    public static async Task<object> GetCommitDetails(
        [Description("The commit hash (short or full)")] string commitHash,
        [Description("The directory path of the git repository")] string directory = ".")
    {
        var result = await RunGit($"show --stat --format=\"Hash: %H%nAuthor: %an <%ae>%nDate: %ad%nMessage: %s%n%b\" {commitHash}", directory);
        if (result.error != null) return new { error = result.error };

        return new
        {
            commitHash,
            details = TruncateOutput(result.output, 5000)
        };
    }

    /// <summary>
    /// Shows remote repositories configured.
    /// </summary>
    [Description("List all configured git remote repositories with their URLs")]
    public static async Task<object> GetRemotes(
        [Description("The directory path of the git repository")] string directory = ".")
    {
        var result = await RunGit("remote -v", directory);
        if (result.error != null) return new { error = result.error };

        var remotes = result.output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(r =>
            {
                var parts = r.Split('\t', 2);
                return new
                {
                    name = parts.Length > 0 ? parts[0].Trim() : "",
                    url = parts.Length > 1 ? parts[1].Trim() : ""
                };
            })
            .DistinctBy(r => r.name)
            .ToArray();

        return new
        {
            remoteCount = remotes.Length,
            remotes
        };
    }

    /// <summary>
    /// Searches commit messages for a keyword.
    /// </summary>
    [Description("Search git commit messages for a keyword or phrase")]
    public static async Task<object> SearchCommits(
        [Description("The keyword to search for in commit messages")] string keyword,
        [Description("The directory path of the git repository")] string directory = ".",
        [Description("Maximum number of results")] int maxResults = 20)
    {
        var result = await RunGit($"log --oneline --grep=\"{keyword}\" -n {Math.Min(maxResults, 50)}", directory);
        if (result.error != null) return new { error = result.error };

        var matches = result.output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .ToArray();

        return new
        {
            keyword,
            matchCount = matches.Length,
            matches,
            summary = $"Found {matches.Length} commit(s) matching \"{keyword}\""
        };
    }

    // ── Helper Methods ──

    private static async Task<(string output, string? error)> RunGit(string arguments, string directory)
    {
        try
        {
            var fullDir = Path.GetFullPath(directory);
            var startInfo = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = arguments,
                WorkingDirectory = fullDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo)!;
            using var cts = new CancellationTokenSource(GitTimeout);

            try
            {
                await process.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                return ("", $"Git command timed out after {GitTimeout.TotalSeconds} seconds");
            }

            var stdout = await process.StandardOutput.ReadToEndAsync();
            var stderr = await process.StandardError.ReadToEndAsync();

            if (process.ExitCode != 0 && !string.IsNullOrEmpty(stderr))
                return ("", $"Git error: {stderr.Trim()}");

            return (stdout, null);
        }
        catch (Exception ex)
        {
            return ("", $"Error running git: {ex.Message}");
        }
    }

    private static string TruncateOutput(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        if (text.Length <= maxLength) return text.Trim();
        return text[..maxLength].Trim() + $"\n... [truncated, {text.Length - maxLength} chars omitted]";
    }
}
