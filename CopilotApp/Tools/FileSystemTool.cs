// ============================================================================
// FileSystemTool.cs — File System Operations Tool
// ============================================================================
// PURPOSE:
//   Provides file system tools that Copilot can use to read files, search
//   for files by pattern, and list directory contents.
//
// HOW IT WORKS:
//   - "read_file": Reads and returns the content of a specified file.
//   - "search_files": Searches a directory for files matching a pattern.
//   - "list_directory": Lists all files and folders in a directory.
//
// SECURITY NOTE:
//   In production, you should restrict file access to specific directories
//   (sandboxing) to prevent unauthorized file system access. This demo
//   allows access to the current working directory and below.
//
// COPILOT SDK CONCEPT:
//   Multiple tools can be defined in a single class. Each public static
//   method with a [Description] becomes a separate tool that Copilot
//   can discover and invoke independently.
// ============================================================================

using System.ComponentModel;

namespace CopilotApp.Tools;

/// <summary>
/// Contains file system tools for reading, searching, and listing files.
/// Copilot can invoke these when users ask about file contents or structure.
/// </summary>
public static class FileSystemTool
{
    /// <summary>
    /// Reads the content of a file and returns it as text.
    /// </summary>
    /// <param name="filePath">Path to the file to read (relative or absolute).</param>
    /// <returns>Object containing the file path, content, and size.</returns>
    /// <remarks>
    /// If the file doesn't exist or can't be read, returns an error message
    /// instead of throwing — this lets Copilot handle the error gracefully
    /// in its response to the user.
    /// </remarks>
    [Description("Read the contents of a file at the given path")]
    public static object ReadFile(
        [Description("The file path to read (relative to current directory or absolute)")] string filePath)
    {
        try
        {
            // Resolve to full path for safety and clarity
            var fullPath = Path.GetFullPath(filePath);

            if (!File.Exists(fullPath))
            {
                return new { error = $"File not found: {filePath}", exists = false };
            }

            var content = File.ReadAllText(fullPath);
            var fileInfo = new FileInfo(fullPath);

            return new
            {
                filePath = fullPath,
                content,
                sizeBytes = fileInfo.Length,
                lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                exists = true
            };
        }
        catch (Exception ex)
        {
            // Return the error as data, not an exception.
            // Copilot will interpret this and explain it to the user.
            return new { error = ex.Message, filePath };
        }
    }

    /// <summary>
    /// Searches a directory for files matching a search pattern.
    /// </summary>
    /// <param name="directory">Directory to search in.</param>
    /// <param name="pattern">Search pattern (e.g., "*.cs", "*.txt", "README*").</param>
    /// <returns>Object containing matched file paths and count.</returns>
    [Description("Search for files in a directory matching a pattern (e.g., '*.cs', '*.txt')")]
    public static object SearchFiles(
        [Description("The directory path to search in")] string directory,
        [Description("File search pattern using wildcards (e.g., '*.cs', 'README*')")] string pattern)
    {
        try
        {
            var fullDir = Path.GetFullPath(directory);

            if (!Directory.Exists(fullDir))
            {
                return new { error = $"Directory not found: {directory}", exists = false };
            }

            // Search recursively through all subdirectories
            var files = Directory.GetFiles(fullDir, pattern, SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(fullDir, f))
                .Take(50) // Limit results to prevent overwhelming Copilot
                .ToArray();

            return new
            {
                directory = fullDir,
                pattern,
                matchCount = files.Length,
                files
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message, directory, pattern };
        }
    }

    /// <summary>
    /// Lists all files and subdirectories in a given directory.
    /// </summary>
    /// <param name="directory">Directory to list contents of.</param>
    /// <returns>Object containing arrays of files and subdirectories.</returns>
    [Description("List all files and folders in a directory")]
    public static object ListDirectory(
        [Description("The directory path to list contents of")] string directory)
    {
        try
        {
            var fullDir = Path.GetFullPath(directory);

            if (!Directory.Exists(fullDir))
            {
                return new { error = $"Directory not found: {directory}", exists = false };
            }

            var files = Directory.GetFiles(fullDir)
                .Select(Path.GetFileName)
                .ToArray();

            var folders = Directory.GetDirectories(fullDir)
                .Select(Path.GetFileName)
                .ToArray();

            return new
            {
                directory = fullDir,
                fileCount = files.Length,
                folderCount = folders.Length,
                files,
                folders
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message, directory };
        }
    }
}
