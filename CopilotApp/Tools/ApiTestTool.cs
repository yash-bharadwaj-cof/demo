// ============================================================================
// ApiTestTool.cs — API Testing Tool
// ============================================================================
// PURPOSE:
//   Provides API testing capabilities with two modes:
//     1. Manual Mode  — User provides an API URL, the tool tests it
//     2. Discovery Mode — Scans project files for API endpoints, presents
//        them to the user for selection, then tests the chosen one
//
// FEATURES:
//   - Send GET/POST/PUT/DELETE/PATCH requests with custom headers & body
//   - Discover API endpoints from source code (.cs, .js, .ts, .py, etc.)
//   - Parse and display response headers, status, timing
//   - Validate JSON responses
//   - Test multiple endpoints in sequence
// ============================================================================

using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CopilotApp.Tools;

/// <summary>
/// Contains API testing tools for manual endpoint testing and automatic
/// API discovery from project source code.
/// </summary>
public static class ApiTestTool
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(30),
        DefaultRequestHeaders =
        {
            { "User-Agent", "CopilotApp-ApiTester/1.0" }
        }
    };

    // ─────────────────────────────────────────────────────────────
    // MODE 1: Manual API Testing — User provides the endpoint
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Sends an HTTP request to a user-specified API endpoint and returns the response.
    /// </summary>
    [Description("Test an API endpoint by sending an HTTP request. Supports GET, POST, PUT, DELETE, PATCH methods with optional headers and body.")]
    public static async Task<object> TestEndpoint(
        [Description("The full API URL to test (e.g., 'https://api.github.com/users/octocat')")] string url,
        [Description("HTTP method: GET, POST, PUT, DELETE, or PATCH (default: GET)")] string method = "GET",
        [Description("Optional JSON body for POST/PUT/PATCH requests")] string? body = null,
        [Description("Optional headers as JSON object, e.g., '{\"Authorization\": \"Bearer token\"}'")] string? headers = null,
        [Description("Optional content type (default: application/json)")] string contentType = "application/json")
    {
        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != "http" && uri.Scheme != "https"))
            {
                return new { error = "Invalid URL. Must start with http:// or https://", url };
            }

            var httpMethod = method.ToUpperInvariant() switch
            {
                "GET" => HttpMethod.Get,
                "POST" => HttpMethod.Post,
                "PUT" => HttpMethod.Put,
                "DELETE" => HttpMethod.Delete,
                "PATCH" => HttpMethod.Patch,
                _ => HttpMethod.Get
            };

            using var request = new HttpRequestMessage(httpMethod, uri);

            // Add custom headers
            if (!string.IsNullOrEmpty(headers))
            {
                try
                {
                    var headerDict = JsonSerializer.Deserialize<Dictionary<string, string>>(headers);
                    if (headerDict != null)
                    {
                        foreach (var (key, value) in headerDict)
                        {
                            request.Headers.TryAddWithoutValidation(key, value);
                        }
                    }
                }
                catch (JsonException)
                {
                    return new { error = "Invalid headers JSON format. Use: {\"Header\": \"Value\"}", headers };
                }
            }

            // Add body for POST/PUT/PATCH
            if (!string.IsNullOrEmpty(body) && httpMethod != HttpMethod.Get)
            {
                request.Content = new StringContent(body, Encoding.UTF8, contentType);
            }

            var stopwatch = Stopwatch.StartNew();
            var response = await HttpClient.SendAsync(request);
            stopwatch.Stop();

            var responseBody = await response.Content.ReadAsStringAsync();

            // Try to pretty-print JSON responses
            string formattedBody = responseBody;
            bool isJson = false;
            if (response.Content.Headers.ContentType?.MediaType?.Contains("json") == true)
            {
                try
                {
                    var jsonDoc = JsonDocument.Parse(responseBody);
                    formattedBody = JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
                    isJson = true;
                }
                catch { /* Not valid JSON, keep raw */ }
            }

            // Extract response headers
            var responseHeaders = response.Headers
                .Concat(response.Content.Headers)
                .ToDictionary(h => h.Key, h => string.Join(", ", h.Value));

            return new
            {
                request = new
                {
                    url,
                    method = method.ToUpperInvariant(),
                    hasBody = !string.IsNullOrEmpty(body),
                    contentType
                },
                response = new
                {
                    statusCode = (int)response.StatusCode,
                    statusDescription = response.StatusCode.ToString(),
                    isSuccess = response.IsSuccessStatusCode,
                    contentType = response.Content.Headers.ContentType?.ToString() ?? "unknown",
                    contentLength = responseBody.Length,
                    isJson,
                    headers = responseHeaders,
                    body = TruncateOutput(formattedBody, 10_000)
                },
                timing = new
                {
                    responseTimeMs = stopwatch.ElapsedMilliseconds,
                    speed = stopwatch.ElapsedMilliseconds < 200 ? "Fast" :
                            stopwatch.ElapsedMilliseconds < 1000 ? "Normal" :
                            stopwatch.ElapsedMilliseconds < 3000 ? "Slow" : "Very Slow"
                },
                summary = $"{method.ToUpperInvariant()} {url} → {(int)response.StatusCode} {response.StatusCode} ({stopwatch.ElapsedMilliseconds}ms)"
            };
        }
        catch (TaskCanceledException)
        {
            return new { error = "Request timed out after 30 seconds", url, method };
        }
        catch (HttpRequestException ex)
        {
            return new { error = $"HTTP error: {ex.Message}", url, method };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message, url, method };
        }
    }

    /// <summary>
    /// Tests multiple API endpoints in sequence and returns a summary report.
    /// </summary>
    [Description("Test multiple API endpoints in sequence and return a summary report with pass/fail status for each")]
    public static async Task<object> TestMultipleEndpoints(
        [Description("JSON array of endpoint objects: [{\"url\": \"...\", \"method\": \"GET\"}, ...]")] string endpointsJson)
    {
        try
        {
            var endpoints = JsonSerializer.Deserialize<List<EndpointDefinition>>(endpointsJson);
            if (endpoints == null || endpoints.Count == 0)
                return new { error = "No endpoints provided. Use JSON array format." };

            var results = new List<object>();
            int passed = 0, failed = 0;

            foreach (var ep in endpoints.Take(20))
            {
                var result = await TestEndpoint(ep.Url, ep.Method ?? "GET", ep.Body, ep.Headers);

                // Check if it was successful by looking at the result
                var resultDict = result as dynamic;
                bool isSuccess = false;
                try
                {
                    var json = JsonSerializer.Serialize(result);
                    isSuccess = json.Contains("\"isSuccess\":true");
                }
                catch { }

                if (isSuccess) passed++; else failed++;

                results.Add(new
                {
                    endpoint = $"{ep.Method ?? "GET"} {ep.Url}",
                    result
                });
            }

            return new
            {
                totalEndpoints = results.Count,
                passed,
                failed,
                successRate = results.Count > 0 ? $"{(double)passed / results.Count * 100:F1}%" : "N/A",
                results = results.ToArray(),
                summary = $"Tested {results.Count} endpoint(s): {passed} passed, {failed} failed"
            };
        }
        catch (JsonException)
        {
            return new { error = "Invalid JSON format. Use: [{\"url\": \"...\", \"method\": \"GET\"}]" };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message };
        }
    }

    // ─────────────────────────────────────────────────────────────
    // MODE 2: Auto-Discovery — Scan project for API endpoints
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Scans project source files to discover API endpoint definitions.
    /// Found endpoints can then be tested with TestEndpoint.
    /// </summary>
    [Description("Scan a project directory to automatically discover API endpoint definitions from source code (controllers, routes, fetch calls, HTTP URLs). Returns a numbered list the user can choose from to test.")]
    public static object DiscoverEndpoints(
        [Description("The directory path to scan for API endpoints")] string directory,
        [Description("File pattern to scan (e.g., '*.cs', '*.js', '*.ts', '*.py')")] string pattern = "*.*")
    {
        try
        {
            var fullDir = Path.GetFullPath(directory);
            if (!Directory.Exists(fullDir))
                return new { error = $"Directory not found: {directory}" };

            var allEndpoints = new List<DiscoveredEndpoint>();

            // Scan relevant source files
            var extensions = new[] { "*.cs", "*.js", "*.ts", "*.py", "*.java", "*.json", "*.yaml", "*.yml" };
            var filesToScan = pattern == "*.*"
                ? extensions.SelectMany(ext => Directory.GetFiles(fullDir, ext, SearchOption.AllDirectories))
                : Directory.GetFiles(fullDir, pattern, SearchOption.AllDirectories);

            foreach (var file in filesToScan.Take(200))
            {
                try
                {
                    var content = File.ReadAllText(file);
                    var relativePath = Path.GetRelativePath(fullDir, file);
                    var ext = Path.GetExtension(file).ToLowerInvariant();

                    // Skip node_modules, bin, obj, etc.
                    if (relativePath.Contains("node_modules") || relativePath.Contains("\\bin\\") ||
                        relativePath.Contains("\\obj\\") || relativePath.Contains("/bin/") ||
                        relativePath.Contains("/obj/"))
                        continue;

                    // Discover endpoints based on file type
                    DiscoverFromCSharp(content, relativePath, allEndpoints);
                    DiscoverFromJavaScript(content, relativePath, allEndpoints);
                    DiscoverFromPython(content, relativePath, allEndpoints);
                    DiscoverHttpUrls(content, relativePath, allEndpoints);
                }
                catch { /* Skip files that can't be read */ }
            }

            // Deduplicate
            var unique = allEndpoints
                .GroupBy(e => $"{e.Method}:{e.Route}")
                .Select(g => g.First())
                .ToList();

            // Number them for user selection
            var numbered = unique.Select((ep, idx) => new
            {
                number = idx + 1,
                method = ep.Method,
                route = ep.Route,
                source = ep.SourceFile,
                type = ep.EndpointType,
                description = ep.Description
            }).ToArray();

            return new
            {
                directory = fullDir,
                endpointsFound = numbered.Length,
                endpoints = numbered,
                instructions = numbered.Length > 0
                    ? "Endpoints discovered! Tell me which number(s) to test, or say 'test all'. " +
                      "If routes are relative (e.g., /api/users), provide the base URL (e.g., https://localhost:5000)."
                    : "No API endpoints found in the scanned files.",
                summary = $"Found {numbered.Length} API endpoint(s) in {fullDir}"
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message, directory };
        }
    }

    /// <summary>
    /// Validates whether a response body is valid JSON and checks its structure.
    /// </summary>
    [Description("Validate a JSON response body — check if it's valid JSON, inspect its structure, and count fields")]
    public static object ValidateJsonResponse(
        [Description("The JSON string to validate")] string jsonString)
    {
        try
        {
            var doc = JsonDocument.Parse(jsonString);
            var root = doc.RootElement;

            return new
            {
                isValid = true,
                rootType = root.ValueKind.ToString(),
                structure = DescribeJsonStructure(root, 0),
                prettyPrinted = JsonSerializer.Serialize(doc,
                    new JsonSerializerOptions { WriteIndented = true })[..Math.Min(5000, jsonString.Length + 500)],
                summary = $"Valid JSON ({root.ValueKind})"
            };
        }
        catch (JsonException ex)
        {
            return new
            {
                isValid = false,
                error = ex.Message,
                position = ex.BytePositionInLine,
                summary = "Invalid JSON"
            };
        }
    }

    // ── Discovery Helpers ──

    private static void DiscoverFromCSharp(string content, string file, List<DiscoveredEndpoint> endpoints)
    {
        // ASP.NET attribute routes: [HttpGet("path")], [Route("path")], etc.
        var attrPattern = @"\[(Http(?:Get|Post|Put|Delete|Patch))\s*\(\s*""([^""]*)""\s*\)\]";
        foreach (Match m in Regex.Matches(content, attrPattern))
        {
            var method = m.Groups[1].Value.Replace("Http", "").ToUpperInvariant();
            endpoints.Add(new DiscoveredEndpoint
            {
                Method = method,
                Route = m.Groups[2].Value,
                SourceFile = file,
                EndpointType = "ASP.NET Attribute Route",
                Description = $"[{m.Groups[1].Value}] in {file}"
            });
        }

        // [Route("api/...")] at class or method level
        var routePattern = @"\[Route\(\s*""([^""]+)""\s*\)\]";
        foreach (Match m in Regex.Matches(content, routePattern))
        {
            endpoints.Add(new DiscoveredEndpoint
            {
                Method = "GET",
                Route = m.Groups[1].Value,
                SourceFile = file,
                EndpointType = "ASP.NET Route",
                Description = $"[Route] in {file}"
            });
        }

        // Minimal API: app.MapGet("/path", ...), app.MapPost("/path", ...)
        var minimalPattern = @"\.Map(Get|Post|Put|Delete|Patch)\s*\(\s*""([^""]+)""";
        foreach (Match m in Regex.Matches(content, minimalPattern))
        {
            endpoints.Add(new DiscoveredEndpoint
            {
                Method = m.Groups[1].Value.ToUpperInvariant(),
                Route = m.Groups[2].Value,
                SourceFile = file,
                EndpointType = "ASP.NET Minimal API",
                Description = $"Map{m.Groups[1].Value} in {file}"
            });
        }

        // HttpClient calls: client.GetAsync("url"), PostAsync, etc.
        var clientPattern = @"\.(Get|Post|Put|Delete)Async\s*\(\s*""([^""]+)""";
        foreach (Match m in Regex.Matches(content, clientPattern))
        {
            endpoints.Add(new DiscoveredEndpoint
            {
                Method = m.Groups[1].Value.ToUpperInvariant(),
                Route = m.Groups[2].Value,
                SourceFile = file,
                EndpointType = "HttpClient Call",
                Description = $"{m.Groups[1].Value}Async in {file}"
            });
        }
    }

    private static void DiscoverFromJavaScript(string content, string file, List<DiscoveredEndpoint> endpoints)
    {
        if (!file.EndsWith(".js") && !file.EndsWith(".ts")) return;

        // fetch("url"), axios.get("url"), etc.
        var fetchPattern = @"(?:fetch|axios\.(?:get|post|put|delete|patch))\s*\(\s*['""`]([^'""` \)]+)['""`]";
        foreach (Match m in Regex.Matches(content, fetchPattern, RegexOptions.IgnoreCase))
        {
            var method = content.Substring(Math.Max(0, m.Index - 10), Math.Min(20, m.Index + 10))
                .Contains("post", StringComparison.OrdinalIgnoreCase) ? "POST" : "GET";
            endpoints.Add(new DiscoveredEndpoint
            {
                Method = method,
                Route = m.Groups[1].Value,
                SourceFile = file,
                EndpointType = "JavaScript Fetch/Axios",
                Description = $"fetch/axios in {file}"
            });
        }

        // Express routes: app.get("/path", ...), router.post("/path", ...)
        var expressPattern = @"(?:app|router)\.(get|post|put|delete|patch)\s*\(\s*['""]([^'""]+)['""]";
        foreach (Match m in Regex.Matches(content, expressPattern, RegexOptions.IgnoreCase))
        {
            endpoints.Add(new DiscoveredEndpoint
            {
                Method = m.Groups[1].Value.ToUpperInvariant(),
                Route = m.Groups[2].Value,
                SourceFile = file,
                EndpointType = "Express.js Route",
                Description = $"Express {m.Groups[1].Value} in {file}"
            });
        }
    }

    private static void DiscoverFromPython(string content, string file, List<DiscoveredEndpoint> endpoints)
    {
        if (!file.EndsWith(".py")) return;

        // Flask/FastAPI decorators: @app.route("/path"), @app.get("/path")
        var flaskPattern = @"@\w+\.(route|get|post|put|delete|patch)\s*\(\s*['""]([^'""]+)['""]";
        foreach (Match m in Regex.Matches(content, flaskPattern, RegexOptions.IgnoreCase))
        {
            var method = m.Groups[1].Value.Equals("route", StringComparison.OrdinalIgnoreCase)
                ? "GET" : m.Groups[1].Value.ToUpperInvariant();
            endpoints.Add(new DiscoveredEndpoint
            {
                Method = method,
                Route = m.Groups[2].Value,
                SourceFile = file,
                EndpointType = "Python Flask/FastAPI",
                Description = $"@{m.Groups[1].Value} in {file}"
            });
        }
    }

    private static void DiscoverHttpUrls(string content, string file, List<DiscoveredEndpoint> endpoints)
    {
        // Direct HTTP(S) URLs in code (typically API calls)
        var urlPattern = @"""(https?://[^""]+/api/[^""]+)""";
        foreach (Match m in Regex.Matches(content, urlPattern))
        {
            endpoints.Add(new DiscoveredEndpoint
            {
                Method = "GET",
                Route = m.Groups[1].Value,
                SourceFile = file,
                EndpointType = "Hardcoded API URL",
                Description = $"URL found in {file}"
            });
        }
    }

    private static string DescribeJsonStructure(JsonElement element, int depth)
    {
        if (depth > 3) return "...";

        return element.ValueKind switch
        {
            JsonValueKind.Object =>
                $"Object({element.EnumerateObject().Count()} fields: " +
                string.Join(", ", element.EnumerateObject().Take(10)
                    .Select(p => $"{p.Name}: {p.Value.ValueKind}")) + ")",
            JsonValueKind.Array =>
                $"Array({element.GetArrayLength()} items" +
                (element.GetArrayLength() > 0
                    ? $", item type: {element[0].ValueKind}"
                    : "") + ")",
            _ => element.ValueKind.ToString()
        };
    }

    private static string TruncateOutput(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        if (text.Length <= maxLength) return text;
        return text[..maxLength] + $"\n... [truncated, {text.Length - maxLength} chars omitted]";
    }

    // ── Internal Types ──

    private class EndpointDefinition
    {
        public string Url { get; set; } = "";
        public string? Method { get; set; }
        public string? Body { get; set; }
        public string? Headers { get; set; }
    }

    private class DiscoveredEndpoint
    {
        public string Method { get; set; } = "GET";
        public string Route { get; set; } = "";
        public string SourceFile { get; set; } = "";
        public string EndpointType { get; set; } = "";
        public string Description { get; set; } = "";
    }
}
