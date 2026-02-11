// ============================================================================
// CodeReviewTool.cs — Code Review & Documentation Tool
// ============================================================================
// PURPOSE:
//   Provides code review and documentation generation capabilities.
//   Copilot can invoke these to analyze code quality, suggest improvements,
//   and generate documentation for source files.
//
// FEATURES:
//   - Analyze code for common issues (naming, complexity, structure)
//   - Generate summary documentation for a file
//   - Count lines, methods, classes in a source file
//   - Extract TODO/FIXME/HACK comments
// ============================================================================

using System.ComponentModel;
using System.Text.RegularExpressions;

namespace CopilotApp.Tools;

/// <summary>
/// Contains code review and documentation tools that Copilot can invoke
/// to help users analyze and document their codebases.
/// </summary>
public static class CodeReviewTool
{
    /// <summary>
    /// Analyzes a source file and returns code metrics and potential issues.
    /// </summary>
    [Description("Analyze a source code file for quality metrics, potential issues, and improvement suggestions")]
    public static object AnalyzeCode(
        [Description("The file path of the source code to analyze")] string filePath)
    {
        try
        {
            var fullPath = Path.GetFullPath(filePath);
            if (!File.Exists(fullPath))
                return new { error = $"File not found: {filePath}", exists = false };

            var content = File.ReadAllText(fullPath);
            var lines = File.ReadAllLines(fullPath);
            var extension = Path.GetExtension(fullPath).ToLowerInvariant();

            // Basic metrics
            int totalLines = lines.Length;
            int blankLines = lines.Count(l => string.IsNullOrWhiteSpace(l));
            int commentLines = CountCommentLines(lines, extension);
            int codeLines = totalLines - blankLines - commentLines;

            // Pattern-based analysis
            var todos = ExtractMarkers(lines, @"\b(TODO|FIXME|HACK|BUG|XXX)\b");
            var longMethods = FindLongBlocks(lines, extension);
            var complexity = EstimateComplexity(content, extension);

            return new
            {
                filePath = fullPath,
                language = GetLanguageName(extension),
                metrics = new
                {
                    totalLines,
                    codeLines,
                    commentLines,
                    blankLines,
                    commentRatio = totalLines > 0 ? $"{(double)commentLines / totalLines * 100:F1}%" : "0%"
                },
                complexity = new
                {
                    level = complexity.level,
                    score = complexity.score,
                    details = complexity.details
                },
                issues = new
                {
                    todoCount = todos.Count,
                    todos = todos.Take(20).ToArray(),
                    longBlocks = longMethods.Take(10).ToArray()
                },
                summary = $"File has {codeLines} code lines, {commentLines} comments ({(totalLines > 0 ? (double)commentLines / totalLines * 100 : 0):F0}% coverage), complexity: {complexity.level}"
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message, filePath };
        }
    }

    /// <summary>
    /// Generates a documentation summary for a source code file.
    /// </summary>
    [Description("Generate a documentation summary for a source code file including structure, classes, methods, and purpose")]
    public static object GenerateDocSummary(
        [Description("The file path of the source code to document")] string filePath)
    {
        try
        {
            var fullPath = Path.GetFullPath(filePath);
            if (!File.Exists(fullPath))
                return new { error = $"File not found: {filePath}", exists = false };

            var content = File.ReadAllText(fullPath);
            var lines = File.ReadAllLines(fullPath);
            var extension = Path.GetExtension(fullPath).ToLowerInvariant();

            var classes = ExtractPatterns(content, @"(?:public|internal|private|protected)\s+(?:static\s+)?(?:abstract\s+)?(?:sealed\s+)?class\s+(\w+)");
            var interfaces = ExtractPatterns(content, @"(?:public|internal)\s+interface\s+(\w+)");
            var methods = ExtractPatterns(content, @"(?:public|private|protected|internal)\s+(?:static\s+)?(?:async\s+)?(?:virtual\s+)?(?:override\s+)?[\w<>\[\],\s]+?\s+(\w+)\s*\(");
            var properties = ExtractPatterns(content, @"(?:public|private|protected|internal)\s+(?:static\s+)?[\w<>\[\]?]+\s+(\w+)\s*\{");
            var namespaces = ExtractPatterns(content, @"namespace\s+([\w.]+)");
            var usings = ExtractPatterns(content, @"using\s+([\w.]+)\s*;");

            return new
            {
                filePath = fullPath,
                fileName = Path.GetFileName(fullPath),
                language = GetLanguageName(extension),
                structure = new
                {
                    namespaces = namespaces.Distinct().ToArray(),
                    dependencies = usings.Distinct().ToArray(),
                    classes = classes.Distinct().ToArray(),
                    interfaces = interfaces.Distinct().ToArray(),
                    methods = methods.Distinct().Take(30).ToArray(),
                    properties = properties.Distinct().Take(30).ToArray()
                },
                lineCount = lines.Length,
                generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message, filePath };
        }
    }

    /// <summary>
    /// Scans a directory for code quality issues across multiple files.
    /// </summary>
    [Description("Scan an entire directory for code quality issues, TODOs, and metrics across all source files")]
    public static object ScanDirectory(
        [Description("The directory path to scan for code quality")] string directory,
        [Description("File pattern to scan (e.g., '*.cs', '*.py', '*.js')")] string pattern = "*.cs")
    {
        try
        {
            var fullDir = Path.GetFullPath(directory);
            if (!Directory.Exists(fullDir))
                return new { error = $"Directory not found: {directory}", exists = false };

            var files = Directory.GetFiles(fullDir, pattern, SearchOption.AllDirectories);
            int totalLines = 0, totalCode = 0, totalComments = 0, totalTodos = 0;
            var fileResults = new List<object>();

            foreach (var file in files.Take(50))
            {
                var lines = File.ReadAllLines(file);
                var ext = Path.GetExtension(file).ToLowerInvariant();
                int code = lines.Length - lines.Count(l => string.IsNullOrWhiteSpace(l)) - CountCommentLines(lines, ext);
                int comments = CountCommentLines(lines, ext);
                var todos = ExtractMarkers(lines, @"\b(TODO|FIXME|HACK|BUG)\b");

                totalLines += lines.Length;
                totalCode += code;
                totalComments += comments;
                totalTodos += todos.Count;

                fileResults.Add(new
                {
                    file = Path.GetRelativePath(fullDir, file),
                    lines = lines.Length,
                    codeLines = code,
                    todos = todos.Count
                });
            }

            return new
            {
                directory = fullDir,
                pattern,
                filesScanned = files.Length,
                totals = new { totalLines, totalCode, totalComments, totalTodos },
                files = fileResults.ToArray()
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message, directory };
        }
    }

    // ── Helper Methods ──

    private static int CountCommentLines(string[] lines, string ext)
    {
        int count = 0;
        bool inBlock = false;
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (ext is ".cs" or ".js" or ".ts" or ".java" or ".cpp" or ".c")
            {
                if (trimmed.StartsWith("/*")) inBlock = true;
                if (inBlock) { count++; if (trimmed.Contains("*/")) inBlock = false; continue; }
                if (trimmed.StartsWith("//")) count++;
            }
            else if (ext is ".py")
            {
                if (trimmed.StartsWith("#")) count++;
                if (trimmed.StartsWith("\"\"\"") || trimmed.StartsWith("'''")) { inBlock = !inBlock; count++; continue; }
                if (inBlock) count++;
            }
        }
        return count;
    }

    private static List<string> ExtractMarkers(string[] lines, string pattern)
    {
        var results = new List<string>();
        for (int i = 0; i < lines.Length; i++)
        {
            if (Regex.IsMatch(lines[i], pattern, RegexOptions.IgnoreCase))
                results.Add($"Line {i + 1}: {lines[i].Trim()}");
        }
        return results;
    }

    private static List<string> FindLongBlocks(string[] lines, string ext, int threshold = 50)
    {
        var results = new List<string>();
        if (ext is not (".cs" or ".js" or ".ts" or ".java")) return results;

        int braceDepth = 0, blockStart = -1;
        string blockName = "";
        for (int i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            var methodMatch = Regex.Match(trimmed, @"(?:public|private|protected|internal)\s+.*?\s+(\w+)\s*\(");
            if (methodMatch.Success && braceDepth == 1)
            {
                blockName = methodMatch.Groups[1].Value;
                blockStart = i + 1;
            }
            braceDepth += trimmed.Count(c => c == '{');
            braceDepth -= trimmed.Count(c => c == '}');
            if (braceDepth == 1 && blockStart > 0)
            {
                int length = i - blockStart + 1;
                if (length > threshold)
                    results.Add($"{blockName}() at line {blockStart}: {length} lines (consider refactoring)");
                blockStart = -1;
            }
        }
        return results;
    }

    private static (string level, int score, string details) EstimateComplexity(string content, string ext)
    {
        int score = 0;
        var details = new List<string>();

        int ifs = Regex.Matches(content, @"\bif\s*\(").Count;
        int loops = Regex.Matches(content, @"\b(for|foreach|while|do)\s*[\(\{]").Count;
        int catches = Regex.Matches(content, @"\bcatch\s*\(").Count;
        int ternaries = Regex.Matches(content, @"\?.*:").Count;
        int switches = Regex.Matches(content, @"\bswitch\s*\(").Count;

        score = ifs + loops * 2 + catches + ternaries + switches * 2;
        details.Add($"Branches: {ifs} if, {switches} switch");
        details.Add($"Loops: {loops}");
        details.Add($"Error handling: {catches} catch blocks");

        string level = score switch
        {
            <= 5 => "Low",
            <= 15 => "Moderate",
            <= 30 => "High",
            _ => "Very High"
        };

        return (level, score, string.Join("; ", details));
    }

    private static List<string> ExtractPatterns(string content, string pattern)
    {
        return Regex.Matches(content, pattern)
            .Select(m => m.Groups[1].Value)
            .ToList();
    }

    private static string GetLanguageName(string ext) => ext switch
    {
        ".cs" => "C#",
        ".js" => "JavaScript",
        ".ts" => "TypeScript",
        ".py" => "Python",
        ".java" => "Java",
        ".cpp" or ".cc" => "C++",
        ".c" => "C",
        ".go" => "Go",
        ".rs" => "Rust",
        ".rb" => "Ruby",
        ".swift" => "Swift",
        ".kt" => "Kotlin",
        _ => ext.TrimStart('.')
    };
}
