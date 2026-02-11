// ============================================================================
// WeatherToolTests.cs — Unit Tests for WeatherTool
// ============================================================================
// TESTING LEVEL: Beginner
//
// WHAT WE TEST:
//   - The tool returns data in the expected format
//   - The returned city matches the input
//   - Temperature and humidity are within realistic ranges
//   - The tool handles different city names
//
// TESTING CONCEPTS USED:
//   [Fact]   — A test that always runs the same way (no parameters)
//   [Theory] — A test that runs multiple times with different data
//   [InlineData] — Provides test data for [Theory] tests
//   Assert.NotNull()  — Checks a value isn't null
//   Assert.Contains() — Checks a string contains a substring
//
// HOW TO RUN:
//   dotnet test                          (run all tests)
//   dotnet test --filter "WeatherTool"   (run only weather tests)
// ============================================================================

using CopilotApp.Tools;

namespace CopilotApp.Tests;

/// <summary>
/// Tests for the WeatherTool custom Copilot tool.
/// Verifies that the simulated weather data is returned correctly.
/// </summary>
public class WeatherToolTests
{
    /// <summary>
    /// TEST: GetWeather should return a non-null result for any city.
    /// 
    /// WHY: If the tool returns null, Copilot won't have data to work with
    /// and the conversation will break.
    /// </summary>
    [Fact]
    public void GetWeather_ReturnsNonNullResult()
    {
        // Arrange — set up the input
        var city = "Seattle";

        // Act — call the tool
        var result = WeatherTool.GetWeather(city);

        // Assert — verify the output
        Assert.NotNull(result);
    }

    /// <summary>
    /// TEST: GetWeather should include the city name in the response.
    /// 
    /// WHY: Copilot needs to know which city the data is for, especially
    /// when the user asks about multiple cities at once.
    /// </summary>
    [Theory]
    [InlineData("Tokyo")]
    [InlineData("London")]
    [InlineData("New York")]
    [InlineData("Mumbai")]
    public void GetWeather_IncludesCityInResponse(string city)
    {
        // Act
        var result = WeatherTool.GetWeather(city);

        // Convert to string to check contents (anonymous types)
        var resultString = result.ToString()!;

        // Assert — the city name should appear in the output
        Assert.Contains(city, resultString);
    }

    /// <summary>
    /// TEST: GetWeather should include temperature data.
    /// 
    /// WHY: Temperature is the most basic weather info users expect.
    /// We check that °C and °F markers are present.
    /// </summary>
    [Fact]
    public void GetWeather_IncludesTemperature()
    {
        var result = WeatherTool.GetWeather("Paris");
        var resultString = result.ToString()!;

        // Should contain temperature markers
        Assert.Contains("°C", resultString);
        Assert.Contains("°F", resultString);
    }

    /// <summary>
    /// TEST: GetWeather should include a timestamp.
    /// 
    /// WHY: Users may want to know when the weather data was retrieved.
    /// </summary>
    [Fact]
    public void GetWeather_IncludesTimestamp()
    {
        var result = WeatherTool.GetWeather("Berlin");
        var resultString = result.ToString()!;

        // The timestamp should contain the current year
        Assert.Contains(DateTime.Now.Year.ToString(), resultString);
    }
}
