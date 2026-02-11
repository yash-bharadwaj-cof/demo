// ============================================================================
// WebFetchTool.cs — Web Search and URL Fetch Tool
// ============================================================================
// PURPOSE:
//   Allows Copilot to fetch content from URLs and perform simple web
//   lookups. Useful when users ask about web content or need to check
//   if a URL is accessible.
//
// HOW IT WORKS:
//   - Uses HttpClient to make HTTP GET requests
//   - Returns the response body (truncated to prevent token overflow)
//   - Includes status code, headers, and content type metadata
//
// LIMITATIONS:
//   - Only supports HTTP GET requests (no POST, PUT, DELETE)
//   - JavaScript-rendered content won't be captured (no browser engine)
//   - Large responses are truncated to 10,000 characters
//   - 15-second timeout per request
//
// COPILOT SDK CONCEPT:
//   Async tools (returning Task<object>) are fully supported. The SDK
//   awaits the result before sending it back to Copilot. This is perfect
//   for I/O-bound operations like HTTP requests.
// ============================================================================

using System.ComponentModel;
using System.Net;

namespace CopilotApp.Tools;

/// <summary>
/// Contains web fetching tools that allow Copilot to retrieve content from URLs.
/// </summary>
public static class WebFetchTool
{
    // Shared HttpClient instance — best practice to reuse across calls
    // to avoid socket exhaustion. Configured with a reasonable timeout.
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(15),
        DefaultRequestHeaders =
        {
            // Identify ourselves as a bot/tool (good web citizen practice)
            { "User-Agent", "CopilotApp-WebFetch/1.0" }
        }
    };

    /// <summary>
    /// Fetches the content of a web page at the given URL.
    /// </summary>
    /// <param name="url">The URL to fetch (must start with http:// or https://).</param>
    /// <returns>Object containing the response body, status code, and metadata.</returns>
    /// <remarks>
    /// The response body is truncated to 10,000 characters to prevent
    /// overwhelming Copilot's context window. HTML tags are preserved
    /// but could be stripped in a production version for cleaner text.
    /// </remarks>
    [Description("Fetch content from a URL and return the response body. Useful for checking websites or reading web content.")]
    public static async Task<object> FetchUrl(
        [Description("The URL to fetch (e.g., 'https://example.com', 'https://api.github.com')")] string url)
    {
        try
        {
            // Validate the URL format before making the request
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != "http" && uri.Scheme != "https"))
            {
                return new
                {
                    error = "Invalid URL. Must start with http:// or https://",
                    url
                };
            }

            var response = await HttpClient.GetAsync(uri);
            var content = await response.Content.ReadAsStringAsync();

            return new
            {
                url,
                statusCode = (int)response.StatusCode,
                statusDescription = response.StatusCode.ToString(),
                contentType = response.Content.Headers.ContentType?.ToString() ?? "unknown",
                contentLength = content.Length,
                body = TruncateContent(content, 10_000),
                success = response.IsSuccessStatusCode
            };
        }
        catch (TaskCanceledException)
        {
            return new { error = "Request timed out after 15 seconds", url };
        }
        catch (HttpRequestException ex)
        {
            return new { error = $"HTTP error: {ex.Message}", url };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message, url };
        }
    }

    /// <summary>
    /// Checks if a URL is reachable by sending a HEAD request.
    /// Faster than FetchUrl since it doesn't download the body.
    /// </summary>
    /// <param name="url">The URL to check.</param>
    /// <returns>Object with reachability status and response time.</returns>
    [Description("Check if a URL is reachable and responding (faster than fetching full content)")]
    public static async Task<object> CheckUrl(
        [Description("The URL to check (e.g., 'https://github.com')")] string url)
    {
        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return new { error = "Invalid URL format", url };
            }

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            // HEAD request — only fetches headers, not the body
            using var request = new HttpRequestMessage(HttpMethod.Head, uri);
            var response = await HttpClient.SendAsync(request);

            stopwatch.Stop();

            return new
            {
                url,
                isReachable = response.IsSuccessStatusCode,
                statusCode = (int)response.StatusCode,
                responseTimeMs = stopwatch.ElapsedMilliseconds,
                server = response.Headers.Server?.ToString() ?? "unknown"
            };
        }
        catch (Exception ex)
        {
            return new { url, isReachable = false, error = ex.Message };
        }
    }

    /// <summary>
    /// Truncates content to avoid overwhelming Copilot's context window.
    /// </summary>
    private static string TruncateContent(string content, int maxLength)
    {
        if (string.IsNullOrEmpty(content)) return string.Empty;
        if (content.Length <= maxLength) return content;
        return content[..maxLength] + $"\n... [truncated, {content.Length - maxLength} chars omitted]";
    }
}
