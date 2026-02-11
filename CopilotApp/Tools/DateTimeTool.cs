// ============================================================================
// DateTimeTool.cs — Date and Time Utility Tool
// ============================================================================
// PURPOSE:
//   Provides date/time tools so Copilot can answer questions about the
//   current time, convert between time zones, or calculate date differences.
//
// WHY THIS IS NEEDED:
//   Language models don't inherently know the current date/time. By giving
//   Copilot a tool to check, it can accurately answer questions like:
//   - "What time is it?"
//   - "What day of the week is March 15, 2026?"
//   - "How many days until Christmas?"
//
// COPILOT SDK CONCEPT:
//   Some tools need NO parameters (like GetCurrentDateTime). The model
//   calls them when it realizes it needs information it doesn't have.
// ============================================================================

using System.ComponentModel;
using System.Globalization;

namespace CopilotApp.Tools;

/// <summary>
/// Contains date and time utility tools for Copilot conversations.
/// Gives Copilot awareness of the current time and date calculation abilities.
/// </summary>
public static class DateTimeTool
{
    /// <summary>
    /// Returns the current date, time, and time zone information.
    /// </summary>
    /// <returns>Object with current local time, UTC time, day of week, and timezone.</returns>
    /// <remarks>
    /// This tool takes NO parameters — Copilot calls it whenever it needs
    /// to know the current date or time. Without this, Copilot would have
    /// to guess (and would likely be wrong).
    /// </remarks>
    [Description("Get the current date and time in the local timezone")]
    public static object GetCurrentDateTime()
    {
        var now = DateTime.Now;
        var utcNow = DateTime.UtcNow;
        var timeZone = TimeZoneInfo.Local;

        return new
        {
            localTime = now.ToString("yyyy-MM-dd HH:mm:ss"),
            utcTime = utcNow.ToString("yyyy-MM-dd HH:mm:ss"),
            dayOfWeek = now.DayOfWeek.ToString(),
            timeZone = timeZone.DisplayName,
            timeZoneId = timeZone.Id,
            utcOffset = timeZone.GetUtcOffset(now).ToString(),
            isDaylightSaving = timeZone.IsDaylightSavingTime(now)
        };
    }

    /// <summary>
    /// Calculates the number of days between two dates.
    /// </summary>
    /// <param name="fromDate">Start date in yyyy-MM-dd format.</param>
    /// <param name="toDate">End date in yyyy-MM-dd format.</param>
    /// <returns>Object with the day count and both parsed dates.</returns>
    [Description("Calculate the number of days between two dates")]
    public static object CalculateDateDifference(
        [Description("Start date in yyyy-MM-dd format (e.g., '2026-01-01')")] string fromDate,
        [Description("End date in yyyy-MM-dd format (e.g., '2026-12-31')")] string toDate)
    {
        try
        {
            // Parse dates using exact format to avoid ambiguity
            var from = DateTime.ParseExact(fromDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var to = DateTime.ParseExact(toDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var diff = to - from;

            return new
            {
                fromDate = from.ToString("yyyy-MM-dd (dddd)"),
                toDate = to.ToString("yyyy-MM-dd (dddd)"),
                totalDays = (int)diff.TotalDays,
                totalWeeks = Math.Round(diff.TotalDays / 7, 1),
                totalMonths = Math.Round(diff.TotalDays / 30.44, 1) // Average month length
            };
        }
        catch (FormatException)
        {
            return new
            {
                error = "Invalid date format. Please use yyyy-MM-dd (e.g., '2026-01-15')",
                fromDate,
                toDate
            };
        }
    }

    /// <summary>
    /// Converts a time from one timezone to another.
    /// </summary>
    /// <param name="time">Time in HH:mm format (24-hour).</param>
    /// <param name="fromTimeZone">Source timezone ID (e.g., "Eastern Standard Time").</param>
    /// <param name="toTimeZone">Target timezone ID (e.g., "India Standard Time").</param>
    /// <returns>Object with the converted time and both timezone details.</returns>
    [Description("Convert a time from one timezone to another")]
    public static object ConvertTimeZone(
        [Description("Time in HH:mm format, 24-hour (e.g., '14:30')")] string time,
        [Description("Source timezone ID (e.g., 'Eastern Standard Time', 'UTC', 'India Standard Time')")] string fromTimeZone,
        [Description("Target timezone ID (e.g., 'Pacific Standard Time', 'Tokyo Standard Time')")] string toTimeZone)
    {
        try
        {
            var parsedTime = DateTime.ParseExact(time, "HH:mm", CultureInfo.InvariantCulture);
            var sourceZone = TimeZoneInfo.FindSystemTimeZoneById(fromTimeZone);
            var targetZone = TimeZoneInfo.FindSystemTimeZoneById(toTimeZone);

            var sourceDateTime = DateTime.SpecifyKind(
                DateTime.Today.Add(parsedTime.TimeOfDay), DateTimeKind.Unspecified);
            var targetDateTime = TimeZoneInfo.ConvertTime(sourceDateTime, sourceZone, targetZone);

            return new
            {
                originalTime = $"{time} ({sourceZone.DisplayName})",
                convertedTime = $"{targetDateTime:HH:mm} ({targetZone.DisplayName})",
                timeDifference = (targetZone.BaseUtcOffset - sourceZone.BaseUtcOffset).ToString()
            };
        }
        catch (TimeZoneNotFoundException)
        {
            // List available timezones to help the user
            var availableZones = TimeZoneInfo.GetSystemTimeZones()
                .Select(tz => tz.Id)
                .Take(10)
                .ToArray();

            return new
            {
                error = "Timezone not found. Use standard timezone IDs.",
                sampleTimeZones = availableZones
            };
        }
        catch (Exception ex)
        {
            return new { error = ex.Message };
        }
    }
}
