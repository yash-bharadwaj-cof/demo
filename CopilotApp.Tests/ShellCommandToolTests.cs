// ============================================================================
// ShellCommandToolTests.cs — Unit Tests for ShellCommandTool
// ============================================================================
// TESTING LEVEL: Beginner
//
// WHAT WE TEST:
//   - Running a simple command returns output
//   - A successful command has exit code 0
//   - An invalid command returns a non-zero exit code
//   - The tool captures stdout correctly
//
// TESTING CONCEPTS USED:
//   async Task test methods — For testing asynchronous tools
//   [Fact]                  — Each test is independent
//   Assert.Contains()       — Check expected text in output
// ============================================================================

using CopilotApp.Tools;

namespace CopilotApp.Tests;

/// <summary>
/// Tests for the ShellCommandTool custom Copilot tool.
/// Tests run actual shell commands (safe, non-destructive ones).
/// </summary>
public class ShellCommandToolTests
{
    /// <summary>
    /// TEST: Running 'echo' returns the echoed text.
    /// 
    /// WHY: This is the simplest possible command. If echo doesn't work,
    /// nothing will work.
    /// </summary>
    [Fact]
    public async Task RunCommand_Echo_ReturnsOutput()
    {
        var result = await ShellCommandTool.RunCommand("echo Hello from tests");
        var resultString = result.ToString()!;

        Assert.Contains("Hello from tests", resultString);
    }

    /// <summary>
    /// TEST: A successful command has success=True and exitCode=0.
    /// </summary>
    [Fact]
    public async Task RunCommand_SuccessfulCommand_ReturnsExitCodeZero()
    {
        var result = await ShellCommandTool.RunCommand("echo OK");
        var resultString = result.ToString()!;

        Assert.Contains("success = True", resultString);
        Assert.Contains("exitCode = 0", resultString);
    }

    /// <summary>
    /// TEST: An invalid command returns a non-zero exit code or error.
    /// 
    /// WHY: Copilot needs to know when a command fails so it can tell
    /// the user and suggest alternatives.
    /// </summary>
    [Fact]
    public async Task RunCommand_InvalidCommand_ReturnsError()
    {
        // This command doesn't exist, so it should fail
        var result = await ShellCommandTool.RunCommand("thiscommanddoesnotexist12345");
        var resultString = result.ToString()!;

        // Should indicate failure (either via exitCode != 0 or error message)
        // The exact behavior depends on the shell, but it should NOT have success = True
        Assert.DoesNotContain("success = True", resultString);
    }

    /// <summary>
    /// TEST: Running 'dotnet --version' returns version info.
    /// 
    /// WHY: Validates that the tool can run real-world commands that
    /// users would actually ask Copilot to execute.
    /// </summary>
    [Fact]
    public async Task RunCommand_DotnetVersion_ReturnsVersionInfo()
    {
        var result = await ShellCommandTool.RunCommand("dotnet --version");
        var resultString = result.ToString()!;

        // Should contain a version number (digits and dots)
        Assert.Contains(".", resultString);
        Assert.Contains("success = True", resultString);
    }
}
