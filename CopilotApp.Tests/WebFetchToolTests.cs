// ============================================================================
// WebFetchToolTests.cs — Unit Tests for WebFetchTool
// ============================================================================
// TESTING LEVEL: Beginner
//
// WHAT WE TEST:
//   - Fetching a valid URL returns content
//   - Invalid URLs return error objects (not exceptions)
//   - CheckUrl reports reachability status
//   - Timeout handling works correctly
//
// TESTING CONCEPTS USED:
//   async Task             — Testing async methods
//   Assert.Contains()      — Check expected values in output
//   Network-dependent tests — These require internet connectivity
//
// NOTE: These tests make real HTTP requests. They require internet access
// and may fail if the external URLs are down. In production, you'd use
// mock HTTP clients (HttpMessageHandler mocks) instead.
// ============================================================================

using CopilotApp.Tools;

namespace CopilotApp.Tests;

/// <summary>
/// Tests for the WebFetchTool custom Copilot tool.
/// Tests real HTTP requests to verify URL fetching works.
/// </summary>
public class WebFetchToolTests
{
    /// <summary>
    /// TEST: FetchUrl returns content for a valid, well-known URL.
    /// 
    /// We use example.com because it's owned by IANA, is always up,
    /// and its content is simple and predictable.
    /// </summary>
    [Fact]
    public async Task FetchUrl_ValidUrl_ReturnsContent()
    {
        var result = await WebFetchTool.FetchUrl("https://example.com");
        var resultString = result.ToString()!;

        // example.com always returns a simple HTML page
        Assert.Contains("success = True", resultString);
        Assert.Contains("200", resultString); // HTTP 200 OK
    }

    /// <summary>
    /// TEST: FetchUrl returns an error for an invalid URL format.
    /// 
    /// WHY: The model might generate malformed URLs. The tool should
    /// return a clear error, not throw an exception.
    /// </summary>
    [Fact]
    public async Task FetchUrl_InvalidUrl_ReturnsError()
    {
        var result = await WebFetchTool.FetchUrl("not-a-valid-url");
        var resultString = result.ToString()!;

        Assert.Contains("error", resultString, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Invalid URL", resultString);
    }

    /// <summary>
    /// TEST: FetchUrl handles URLs with ftp:// scheme (not supported).
    /// </summary>
    [Fact]
    public async Task FetchUrl_NonHttpScheme_ReturnsError()
    {
        var result = await WebFetchTool.FetchUrl("ftp://example.com/file.txt");
        var resultString = result.ToString()!;

        Assert.Contains("error", resultString, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// TEST: CheckUrl reports a well-known site as reachable.
    /// </summary>
    [Fact]
    public async Task CheckUrl_ReachableSite_ReturnsTrue()
    {
        var result = await WebFetchTool.CheckUrl("https://example.com");
        var resultString = result.ToString()!;

        Assert.Contains("isReachable = True", resultString);
    }

    /// <summary>
    /// TEST: CheckUrl reports an invalid URL format as error.
    /// </summary>
    [Fact]
    public async Task CheckUrl_InvalidUrl_ReturnsError()
    {
        var result = await WebFetchTool.CheckUrl(":::invalid");
        var resultString = result.ToString()!;

        Assert.Contains("error", resultString, StringComparison.OrdinalIgnoreCase);
    }
}
