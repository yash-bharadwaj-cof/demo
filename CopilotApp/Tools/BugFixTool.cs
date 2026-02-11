// ============================================================================
// BugFixTool.cs — Bug Detection, Error Analysis & Fix Suggestion Tool
// ============================================================================
// PURPOSE:
//   Provides bug detection and error analysis capabilities for Copilot.
//   Analyzes source files for common bug patterns, parses error logs,
//   and provides structured information to help Copilot suggest fixes.
//
// FEATURES:
//   - Detect common bug patterns (null refs, resource leaks, etc.)
//   - Parse error/exception messages and stack traces
//   - Analyze build output for errors and warnings
//   - Find potential issues in a code file
// ============================================================================

using System.ComponentModel;
using System.Text.RegularExpressions;

namespace CopilotApp.Tools;

/// <summary>
/// Contains bug detection and error analysis tools that Copilot can invoke
/// to help users find and fix bugs in their code.
/// </summary>
public static class BugFixTool
{
    /// <summary>
    /// Analyzes a source file for common bug patterns and potential issues.
    /// </summary>
    [Description("Analyze a source code file for common bug patterns, potential null references, resource leaks, and other issues")]
    public static object DetectBugs(
        [Description("The file path of the source code to analyze for bugs")] string filePath)
    {
        try
        {
            var fullPath = Path.GetFullPath(filePath);
            if (!File.Exists(fullPath))
                return new { error = $"File not found: {filePath}", exists = false };

            var content = File.ReadAllText(fullPath);
            var lines = File.ReadAllLines(fullPath);
            var ext = Path.GetExtension(fullPath).ToLowerInvariant();

            var issues = new List<object>();

            // Check for common bug patterns based on language
            if (ext is ".cs" or ".java")
            {
                // Potential null reference issues
                FindPattern(lines, issues, @"\.ToString\(\)", "Potential NullReferenceException",
                    "Calling .ToString() without null check — consider using ?.ToString() or null check", "warning");

                // Empty catch blocks (swallowed exceptions)
                FindEmptyCatches(lines, issues);

                // Unused variables (simple heuristic)
                FindPattern(lines, issues, @"var\s+_\w+\s*=", "Possibly unused variable",
                    "Variable starting with underscore assigned but may not be used", "info");

                // Hardcoded credentials
                FindPattern(lines, issues, @"(password|secret|apikey|api_key|token)\s*=\s*""[^""]+""",
                    "Hardcoded credential detected",
                    "Sensitive value is hardcoded — use environment variables or secret manager", "critical");

                // Missing dispose / using
                FindPattern(lines, issues, @"new\s+(HttpClient|SqlConnection|FileStream|StreamReader|StreamWriter)\s*\(",
                    "Disposable object created",
                    "IDisposable object created — ensure it's in a 'using' block or properly disposed", "warning");

                // Async void (except event handlers)
                FindPattern(lines, issues, @"async\s+void\s+(?!On)", "Async void method",
                    "async void methods cannot be awaited and exceptions cannot be caught — use async Task instead", "warning");

                // Thread.Sleep in async code
                FindPattern(lines, issues, @"Thread\.Sleep\(", "Thread.Sleep in potentially async code",
                    "Consider using await Task.Delay() instead of Thread.Sleep() in async code", "warning");

                // String concatenation in loops
                FindStringConcatInLoops(lines, issues);

                // Magic numbers
                FindPattern(lines, issues, @"(?<!=\s*)(?<!\w)\b(?:[2-9]\d{2,}|[1-9]\d{3,})\b(?!\s*[;,\)])",
                    "Magic number detected",
                    "Consider extracting magic numbers into named constants for readability", "info");
            }

            if (ext is ".js" or ".ts")
            {
                FindPattern(lines, issues, @"==(?!=)", "Loose equality operator",
                    "Using == instead of === can cause type coercion bugs", "warning");

                FindPattern(lines, issues, @"\bvar\s+", "Using 'var' instead of 'let'/'const'",
                    "Prefer let/const over var to avoid hoisting issues", "info");

                FindPattern(lines, issues, @"console\.\w+\(", "Console statement left in code",
                    "Remove console.log/warn/error before production", "info");
            }

            if (ext is ".py")
            {
                FindPattern(lines, issues, @"except\s*:", "Bare except clause",
                    "Catching all exceptions hides bugs — specify the exception type", "warning");

                FindPattern(lines, issues, @"import\s+\*", "Wildcard import",
                    "Wildcard imports pollute the namespace and make code harder to understand", "info");
            }

            // Universal checks
            FindPattern(lines, issues, @"(?i)\b(FIXME|BUG|XXX|HACK)\b", "Developer marker found",
                "Code contains a marker indicating known issue or workaround", "info");

            FindLongLines(lines, issues, 150);

            return new
            {
                filePath = fullPath,
                issuesFound = issues.Count,
                issues = issues.ToArray(),
                summary = issues.Count == 0
                    ? "No common bug patterns detected — code looks clean!"
                    : $"Found {issues.Count} potential issue(s) to review"
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message, filePath };
        }
    }

    /// <summary>
    /// Parses an error message or stack trace and extracts structured information.
    /// </summary>
    [Description("Parse an error message, exception, or stack trace and extract structured info like error type, location, and possible causes")]
    public static object ParseError(
        [Description("The error message, exception text, or stack trace to analyze")] string errorText)
    {
        try
        {
            var result = new Dictionary<string, object>();

            // Extract exception type
            var exTypeMatch = Regex.Match(errorText, @"(\w+Exception|\w+Error)");
            if (exTypeMatch.Success)
                result["errorType"] = exTypeMatch.Value;

            // Extract file and line number from stack trace
            var locationMatches = Regex.Matches(errorText, @"(?:at|in)\s+(.+?)(?::line\s+(\d+)|\((\d+)\))");
            var locations = locationMatches.Select(m => new
            {
                source = m.Groups[1].Value.Trim(),
                line = m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value
            }).ToArray();
            if (locations.Any())
                result["locations"] = locations;

            // Extract the main error message
            var msgMatch = Regex.Match(errorText, @"(?:Exception|Error):\s*(.+?)(?:\r?\n|$)");
            if (msgMatch.Success)
                result["message"] = msgMatch.Groups[1].Value.Trim();
            else
                result["message"] = errorText.Split('\n').First().Trim();

            // Common error cause suggestions
            result["possibleCauses"] = GetPossibleCauses(errorText);
            result["suggestedFixes"] = GetSuggestedFixes(errorText);

            return result;
        }
        catch (Exception ex)
        {
            return new { error = ex.Message };
        }
    }

    /// <summary>
    /// Analyzes build output for errors and warnings and returns structured results.
    /// </summary>
    [Description("Analyze build output or compiler errors and return structured error/warning information with file locations")]
    public static object AnalyzeBuildOutput(
        [Description("The build output text containing errors and warnings")] string buildOutput)
    {
        try
        {
            var errors = new List<object>();
            var warnings = new List<object>();

            // Match common build error patterns: file(line,col): error CODE: message
            var errorMatches = Regex.Matches(buildOutput,
                @"(.+?)\((\d+),(\d+)\):\s*(error|warning)\s+(\w+):\s*(.+?)(?:\r?\n|$)");

            foreach (Match m in errorMatches)
            {
                var item = new
                {
                    file = m.Groups[1].Value.Trim(),
                    line = int.Parse(m.Groups[2].Value),
                    column = int.Parse(m.Groups[3].Value),
                    code = m.Groups[5].Value,
                    message = m.Groups[6].Value.Trim()
                };

                if (m.Groups[4].Value == "error")
                    errors.Add(item);
                else
                    warnings.Add(item);
            }

            // Also match simpler error patterns: error CS1234: message
            var simpleErrors = Regex.Matches(buildOutput, @"error\s+(\w+):\s*(.+?)(?:\r?\n|$)");
            foreach (Match m in simpleErrors)
            {
                if (!errorMatches.Cast<Match>().Any(em => em.Value.Contains(m.Value)))
                {
                    errors.Add(new { code = m.Groups[1].Value, message = m.Groups[2].Value.Trim() });
                }
            }

            return new
            {
                errorCount = errors.Count,
                warningCount = warnings.Count,
                errors = errors.ToArray(),
                warnings = warnings.Take(20).ToArray(),
                buildSucceeded = errors.Count == 0,
                summary = errors.Count == 0
                    ? $"Build succeeded with {warnings.Count} warning(s)"
                    : $"Build failed with {errors.Count} error(s) and {warnings.Count} warning(s)"
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message };
        }
    }

    /// <summary>
    /// Compares two versions of a file and highlights the differences.
    /// </summary>
    [Description("Compare the current version of a file with a backup/original version and show differences")]
    public static object CompareFiles(
        [Description("Path to the original file")] string originalPath,
        [Description("Path to the modified file")] string modifiedPath)
    {
        try
        {
            var orig = Path.GetFullPath(originalPath);
            var mod = Path.GetFullPath(modifiedPath);

            if (!File.Exists(orig)) return new { error = $"Original file not found: {originalPath}" };
            if (!File.Exists(mod)) return new { error = $"Modified file not found: {modifiedPath}" };

            var origLines = File.ReadAllLines(orig);
            var modLines = File.ReadAllLines(mod);

            var added = new List<string>();
            var removed = new List<string>();
            var origSet = new HashSet<string>(origLines);
            var modSet = new HashSet<string>(modLines);

            for (int i = 0; i < modLines.Length; i++)
                if (!origSet.Contains(modLines[i]))
                    added.Add($"+ Line {i + 1}: {modLines[i].Trim()}");

            for (int i = 0; i < origLines.Length; i++)
                if (!modSet.Contains(origLines[i]))
                    removed.Add($"- Line {i + 1}: {origLines[i].Trim()}");

            return new
            {
                originalFile = orig,
                modifiedFile = mod,
                originalLines = origLines.Length,
                modifiedLines = modLines.Length,
                linesAdded = added.Count,
                linesRemoved = removed.Count,
                additions = added.Take(50).ToArray(),
                removals = removed.Take(50).ToArray(),
                summary = $"{added.Count} lines added, {removed.Count} lines removed"
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message };
        }
    }

    // ── Helper Methods ──

    private static void FindPattern(string[] lines, List<object> issues, string pattern,
        string title, string suggestion, string severity)
    {
        for (int i = 0; i < lines.Length; i++)
        {
            if (Regex.IsMatch(lines[i], pattern, RegexOptions.IgnoreCase))
            {
                issues.Add(new
                {
                    line = i + 1,
                    severity,
                    title,
                    suggestion,
                    code = lines[i].Trim()
                });
            }
        }
    }

    private static void FindEmptyCatches(string[] lines, List<object> issues)
    {
        for (int i = 0; i < lines.Length - 1; i++)
        {
            if (Regex.IsMatch(lines[i], @"\bcatch\b") &&
                i + 1 < lines.Length && lines[i + 1].Trim() == "{" &&
                i + 2 < lines.Length && lines[i + 2].Trim() == "}")
            {
                issues.Add(new
                {
                    line = i + 1,
                    severity = "warning",
                    title = "Empty catch block",
                    suggestion = "Empty catch blocks swallow exceptions silently — at minimum, log the error",
                    code = lines[i].Trim()
                });
            }
        }
    }

    private static void FindStringConcatInLoops(string[] lines, List<object> issues)
    {
        bool inLoop = false;
        for (int i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            if (Regex.IsMatch(trimmed, @"\b(for|foreach|while)\b")) inLoop = true;
            if (inLoop && Regex.IsMatch(trimmed, @"\+\s*=\s*""") || (inLoop && Regex.IsMatch(trimmed, @"""\s*\+")))
            {
                issues.Add(new
                {
                    line = i + 1,
                    severity = "warning",
                    title = "String concatenation in loop",
                    suggestion = "Use StringBuilder instead of string concatenation in loops for better performance",
                    code = trimmed
                });
            }
            if (trimmed == "}") inLoop = false;
        }
    }

    private static void FindLongLines(string[] lines, List<object> issues, int maxLength)
    {
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Length > maxLength)
            {
                issues.Add(new
                {
                    line = i + 1,
                    severity = "info",
                    title = $"Line exceeds {maxLength} characters ({lines[i].Length} chars)",
                    suggestion = "Consider breaking long lines for readability",
                    code = lines[i].Trim()[..Math.Min(80, lines[i].Trim().Length)] + "..."
                });
            }
        }
    }

    private static string[] GetPossibleCauses(string errorText)
    {
        var causes = new List<string>();
        if (errorText.Contains("NullReference", StringComparison.OrdinalIgnoreCase))
            causes.Add("An object reference was not initialized before use");
        if (errorText.Contains("FileNotFound", StringComparison.OrdinalIgnoreCase))
            causes.Add("The specified file path does not exist or is inaccessible");
        if (errorText.Contains("IndexOutOfRange", StringComparison.OrdinalIgnoreCase))
            causes.Add("An array or collection was accessed with an invalid index");
        if (errorText.Contains("InvalidOperation", StringComparison.OrdinalIgnoreCase))
            causes.Add("An operation was called on an object in an invalid state");
        if (errorText.Contains("Timeout", StringComparison.OrdinalIgnoreCase))
            causes.Add("An operation exceeded its time limit — network issue or resource contention");
        if (errorText.Contains("Unauthorized", StringComparison.OrdinalIgnoreCase))
            causes.Add("Authentication failed — check credentials or permissions");
        if (errorText.Contains("OutOfMemory", StringComparison.OrdinalIgnoreCase))
            causes.Add("The application exhausted available memory — check for memory leaks");
        if (errorText.Contains("Connection", StringComparison.OrdinalIgnoreCase))
            causes.Add("A network or database connection could not be established");
        if (causes.Count == 0)
            causes.Add("Review the error message and stack trace for specific details");
        return causes.ToArray();
    }

    private static string[] GetSuggestedFixes(string errorText)
    {
        var fixes = new List<string>();
        if (errorText.Contains("NullReference", StringComparison.OrdinalIgnoreCase))
        {
            fixes.Add("Add null checks before accessing the object");
            fixes.Add("Use the null-conditional operator (?.) for safe access");
        }
        if (errorText.Contains("FileNotFound", StringComparison.OrdinalIgnoreCase))
        {
            fixes.Add("Verify the file path exists using File.Exists()");
            fixes.Add("Check for typos in the file path");
        }
        if (errorText.Contains("IndexOutOfRange", StringComparison.OrdinalIgnoreCase))
        {
            fixes.Add("Check array/collection bounds before accessing elements");
            fixes.Add("Use .ElementAtOrDefault() or bounds checking");
        }
        if (errorText.Contains("Timeout", StringComparison.OrdinalIgnoreCase))
        {
            fixes.Add("Increase the timeout duration");
            fixes.Add("Check network connectivity and server availability");
        }
        if (fixes.Count == 0)
            fixes.Add("Examine the stack trace to identify the root cause and apply a targeted fix");
        return fixes.ToArray();
    }
}
