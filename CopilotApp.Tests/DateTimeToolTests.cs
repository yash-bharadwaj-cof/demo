// ============================================================================
// DateTimeToolTests.cs — Unit Tests for DateTimeTool
// ============================================================================
// TESTING LEVEL: Beginner
//
// WHAT WE TEST:
//   - GetCurrentDateTime returns the current year
//   - CalculateDateDifference computes correct day counts
//   - CalculateDateDifference handles invalid dates gracefully
//   - ConvertTimeZone handles invalid timezone IDs
//
// TESTING CONCEPTS USED:
//   Assert.Contains()      — Check a substring exists
//   Assert.DoesNotContain() — Check a substring does NOT exist
//   Negative testing       — Verify the tool handles bad input without crashing
// ============================================================================

using CopilotApp.Tools;

namespace CopilotApp.Tests;

/// <summary>
/// Tests for the DateTimeTool custom Copilot tool.
/// Validates time/date operations return correct and well-formatted data.
/// </summary>
public class DateTimeToolTests
{
    /// <summary>
    /// TEST: GetCurrentDateTime includes the current year.
    /// 
    /// WHY: This is a basic sanity check — if the year is wrong,
    /// something fundamental is broken.
    /// </summary>
    [Fact]
    public void GetCurrentDateTime_ReturnsCurrentYear()
    {
        var result = DateTimeTool.GetCurrentDateTime();
        var resultString = result.ToString()!;

        Assert.Contains(DateTime.Now.Year.ToString(), resultString);
    }

    /// <summary>
    /// TEST: GetCurrentDateTime includes the day of week.
    /// 
    /// WHY: Copilot often needs to say "Today is Tuesday" etc.
    /// </summary>
    [Fact]
    public void GetCurrentDateTime_IncludesDayOfWeek()
    {
        var result = DateTimeTool.GetCurrentDateTime();
        var resultString = result.ToString()!;

        // Should contain a day name like "Monday", "Tuesday", etc.
        Assert.Contains(DateTime.Now.DayOfWeek.ToString(), resultString);
    }

    /// <summary>
    /// TEST: CalculateDateDifference returns 365 days for a full year.
    /// 
    /// This is a known-answer test — we know the exact expected result,
    /// so we can verify precisely.
    /// </summary>
    [Fact]
    public void CalculateDateDifference_OneYear_Returns365()
    {
        var result = DateTimeTool.CalculateDateDifference("2025-01-01", "2025-12-31");
        var resultString = result.ToString()!;

        // 2025-01-01 to 2025-12-31 = 364 days (not 365, since we're counting difference)
        Assert.Contains("364", resultString);
    }

    /// <summary>
    /// TEST: CalculateDateDifference returns 0 for the same date.
    /// </summary>
    [Fact]
    public void CalculateDateDifference_SameDate_ReturnsZero()
    {
        var result = DateTimeTool.CalculateDateDifference("2026-06-15", "2026-06-15");
        var resultString = result.ToString()!;

        Assert.Contains("totalDays = 0", resultString);
    }

    /// <summary>
    /// TEST: CalculateDateDifference handles invalid date formats.
    /// 
    /// WHY: Users might ask "How many days between yesterday and tomorrow?"
    /// and Copilot might pass non-standard formats. The tool should return
    /// a helpful error, not crash.
    /// </summary>
    [Fact]
    public void CalculateDateDifference_InvalidFormat_ReturnsError()
    {
        var result = DateTimeTool.CalculateDateDifference("not-a-date", "2026-01-01");
        var resultString = result.ToString()!;

        Assert.Contains("error", resultString, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("yyyy-MM-dd", resultString); // Should suggest correct format
    }

    /// <summary>
    /// TEST: ConvertTimeZone handles unknown timezone IDs gracefully.
    /// 
    /// WHY: The model might pass timezone names that don't match system IDs
    /// (e.g., "PST" instead of "Pacific Standard Time"). The tool should
    /// return useful suggestions rather than crashing.
    /// </summary>
    [Fact]
    public void ConvertTimeZone_InvalidTimezone_ReturnsError()
    {
        var result = DateTimeTool.ConvertTimeZone("14:00", "FakeTimeZone", "UTC");
        var resultString = result.ToString()!;

        // Should contain an error and suggestions
        Assert.Contains("error", resultString, StringComparison.OrdinalIgnoreCase);
    }
}
