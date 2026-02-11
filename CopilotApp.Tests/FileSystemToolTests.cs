// ============================================================================
// FileSystemToolTests.cs — Unit Tests for FileSystemTool
// ============================================================================
// TESTING LEVEL: Beginner
//
// WHAT WE TEST:
//   - Reading a file that exists returns its content
//   - Reading a file that doesn't exist returns an error (not an exception)
//   - Listing a directory returns files and folders
//   - Searching for files with patterns works correctly
//
// TESTING CONCEPTS USED:
//   IDisposable / Dispose() — Clean up temp files after tests
//   File.WriteAllText()      — Create test files for testing
//   Path.GetTempPath()       — Use the system temp directory for safety
//   Assert.Contains()        — Verify expected content exists in result
// ============================================================================

using CopilotApp.Tools;

namespace CopilotApp.Tests;

/// <summary>
/// Tests for the FileSystemTool custom Copilot tool.
/// Uses temporary files/directories to test file operations safely.
/// </summary>
public class FileSystemToolTests : IDisposable
{
    // ── Test setup: create a temporary directory for each test run ──
    // Using a unique temp directory ensures tests don't interfere
    // with each other or with the user's actual files.
    private readonly string _testDir;

    /// <summary>
    /// Constructor runs BEFORE each test method.
    /// Creates a clean temp directory with test files.
    /// </summary>
    public FileSystemToolTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "CopilotAppTests_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_testDir);

        // Create some test files for our tests to work with
        File.WriteAllText(Path.Combine(_testDir, "hello.txt"), "Hello, World!");
        File.WriteAllText(Path.Combine(_testDir, "data.csv"), "name,age\nAlice,30\nBob,25");
        File.WriteAllText(Path.Combine(_testDir, "notes.txt"), "Some notes here");
        Directory.CreateDirectory(Path.Combine(_testDir, "subfolder"));
        File.WriteAllText(Path.Combine(_testDir, "subfolder", "deep.txt"), "Deep file");
    }

    /// <summary>
    /// Dispose runs AFTER each test method.
    /// Cleans up the temporary directory so we don't leave junk files behind.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(_testDir))
        {
            Directory.Delete(_testDir, recursive: true);
        }
    }

    // ── ReadFile Tests ──

    /// <summary>
    /// TEST: ReadFile returns the content of an existing file.
    /// </summary>
    [Fact]
    public void ReadFile_ExistingFile_ReturnsContent()
    {
        var filePath = Path.Combine(_testDir, "hello.txt");

        var result = FileSystemTool.ReadFile(filePath);
        var resultString = result.ToString()!;

        // The result should contain the file's content
        Assert.Contains("Hello, World!", resultString);
        // And indicate the file exists
        Assert.Contains("True", resultString); // exists = true
    }

    /// <summary>
    /// TEST: ReadFile handles missing files gracefully (returns error, not exception).
    /// 
    /// WHY: When Copilot calls a tool, exceptions crash the tool handler.
    /// Returning an error object lets Copilot explain the problem to the user.
    /// </summary>
    [Fact]
    public void ReadFile_NonExistentFile_ReturnsError()
    {
        var result = FileSystemTool.ReadFile("/nonexistent/file.txt");
        var resultString = result.ToString()!;

        Assert.Contains("not found", resultString, StringComparison.OrdinalIgnoreCase);
    }

    // ── ListDirectory Tests ──

    /// <summary>
    /// TEST: ListDirectory returns files and folders in a directory.
    /// </summary>
    [Fact]
    public void ListDirectory_ReturnsFilesAndFolders()
    {
        var result = FileSystemTool.ListDirectory(_testDir);
        var resultString = result.ToString()!;

        // Should list our test files
        Assert.Contains("hello.txt", resultString);
        Assert.Contains("data.csv", resultString);
        // Should list our test subfolder
        Assert.Contains("subfolder", resultString);
    }

    /// <summary>
    /// TEST: ListDirectory handles non-existent directories gracefully.
    /// </summary>
    [Fact]
    public void ListDirectory_NonExistentDir_ReturnsError()
    {
        var result = FileSystemTool.ListDirectory("/this/does/not/exist");
        var resultString = result.ToString()!;

        Assert.Contains("not found", resultString, StringComparison.OrdinalIgnoreCase);
    }

    // ── SearchFiles Tests ──

    /// <summary>
    /// TEST: SearchFiles finds files matching a wildcard pattern.
    /// </summary>
    [Fact]
    public void SearchFiles_MatchingPattern_ReturnsFiles()
    {
        var result = FileSystemTool.SearchFiles(_testDir, "*.txt");
        var resultString = result.ToString()!;

        // Should find our .txt files
        Assert.Contains("hello.txt", resultString);
        Assert.Contains("notes.txt", resultString);
    }

    /// <summary>
    /// TEST: SearchFiles returns empty results for non-matching patterns.
    /// </summary>
    [Fact]
    public void SearchFiles_NoMatch_ReturnsEmptyResults()
    {
        var result = FileSystemTool.SearchFiles(_testDir, "*.xyz");
        var resultString = result.ToString()!;

        // Should indicate zero matches
        Assert.Contains("0", resultString);
    }

    /// <summary>
    /// TEST: SearchFiles finds files in subdirectories (recursive search).
    /// </summary>
    [Fact]
    public void SearchFiles_Recursive_FindsDeepFiles()
    {
        var result = FileSystemTool.SearchFiles(_testDir, "deep.txt");
        var resultString = result.ToString()!;

        // Should find the file inside the subfolder
        Assert.Contains("deep.txt", resultString);
    }
}
