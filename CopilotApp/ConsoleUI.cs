// ============================================================================
// ConsoleUI.cs — Colorful Console UI Helper
// ============================================================================
// PURPOSE:
//   Centralizes all console color and formatting logic so the management
//   system has a polished, interactive look with consistent styling.
//
// FEATURES:
//   - Gradient-style banner with multiple colors
//   - Model/Agent selection screen
//   - Task selection menu with ordered list
//   - Color-coded labels for You / Copilot / System / Tools
//   - Animated spinner while waiting for responses
//   - Status indicators with colored symbols
//   - Consistent formatting across the entire app
// ============================================================================

namespace CopilotApp;

/// <summary>
/// Provides colorful, interactive console UI helpers for the management system.
/// </summary>
public static class ConsoleUI
{
    // ── Color Scheme ──
    private const ConsoleColor BannerBorder   = ConsoleColor.DarkCyan;
    private const ConsoleColor BannerTitle    = ConsoleColor.Cyan;
    private const ConsoleColor BannerAccent   = ConsoleColor.Yellow;
    private const ConsoleColor BannerText     = ConsoleColor.White;
    private const ConsoleColor UserColor      = ConsoleColor.Cyan;
    private const ConsoleColor CopilotColor   = ConsoleColor.Green;
    private const ConsoleColor ToolNameColor  = ConsoleColor.Yellow;
    private const ConsoleColor ToolDescColor  = ConsoleColor.Gray;
    private const ConsoleColor SystemColor    = ConsoleColor.DarkYellow;
    private const ConsoleColor ErrorColor     = ConsoleColor.Red;
    private const ConsoleColor SuccessColor   = ConsoleColor.Green;
    private const ConsoleColor DimColor       = ConsoleColor.DarkGray;
    private const ConsoleColor HighlightColor = ConsoleColor.Magenta;
    private const ConsoleColor MenuNumberColor = ConsoleColor.Cyan;
    private const ConsoleColor MenuItemColor  = ConsoleColor.White;
    private const ConsoleColor MenuDescColor  = ConsoleColor.Gray;

    // ── Available Models/Agents ──
    public static readonly (string Id, string DisplayName, string Description)[] AvailableModels =
    [
        ("gpt-4.1",             "GPT-4.1",              "Latest GPT-4.1 — balanced speed & quality"),
        ("gpt-4.1-mini",        "GPT-4.1 Mini",         "Faster, lighter variant of GPT-4.1"),
        ("gpt-4o",              "GPT-4o",               "Multimodal powerhouse — text, vision, audio"),
        ("gpt-4o-mini",         "GPT-4o Mini",          "Cost-efficient multimodal model"),
        ("o3-mini",             "o3-mini",              "Advanced reasoning, compact size"),
        ("claude-sonnet-4-20250514", "Claude Sonnet 4",  "Anthropic Claude — great for code & analysis"),
    ];

    // ── Task Definitions ──
    public static readonly (string Id, string Title, string Description)[] TaskOptions =
    [
        ("code_review",   "Code Review & Documentation",
            "Analyze code quality, generate docs, scan for metrics & TODOs"),
        ("bug_fix",       "Bug Detection, Error Solving & Fixing",
            "Detect bugs, parse errors, analyze build output, suggest fixes"),
        ("general",       "General Chat (All Tools + @git + API Testing)",
            "All tools, @git commands, API testing (manual & auto-discover)"),
    ];

    /// <summary>
    /// Displays the startup banner with the management system branding.
    /// </summary>
    public static void ShowBanner()
    {
        Console.Clear();
        Console.WriteLine();

        // Top border
        WriteColored("  ╔══════════════════════════════════════════════════════════════════╗", BannerBorder);

        // Title line
        WriteInline("  ║  ", BannerBorder);
        WriteInline("  >>>  ", BannerAccent);
        WriteInline("COPILOT CLI ", BannerTitle);
        WriteInline("Management System", BannerText);
        WriteInline("   <<<  ", BannerAccent);
        WriteColored("       ║", BannerBorder);

        // Separator
        WriteColored("  ╠══════════════════════════════════════════════════════════════════╣", BannerBorder);

        // Tools section header
        WriteInline("  ║  ", BannerBorder);
        WriteInline("Available Capabilities:", BannerAccent);
        WriteColored("                                            ║", BannerBorder);

        WriteBannerToolRow("Code Review   ", "Documentation  ");
        WriteBannerToolRow("Bug Detection ", "Error Analysis ");
        WriteBannerToolRow("Build Analysis", "Fix Suggestions");
        WriteBannerToolRow("Git Operations", "API Testing    ");
        WriteBannerToolRow("File Operations", "Shell Commands");
        WriteBannerToolRow("Web Fetch     ", "Date/Time Utils");

        // Empty line
        WriteColored("  ║                                                                  ║", BannerBorder);

        // Separator
        WriteColored("  ╠══════════════════════════════════════════════════════════════════╣", BannerBorder);

        // Commands section
        WriteInline("  ║  ", BannerBorder);
        WriteInline("Commands:", BannerAccent);
        WriteColored("                                                         ║", BannerBorder);

        WriteInline("  ║    ", BannerBorder);
        WriteInline("push  ", HighlightColor);
        WriteInline(" - Push code to GitHub (auto init/add/commit/push)      ", DimColor);
        WriteColored("║", BannerBorder);

        WriteInline("  ║    ", BannerBorder);
        WriteInline("@git  ", HighlightColor);
        WriteInline(" - Git operations (e.g., @git status)                ", DimColor);
        WriteColored("║", BannerBorder);

        WriteInline("  ║    ", BannerBorder);
        WriteInline("tools ", HighlightColor);
        WriteInline(" - List all available tools                             ", DimColor);
        WriteColored("║", BannerBorder);

        WriteInline("  ║    ", BannerBorder);
        WriteInline("menu  ", HighlightColor);
        WriteInline(" - Return to task selection menu                        ", DimColor);
        WriteColored("║", BannerBorder);

        WriteInline("  ║    ", BannerBorder);
        WriteInline("model ", HighlightColor);
        WriteInline(" - Switch the active model/agent                        ", DimColor);
        WriteColored("║", BannerBorder);

        WriteInline("  ║    ", BannerBorder);
        WriteInline("clear ", HighlightColor);
        WriteInline(" - Clear the screen                                     ", DimColor);
        WriteColored("║", BannerBorder);

        WriteInline("  ║    ", BannerBorder);
        WriteInline("exit  ", HighlightColor);
        WriteInline(" - End the session                                      ", DimColor);
        WriteColored("║", BannerBorder);

        // Bottom border
        WriteColored("  ╚══════════════════════════════════════════════════════════════════╝", BannerBorder);

        Console.WriteLine();
    }

    /// <summary>
    /// Displays the model/agent selection screen and returns the chosen model ID.
    /// </summary>
    public static string ShowModelSelection()
    {
        Console.WriteLine();
        WriteColored("  ┌─── Select a Model / Agent ──────────────────────────────────────┐", BannerBorder);
        WriteColored("  │                                                                  │", BannerBorder);

        for (int i = 0; i < AvailableModels.Length; i++)
        {
            var (id, name, desc) = AvailableModels[i];
            WriteInline("  │   ", BannerBorder);
            WriteInline($" {i + 1}. ", MenuNumberColor);
            WriteInline(name.PadRight(22), MenuItemColor);
            WriteInline(desc.PadRight(38), MenuDescColor);
            WriteColored("│", BannerBorder);
        }

        WriteColored("  │                                                                  │", BannerBorder);
        WriteColored("  └────────────────────────────────────────────────────────────────────┘", BannerBorder);

        Console.WriteLine();
        WriteInline("  Select model ", BannerAccent);
        WriteInline($"[1-{AvailableModels.Length}]", MenuNumberColor);
        WriteInline(" > ", DimColor);
        Console.ForegroundColor = ConsoleColor.White;

        while (true)
        {
            var input = Console.ReadLine()?.Trim();
            if (int.TryParse(input, out int choice) && choice >= 1 && choice <= AvailableModels.Length)
            {
                var selected = AvailableModels[choice - 1];
                ShowSuccess($"Model selected: {selected.DisplayName}");
                return selected.Id;
            }
            WriteInline("  Invalid choice. Enter ", ErrorColor);
            WriteInline($"[1-{AvailableModels.Length}]", MenuNumberColor);
            WriteInline(" > ", DimColor);
            Console.ForegroundColor = ConsoleColor.White;
        }
    }

    /// <summary>
    /// Displays the task selection menu and returns the chosen task ID.
    /// </summary>
    public static string ShowTaskMenu()
    {
        Console.WriteLine();
        WriteColored("  ┌─── What would you like to do? ──────────────────────────────────┐", BannerBorder);
        WriteColored("  │                                                                  │", BannerBorder);

        for (int i = 0; i < TaskOptions.Length; i++)
        {
            var (id, title, desc) = TaskOptions[i];
            WriteInline("  │   ", BannerBorder);
            WriteInline($" {i + 1}. ", MenuNumberColor);
            WriteColored(title.PadRight(60) + "│", MenuItemColor);

            WriteInline("  │      ", BannerBorder);
            WriteInline(desc.PadRight(57), MenuDescColor);
            WriteColored("│", BannerBorder);

            if (i < TaskOptions.Length - 1)
                WriteColored("  │                                                                  │", BannerBorder);
        }

        WriteColored("  │                                                                  │", BannerBorder);
        WriteColored("  └────────────────────────────────────────────────────────────────────┘", BannerBorder);

        Console.WriteLine();
        WriteInline("  Select task ", BannerAccent);
        WriteInline($"[1-{TaskOptions.Length}]", MenuNumberColor);
        WriteInline(" > ", DimColor);
        Console.ForegroundColor = ConsoleColor.White;

        while (true)
        {
            var input = Console.ReadLine()?.Trim();
            if (int.TryParse(input, out int choice) && choice >= 1 && choice <= TaskOptions.Length)
            {
                var selected = TaskOptions[choice - 1];
                ShowSuccess($"Task mode: {selected.Title}");
                return selected.Id;
            }
            WriteInline("  Invalid choice. Enter ", ErrorColor);
            WriteInline($"[1-{TaskOptions.Length}]", MenuNumberColor);
            WriteInline(" > ", DimColor);
            Console.ForegroundColor = ConsoleColor.White;
        }
    }

    /// <summary>
    /// Shows the current session info (selected model + task mode).
    /// </summary>
    public static void ShowSessionInfo(string modelName, string taskName)
    {
        Console.WriteLine();
        WriteColored("  ┌─── Session Info ─────────────────────────────────────────────────┐", DimColor);
        WriteInline("  │  Model: ", DimColor);
        WriteInline(modelName.PadRight(20), BannerTitle);
        WriteInline("  Task: ", DimColor);
        WriteInline(taskName.PadRight(30), BannerAccent);
        WriteColored("│", DimColor);
        WriteColored("  └────────────────────────────────────────────────────────────────────┘", DimColor);
    }

    /// <summary>
    /// Writes a row of two tools inside the banner box.
    /// </summary>
    private static void WriteBannerToolRow(string tool1, string tool2)
    {
        WriteInline("  ║    ", BannerBorder);
        WriteInline(">> ", ConsoleColor.DarkGreen);
        WriteInline(tool1, ConsoleColor.White);
        WriteInline("    ", BannerBorder);
        WriteInline(">> ", ConsoleColor.DarkGreen);
        WriteInline(tool2, ConsoleColor.White);
        WriteColored("                    ║", BannerBorder);
    }

    /// <summary>
    /// Shows a status message (e.g., "Starting Copilot client...").
    /// </summary>
    public static void ShowStatus(string message, ConsoleColor color = SystemColor)
    {
        WriteInline("  [", DimColor);
        WriteInline("*", color);
        WriteInline("] ", DimColor);
        WriteColored(message, color);
    }

    /// <summary>
    /// Shows a success message with a green checkmark.
    /// </summary>
    public static void ShowSuccess(string message)
    {
        WriteInline("  [", DimColor);
        WriteInline("+", SuccessColor);
        WriteInline("] ", DimColor);
        WriteColored(message, SuccessColor);
    }

    /// <summary>
    /// Shows an error message with a red X.
    /// </summary>
    public static void ShowError(string message)
    {
        WriteInline("  [", DimColor);
        WriteInline("!", ErrorColor);
        WriteInline("] ", DimColor);
        WriteColored(message, ErrorColor);
    }

    /// <summary>
    /// Prints the "You: " prompt with color.
    /// </summary>
    public static void ShowUserPrompt()
    {
        Console.WriteLine();
        WriteInline("  ", ConsoleColor.Black);
        WriteInline("You", UserColor);
        WriteInline(" > ", DimColor);
        Console.ForegroundColor = ConsoleColor.White;
    }

    /// <summary>
    /// Prints the "Copilot: " label before the AI response.
    /// </summary>
    public static void ShowCopilotLabel()
    {
        Console.WriteLine();
        WriteInline("  ", ConsoleColor.Black);
        WriteInline("Copilot", CopilotColor);
        WriteInline(" > ", DimColor);
        Console.ForegroundColor = ConsoleColor.White;
    }

    /// <summary>
    /// Prints a streaming delta chunk in the Copilot response color.
    /// </summary>
    public static void WriteStreamChunk(string? content)
    {
        if (content != null)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write(content);
        }
    }

    /// <summary>
    /// Ends the Copilot response block with a newline and separator.
    /// </summary>
    public static void EndCopilotResponse()
    {
        Console.ResetColor();
        Console.WriteLine();
        WriteColored("  " + new string('─', 66), DimColor);
    }

    /// <summary>
    /// Displays the list of registered tools with colors.
    /// </summary>
    public static void ShowToolList(IEnumerable<(string Name, string? Description)> toolList)
    {
        Console.WriteLine();
        WriteColored("  ┌─── Registered Tools ────────────────────────────────────────────┐", DimColor);

        foreach (var (name, description) in toolList)
        {
            WriteInline("  │  ", DimColor);
            WriteInline(">> ", ConsoleColor.DarkGreen);
            WriteInline(name.PadRight(28), ToolNameColor);
            WriteInline((description ?? "").PadRight(35), ToolDescColor);
            WriteColored("│", DimColor);
        }

        WriteColored("  └────────────────────────────────────────────────────────────────┘", DimColor);
        Console.WriteLine();
    }

    /// <summary>
    /// Shows the goodbye message.
    /// </summary>
    public static void ShowGoodbye()
    {
        Console.WriteLine();
        WriteColored("  ┌────────────────────────────────────────────┐", DimColor);
        WriteInline("  │  ", DimColor);
        WriteInline("Goodbye! ", BannerAccent);
        WriteInline("Session ended.                 ", ConsoleColor.White);
        WriteColored("│", DimColor);
        WriteColored("  └────────────────────────────────────────────┘", DimColor);
        Console.WriteLine();
    }

    /// <summary>
    /// Shows a tool invocation notification during streaming.
    /// </summary>
    public static void ShowToolCall(string toolName)
    {
        Console.WriteLine();
        WriteInline("    ", ConsoleColor.Black);
        WriteInline("[", DimColor);
        WriteInline("TOOL", ConsoleColor.DarkYellow);
        WriteInline("] ", DimColor);
        WriteInline("Calling: ", DimColor);
        WriteColored(toolName, ToolNameColor);
    }

    // ── Low-level color helpers ──

    /// <summary>
    /// Writes text in a specific color followed by a newline.
    /// </summary>
    private static void WriteColored(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ResetColor();
    }

    /// <summary>
    /// Writes text in a specific color WITHOUT a newline.
    /// Used for building multi-colored lines.
    /// </summary>
    private static void WriteInline(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ResetColor();
    }
}
