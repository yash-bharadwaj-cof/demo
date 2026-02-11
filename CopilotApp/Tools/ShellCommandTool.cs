// ============================================================================
// ShellCommandTool.cs — Shell Command Execution Tool
// ============================================================================
// PURPOSE:
//   Allows Copilot to execute shell commands on the user's machine and
//   return the output. Useful for tasks like checking system info, running
//   builds, or querying installed tools.
//
// SECURITY WARNING:
//   This is a POWERFUL tool. In production, you should:
//   1. Whitelist allowed commands
//   2. Run commands in a sandbox
//   3. Require user confirmation before execution
//   4. Set resource limits (CPU, memory, time)
//
// HOW IT WORKS:
//   - Creates a new process (cmd.exe on Windows, /bin/bash on Linux/Mac)
//   - Runs the command with a 30-second timeout
//   - Captures stdout and stderr
//   - Returns the output and exit code to Copilot
//
// COPILOT SDK CONCEPT:
//   Tools can have side effects (like running commands). Copilot decides
//   WHEN to call the tool based on the user's request and the tool's
//   [Description]. The SDK handles the JSON-RPC communication automatically.
// ============================================================================

using System.ComponentModel;
using System.Diagnostics;

namespace CopilotApp.Tools;

/// <summary>
/// Provides a shell command execution tool for Copilot.
/// Copilot can run commands when users ask for system info, build tasks, etc.
/// </summary>
public static class ShellCommandTool
{
    // Maximum time a command is allowed to run before being killed
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Executes a shell command and returns the output.
    /// </summary>
    /// <param name="command">The shell command to execute.</param>
    /// <returns>Object containing stdout, stderr, exit code, and execution time.</returns>
    /// <remarks>
    /// Uses cmd.exe on Windows and /bin/bash on other platforms.
    /// The command runs with a 30-second timeout to prevent hanging.
    /// </remarks>
    [Description("Execute a shell command and return the output. Use for system info, file operations, or running build tools.")]
    public static async Task<object> RunCommand(
        [Description("The shell command to execute (e.g., 'dir', 'dotnet --version', 'git status')")] string command)
    {
        try
        {
            // Choose the right shell based on the operating system
            var isWindows = OperatingSystem.IsWindows();
            var shell = isWindows ? "cmd.exe" : "/bin/bash";
            var shellArg = isWindows ? "/c" : "-c";

            // Configure the process to capture output
            var startInfo = new ProcessStartInfo
            {
                FileName = shell,
                Arguments = $"{shellArg} {command}",
                RedirectStandardOutput = true,  // Capture stdout
                RedirectStandardError = true,    // Capture stderr
                UseShellExecute = false,         // Required for redirection
                CreateNoWindow = true            // Don't open a visible window
            };

            var stopwatch = Stopwatch.StartNew();
            using var process = Process.Start(startInfo)!;

            // Wait for the process to finish, but with a timeout
            // This prevents commands like "ping -t" from hanging forever
            using var cts = new CancellationTokenSource(CommandTimeout);

            try
            {
                await process.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                // Command took too long — kill it
                process.Kill(entireProcessTree: true);
                return new
                {
                    error = $"Command timed out after {CommandTimeout.TotalSeconds} seconds",
                    command,
                    timedOut = true
                };
            }

            stopwatch.Stop();

            var stdout = await process.StandardOutput.ReadToEndAsync();
            var stderr = await process.StandardError.ReadToEndAsync();

            return new
            {
                command,
                exitCode = process.ExitCode,
                stdout = TruncateOutput(stdout, 5000),   // Limit output size
                stderr = TruncateOutput(stderr, 2000),
                executionTimeMs = stopwatch.ElapsedMilliseconds,
                success = process.ExitCode == 0
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message, command };
        }
    }

    /// <summary>
    /// Truncates output to prevent sending too much data to Copilot.
    /// Large outputs can exceed token limits and degrade response quality.
    /// </summary>
    /// <param name="text">The text to potentially truncate.</param>
    /// <param name="maxLength">Maximum allowed length in characters.</param>
    /// <returns>The original or truncated text.</returns>
    private static string TruncateOutput(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        if (text.Length <= maxLength) return text.Trim();
        return text[..maxLength].Trim() + $"\n... [truncated, {text.Length - maxLength} chars omitted]";
    }
}
