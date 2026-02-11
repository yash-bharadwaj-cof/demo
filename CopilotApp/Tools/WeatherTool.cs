// ============================================================================
// WeatherTool.cs — Simulated Weather Lookup Tool
// ============================================================================
// PURPOSE:
//   Provides a simulated weather lookup function that Copilot can invoke
//   when the user asks about weather conditions in any city.
//
// HOW IT WORKS:
//   - The [Description] attributes tell Copilot what the tool does and
//     what each parameter means.
//   - When the user asks "What's the weather in Tokyo?", Copilot sees this
//     tool, calls it with city="Tokyo", and uses the returned data in its
//     response.
//   - This is a SIMULATION — in production, replace with a real weather API
//     call (e.g., OpenWeatherMap, WeatherAPI, etc.).
//
// COPILOT SDK CONCEPT:
//   Tools are regular C# methods decorated with [Description]. The SDK uses
//   AIFunctionFactory.Create() to wrap them so Copilot can discover and call
//   them automatically during a conversation.
// ============================================================================

using System.ComponentModel;

namespace CopilotApp.Tools;

/// <summary>
/// Contains weather-related tools that Copilot can invoke during conversations.
/// </summary>
public static class WeatherTool
{
    // -----------------------------------------------------------------------
    // A list of possible weather conditions for simulation.
    // In production, this would come from an actual weather API response.
    // -----------------------------------------------------------------------
    private static readonly string[] Conditions = 
        ["sunny", "cloudy", "rainy", "partly cloudy", "snowy", "windy", "foggy"];

    /// <summary>
    /// Simulates getting the current weather for a given city.
    /// </summary>
    /// <param name="city">The name of the city to look up weather for.</param>
    /// <returns>An anonymous object containing city, temperature, condition, and humidity.</returns>
    /// <remarks>
    /// The [Description] attributes are critical — they tell Copilot:
    ///   1. WHAT the tool does (the method description)
    ///   2. WHAT each parameter means (the parameter description)
    /// Without these, Copilot won't know when or how to use the tool.
    /// </remarks>
    [Description("Get the current weather forecast for a specified city")]
    public static object GetWeather(
        [Description("The city name to get weather for (e.g., 'Seattle', 'Tokyo', 'London')")] string city)
    {
        // Generate random but realistic weather data
        var temperature = Random.Shared.Next(-10, 40); // Celsius
        var condition = Conditions[Random.Shared.Next(Conditions.Length)];
        var humidity = Random.Shared.Next(20, 95);

        // Return an anonymous object — the SDK serializes this to JSON
        // and sends it back to Copilot, which uses it in its response.
        return new
        {
            city,
            temperature = $"{temperature}°C ({CelsiusToFahrenheit(temperature)}°F)",
            condition,
            humidity = $"{humidity}%",
            timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };
    }

    /// <summary>
    /// Converts Celsius to Fahrenheit for display purposes.
    /// </summary>
    private static int CelsiusToFahrenheit(int celsius) => (celsius * 9 / 5) + 32;
}
