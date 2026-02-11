// ============================================================================
// GitPushHelper.cs — Automated Git Push Workflow
// ============================================================================
// PURPOSE:
//   Automates the entire git push workflow when the user types "push".
//   The CLI asks only for the remote repository URL, then handles:
//     1. git init (if not already initialized)
//     2. git add .
//     3. git commit -m "<message>"
//     4. git remote add origin <url> (or update existing)
//     5. git branch -M main
//     6. git push -u origin main
//
//   All commands run automatically — the user just provides the URL.
// ============================================================================

using System.Diagnostics;

namespace CopilotApp;

/// <summary>
/// Handles the automated git init → add → commit → remote → push workflow.
/// </summary>
public static class GitPushHelper
{
    /// <summary>
    /// Runs the full push workflow: init, add, commit, set remote, push.
    /// </summary>
    /// <param name="workingDirectory">The project root directory.</param>
    public static async Task RunPushWorkflow(string workingDirectory)
    {
        Console.WriteLine();
        ConsoleUI.ShowStatus("═══ Git Push Workflow ═══", ConsoleColor.Cyan);
        Console.WriteLine();

        // ── Step 0: Ask for the remote URL ──
        ConsoleUI.ShowStatus("Enter the remote repository URL:", ConsoleColor.Yellow);
        WritePrompt("URL > ");
        var remoteUrl = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(remoteUrl))
        {
            ConsoleUI.ShowError("No URL provided. Push cancelled.");
            return;
        }

        // Validate URL format
        if (!remoteUrl.StartsWith("https://") && !remoteUrl.StartsWith("git@") && !remoteUrl.EndsWith(".git"))
        {
            ConsoleUI.ShowError("Invalid URL format. Expected https://... or git@... URL.");
            return;
        }

        // ── Step 1: Check if git is already initialized ──
        ConsoleUI.ShowStatus("Step 1/6: Checking git repository...", ConsoleColor.DarkGray);
        var isRepo = await RunGitCommand("rev-parse --is-inside-work-tree", workingDirectory);

        if (!isRepo.success)
        {
            ConsoleUI.ShowStatus("Initializing new git repository...", ConsoleColor.Yellow);
            var init = await RunGitCommand("init", workingDirectory);
            if (!init.success)
            {
                ConsoleUI.ShowError($"Failed to initialize git: {init.error}");
                return;
            }
            ConsoleUI.ShowSuccess("Git repository initialized.");
        }
        else
        {
            ConsoleUI.ShowSuccess("Git repository already initialized.");
        }

        // ── Step 2: Create .gitignore if missing ──
        ConsoleUI.ShowStatus("Step 2/6: Checking .gitignore...", ConsoleColor.DarkGray);
        var gitignorePath = Path.Combine(workingDirectory, ".gitignore");
        if (!File.Exists(gitignorePath))
        {
            ConsoleUI.ShowStatus("Creating .gitignore...", ConsoleColor.Yellow);
            await File.WriteAllTextAsync(gitignorePath, GetDefaultGitignore());
            ConsoleUI.ShowSuccess(".gitignore created.");
        }
        else
        {
            ConsoleUI.ShowSuccess(".gitignore already exists.");
        }

        // ── Step 3: Stage all files ──
        ConsoleUI.ShowStatus("Step 3/6: Staging all files (git add .)...", ConsoleColor.DarkGray);
        var add = await RunGitCommand("add .", workingDirectory);
        if (!add.success)
        {
            ConsoleUI.ShowError($"Failed to stage files: {add.error}");
            return;
        }
        ConsoleUI.ShowSuccess("All files staged.");

        // Show what's being committed
        var status = await RunGitCommand("status --short", workingDirectory);
        if (status.success && !string.IsNullOrWhiteSpace(status.output))
        {
            var fileCount = status.output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length;
            ConsoleUI.ShowStatus($"  {fileCount} file(s) staged for commit.", ConsoleColor.Gray);
        }

        // ── Step 4: Commit ──
        ConsoleUI.ShowStatus("Step 4/6: Committing changes...", ConsoleColor.DarkGray);

        // Check if there's anything to commit
        var diffCached = await RunGitCommand("diff --cached --quiet", workingDirectory);
        if (diffCached.success)
        {
            // Exit code 0 means no staged changes — check if there are previous commits
            var hasCommits = await RunGitCommand("log --oneline -1", workingDirectory);
            if (hasCommits.success)
            {
                ConsoleUI.ShowStatus("Nothing new to commit. Proceeding with push...", ConsoleColor.Yellow);
            }
            else
            {
                ConsoleUI.ShowError("No files to commit. Add some files first.");
                return;
            }
        }
        else
        {
            var commitMsg = $"chore: push via Copilot CLI — {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
            var commit = await RunGitCommand($"commit -m \"{commitMsg}\"", workingDirectory);
            if (!commit.success)
            {
                // Check if it's just "nothing to commit"
                if (commit.output.Contains("nothing to commit", StringComparison.OrdinalIgnoreCase))
                {
                    ConsoleUI.ShowStatus("Nothing new to commit. Proceeding...", ConsoleColor.Yellow);
                }
                else
                {
                    ConsoleUI.ShowError($"Commit failed: {commit.error}");
                    return;
                }
            }
            else
            {
                ConsoleUI.ShowSuccess($"Committed: \"{commitMsg}\"");
            }
        }

        // ── Step 5: Set remote ──
        ConsoleUI.ShowStatus("Step 5/6: Configuring remote...", ConsoleColor.DarkGray);

        // Check if 'origin' already exists
        var remoteCheck = await RunGitCommand("remote get-url origin", workingDirectory);
        if (remoteCheck.success)
        {
            if (remoteCheck.output.Trim() == remoteUrl.Trim())
            {
                ConsoleUI.ShowSuccess($"Remote 'origin' already set to: {remoteUrl}");
            }
            else
            {
                // Update existing remote
                var setUrl = await RunGitCommand($"remote set-url origin {remoteUrl}", workingDirectory);
                if (!setUrl.success)
                {
                    ConsoleUI.ShowError($"Failed to update remote: {setUrl.error}");
                    return;
                }
                ConsoleUI.ShowSuccess($"Remote 'origin' updated to: {remoteUrl}");
            }
        }
        else
        {
            // Add new remote
            var addRemote = await RunGitCommand($"remote add origin {remoteUrl}", workingDirectory);
            if (!addRemote.success)
            {
                ConsoleUI.ShowError($"Failed to add remote: {addRemote.error}");
                return;
            }
            ConsoleUI.ShowSuccess($"Remote 'origin' added: {remoteUrl}");
        }

        // ── Step 5.5: Ensure branch is 'main' ──
        var branch = await RunGitCommand("branch -M main", workingDirectory);
        if (branch.success)
        {
            ConsoleUI.ShowSuccess("Branch set to 'main'.");
        }

        // ── Step 6: Push ──
        ConsoleUI.ShowStatus("Step 6/6: Pushing to remote...", ConsoleColor.DarkGray);
        ConsoleUI.ShowStatus("  This may take a moment and may prompt for authentication...", ConsoleColor.Gray);

        var push = await RunGitCommand("push -u origin main", workingDirectory, timeoutSeconds: 120);
        if (!push.success)
        {
            // Try force push if remote has diverged
            if (push.error.Contains("rejected", StringComparison.OrdinalIgnoreCase) ||
                push.error.Contains("failed to push", StringComparison.OrdinalIgnoreCase))
            {
                ConsoleUI.ShowStatus("Push rejected — remote has existing content. Attempting force push...", ConsoleColor.Yellow);
                var forcePush = await RunGitCommand("push -u origin main --force", workingDirectory, timeoutSeconds: 120);
                if (!forcePush.success)
                {
                    ConsoleUI.ShowError($"Force push failed: {forcePush.error}");
                    ConsoleUI.ShowStatus("Tip: Check your credentials or repository permissions.", ConsoleColor.Gray);
                    return;
                }
                ConsoleUI.ShowSuccess("Force push successful!");
            }
            else
            {
                ConsoleUI.ShowError($"Push failed: {push.error}");
                ConsoleUI.ShowStatus("Tip: If this is an auth issue, run 'gh auth login' or configure your git credentials.", ConsoleColor.Gray);
                return;
            }
        }
        else
        {
            ConsoleUI.ShowSuccess("Push successful!");
        }

        // ── Done ──
        Console.WriteLine();
        ConsoleUI.ShowSuccess("═══ All done! Code pushed to GitHub. ═══");
        ConsoleUI.ShowStatus($"  Repository: {remoteUrl}", ConsoleColor.Cyan);
        Console.WriteLine();
    }

    // ── Helper: Run a git command and capture output ──
    private static async Task<(bool success, string output, string error)> RunGitCommand(
        string arguments, string workingDirectory, int timeoutSeconds = 30)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo)!;
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));

            try
            {
                await process.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                return (false, "", $"Command timed out after {timeoutSeconds}s: git {arguments}");
            }

            var stdout = await process.StandardOutput.ReadToEndAsync();
            var stderr = await process.StandardError.ReadToEndAsync();

            return (process.ExitCode == 0, stdout, stderr);
        }
        catch (Exception ex)
        {
            return (false, "", ex.Message);
        }
    }

    // ── Helper: Console prompt ──
    private static void WritePrompt(string label)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write($"  {label}");
        Console.ForegroundColor = ConsoleColor.White;
    }

    // ── Helper: Default .gitignore for .NET projects ──
    private static string GetDefaultGitignore() => """
        ## .NET
        bin/
        obj/
        *.user
        *.suo
        *.userosscache
        *.sln.docstates
        
        ## VS Code
        .vscode/
        
        ## Rider
        .idea/
        
        ## OS
        .DS_Store
        Thumbs.db
        
        ## Logs
        *.log
        
        ## Build results
        [Dd]ebug/
        [Rr]elease/
        x64/
        x86/
        
        ## NuGet
        *.nupkg
        **/packages/*
        """;
}
