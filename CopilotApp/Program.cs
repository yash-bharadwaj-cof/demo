// ============================================================================
// Program.cs — Copilot CLI Management System
// ============================================================================
// PURPOSE:
//   Main entry point for the Copilot CLI Management System. Provides a
//   structured workflow:
//     1. Select a GPT model or agent
//     2. Choose a task mode (Code Review, Bug Fixing, or General Chat)
//     3. Interactive conversation with context-appropriate tools
//
// ARCHITECTURE:
//   ┌─────────────┐    JSON-RPC     ┌──────────────┐      API      ┌─────────┐
//   │  This App   │ ◄────────────► │  Copilot CLI  │ ◄──────────► │ AI Model│
//   │ (SDK Client)│   (stdio)      │  (Server)     │              │ (GPT/etc)│
//   └──────┬──────┘                └──────────────┘              └─────────┘
//          │
//          ▼
//   ┌──────────────────────────────────────────────────────────────┐
//   │  Task Modes & Tools:                                        │
//   │                                                             │
//   │  1. Code Review & Documentation                             │
//   │     • AnalyzeCode    — Code metrics & quality analysis      │
//   │     • GenerateDocSummary — Auto-generate documentation      │
//   │     • ScanDirectory  — Project-wide quality scan            │
//   │     • ReadFile / ListDirectory / SearchFiles                │
//   │                                                             │
//   │  2. Bug Detection, Error Solving & Fixing                   │
//   │     • DetectBugs     — Find common bug patterns             │
//   │     • ParseError     — Analyze error messages/stack traces  │
//   │     • AnalyzeBuildOutput — Parse compiler errors            │
//   │     • CompareFiles   — Diff two file versions               │
//   │     • RunCommand     — Execute builds/tests                 │
//   │     • ReadFile       — Read source for context              │
//   │                                                             │
//   │  3. General Chat (All Tools + @git + API Testing)               │
//   │     • All tools from modes 1 & 2 plus Weather, WebFetch,   │
//   │       DateTime, Shell commands                              │
//   │     • @git prefix → Git tools (status, diff, log, blame,   │
//   │       branches, stash, remotes, search commits)             │
//   │     • API Testing (two modes):                              │
//   │       1. Manual — user provides URL → test_api_endpoint     │
//   │       2. Auto-discover — discover_api_endpoints scans code  │
//   │          and presents numbered list for user to choose      │
//   └──────────────────────────────────────────────────────────────┘
//
// HOW TO RUN:
//   dotnet run
// ============================================================================

using GitHub.Copilot.SDK;
using Microsoft.Extensions.AI;
using CopilotApp;
using CopilotApp.Tools;
using System.ComponentModel;

// ──────────────────────────────────────────────────────────────────────────────
// STEP 1: Define tool sets for each task mode
// ──────────────────────────────────────────────────────────────────────────────

// Code Review & Documentation tools
var codeReviewTools = new List<AIFunction>
{
    AIFunctionFactory.Create(CodeReviewTool.AnalyzeCode,
        "analyze_code", "Analyze source code for quality metrics, complexity, and issues"),
    AIFunctionFactory.Create(CodeReviewTool.GenerateDocSummary,
        "generate_doc_summary", "Generate documentation summary for a source file"),
    AIFunctionFactory.Create(CodeReviewTool.ScanDirectory,
        "scan_directory_quality", "Scan a directory for code quality across all files"),
    AIFunctionFactory.Create(FileSystemTool.ReadFile,
        "read_file", "Read the contents of a file at the given path"),
    AIFunctionFactory.Create(FileSystemTool.SearchFiles,
        "search_files", "Search for files in a directory matching a pattern"),
    AIFunctionFactory.Create(FileSystemTool.ListDirectory,
        "list_directory", "List all files and folders in a directory"),
};

// Bug Detection & Fix tools
var bugFixTools = new List<AIFunction>
{
    AIFunctionFactory.Create(BugFixTool.DetectBugs,
        "detect_bugs", "Analyze code for common bug patterns and potential issues"),
    AIFunctionFactory.Create(BugFixTool.ParseError,
        "parse_error", "Parse an error message or stack trace into structured info"),
    AIFunctionFactory.Create(BugFixTool.AnalyzeBuildOutput,
        "analyze_build_output", "Analyze build/compiler output for errors and warnings"),
    AIFunctionFactory.Create(BugFixTool.CompareFiles,
        "compare_files", "Compare two file versions and show differences"),
    AIFunctionFactory.Create(FileSystemTool.ReadFile,
        "read_file", "Read the contents of a file at the given path"),
    AIFunctionFactory.Create(FileSystemTool.SearchFiles,
        "search_files", "Search for files in a directory matching a pattern"),
    AIFunctionFactory.Create(FileSystemTool.ListDirectory,
        "list_directory", "List all files and folders in a directory"),
    AIFunctionFactory.Create(ShellCommandTool.RunCommand,
        "run_command", "Execute a shell command (e.g., build, test) and return output"),
};

// General Chat — all tools combined
var allTools = new List<AIFunction>
{
    // Code Review tools
    AIFunctionFactory.Create(CodeReviewTool.AnalyzeCode,
        "analyze_code", "Analyze source code for quality metrics, complexity, and issues"),
    AIFunctionFactory.Create(CodeReviewTool.GenerateDocSummary,
        "generate_doc_summary", "Generate documentation summary for a source file"),
    AIFunctionFactory.Create(CodeReviewTool.ScanDirectory,
        "scan_directory_quality", "Scan a directory for code quality across all files"),

    // Bug Fix tools
    AIFunctionFactory.Create(BugFixTool.DetectBugs,
        "detect_bugs", "Analyze code for common bug patterns and potential issues"),
    AIFunctionFactory.Create(BugFixTool.ParseError,
        "parse_error", "Parse an error message or stack trace into structured info"),
    AIFunctionFactory.Create(BugFixTool.AnalyzeBuildOutput,
        "analyze_build_output", "Analyze build/compiler output for errors and warnings"),
    AIFunctionFactory.Create(BugFixTool.CompareFiles,
        "compare_files", "Compare two file versions and show differences"),

    // File System tools
    AIFunctionFactory.Create(FileSystemTool.ReadFile,
        "read_file", "Read the contents of a file at the given path"),
    AIFunctionFactory.Create(FileSystemTool.SearchFiles,
        "search_files", "Search for files in a directory matching a pattern"),
    AIFunctionFactory.Create(FileSystemTool.ListDirectory,
        "list_directory", "List all files and folders in a directory"),

    // Shell command tool
    AIFunctionFactory.Create(ShellCommandTool.RunCommand,
        "run_command", "Execute a shell command and return the output"),

    // Date/time tools
    AIFunctionFactory.Create(DateTimeTool.GetCurrentDateTime,
        "get_current_datetime", "Get the current date and time"),
    AIFunctionFactory.Create(DateTimeTool.CalculateDateDifference,
        "calculate_date_difference", "Calculate the number of days between two dates"),
    AIFunctionFactory.Create(DateTimeTool.ConvertTimeZone,
        "convert_timezone", "Convert a time from one timezone to another"),

    // Weather tool
    AIFunctionFactory.Create(WeatherTool.GetWeather,
        "get_weather", "Get the current weather forecast for a specified city"),

    // Web fetch tools
    AIFunctionFactory.Create(WebFetchTool.FetchUrl,
        "fetch_url", "Fetch content from a URL and return the response body"),
    AIFunctionFactory.Create(WebFetchTool.CheckUrl,
        "check_url", "Check if a URL is reachable and responding"),

    // API Testing tools (Mode 1: manual, Mode 2: auto-discovery)
    AIFunctionFactory.Create(ApiTestTool.TestEndpoint,
        "test_api_endpoint", "Test an API endpoint with GET/POST/PUT/DELETE and return response details"),
    AIFunctionFactory.Create(ApiTestTool.TestMultipleEndpoints,
        "test_multiple_endpoints", "Test multiple API endpoints in sequence and return a pass/fail report"),
    AIFunctionFactory.Create(ApiTestTool.DiscoverEndpoints,
        "discover_api_endpoints", "Scan project source code to auto-discover API endpoints for testing"),
    AIFunctionFactory.Create(ApiTestTool.ValidateJsonResponse,
        "validate_json_response", "Validate and inspect a JSON response body"),
};

// Git tools (activated via @git prefix in General Chat)
var gitTools = new List<AIFunction>
{
    AIFunctionFactory.Create(GitTool.GetStatus,
        "git_status", "Get current git status — staged, unstaged, and untracked files"),
    AIFunctionFactory.Create(GitTool.GetDiff,
        "git_diff", "Show git diff of staged or unstaged changes"),
    AIFunctionFactory.Create(GitTool.GetLog,
        "git_log", "Show recent git commit history"),
    AIFunctionFactory.Create(GitTool.GetBranches,
        "git_branches", "List all git branches — local and remote"),
    AIFunctionFactory.Create(GitTool.GetBlame,
        "git_blame", "Show git blame for a file — who changed each line"),
    AIFunctionFactory.Create(GitTool.GetStashList,
        "git_stash_list", "List all git stashes"),
    AIFunctionFactory.Create(GitTool.GetCommitDetails,
        "git_commit_details", "Show details of a specific commit"),
    AIFunctionFactory.Create(GitTool.GetRemotes,
        "git_remotes", "List configured remote repositories"),
    AIFunctionFactory.Create(GitTool.SearchCommits,
        "git_search_commits", "Search commit messages for a keyword"),
};

// ──────────────────────────────────────────────────────────────────────────────
// STEP 2: Show banner and select model
// ──────────────────────────────────────────────────────────────────────────────

ConsoleUI.ShowBanner();

// Let the user pick a model/agent
var selectedModelId = ConsoleUI.ShowModelSelection();

// Let the user pick a task mode
var selectedTask = ConsoleUI.ShowTaskMenu();

// Map task → tools and system prompt
var (activeTools, systemPrompt, taskDisplayName) = selectedTask switch
{
    "code_review" => (
        codeReviewTools,
        "You are a code review and documentation assistant. Help the user analyze code quality, "
        + "find issues, generate documentation, and improve their codebase. Use the available tools "
        + "to read files, analyze code metrics, and generate documentation summaries. "
        + "Always provide actionable, specific feedback.",
        "Code Review & Documentation"
    ),
    "bug_fix" => (
        bugFixTools,
        "You are a bug detection and debugging assistant. Help the user find bugs, analyze errors, "
        + "understand stack traces, fix issues, and modify code. Use the available tools to detect "
        + "bug patterns, parse error messages, analyze build output, and read source files. "
        + "Always explain the root cause and provide concrete fix suggestions.",
        "Bug Detection & Fixing"
    ),
    _ => (
        allTools,
        "You are a versatile development assistant with access to code review, bug detection, "
        + "file system, shell commands, web fetch, weather, date/time tools, and API testing tools. "
        + "Help the user with any development task they need. "
        + "You also have API testing capabilities with two modes: "
        + "(1) The user manually provides an API URL for you to test using test_api_endpoint, or "
        + "(2) You use discover_api_endpoints to scan the project for APIs, present the list to the user, "
        + "and test whichever ones they choose. "
        + "Note: When the user uses the @git prefix, they want git operations — you will be given git tools for those queries.",
        "General Chat (All Tools)"
    ),
};

// ──────────────────────────────────────────────────────────────────────────────
// STEP 3: Create the Copilot Client and Session
// ──────────────────────────────────────────────────────────────────────────────

ConsoleUI.ShowStatus("Starting Copilot client...", ConsoleColor.Yellow);

await using var client = new CopilotClient(new CopilotClientOptions
{
    LogLevel = "info"
});

await using var session = await client.CreateSessionAsync(new SessionConfig
{
    Model = selectedModelId,
    Streaming = true,
    Tools = activeTools,
});

// Show session info and ready state
var modelDisplayName = ConsoleUI.AvailableModels
    .FirstOrDefault(m => m.Id == selectedModelId).DisplayName ?? selectedModelId;
ConsoleUI.ShowSessionInfo(modelDisplayName, taskDisplayName);
ConsoleUI.ShowSuccess("Copilot is ready! Start chatting.");

// Send the system context as the first message to prime the model
ConsoleUI.ShowStatus("Configuring task context...", ConsoleColor.DarkGray);
{
    var initDone = new TaskCompletionSource();
    using var initSub = session.On(evt =>
    {
        if (evt is SessionIdleEvent) initDone.TrySetResult();
    });
    await session.SendAsync(new MessageOptions
    {
        Prompt = systemPrompt + "\n\nAcknowledge silently and wait for the user's first request."
    });
    await initDone.Task;
}
ConsoleUI.ShowSuccess("Ready! Describe what you need help with.");

// ──────────────────────────────────────────────────────────────────────────────
// STEP 4: Interactive Chat Loop
// ──────────────────────────────────────────────────────────────────────────────
// Commands:
//   tools  — List all registered tools for current mode
//   push   — Automated git init → add → commit → remote → push workflow
//   @git   — Git operations (e.g., @git status, @git log)
//   menu   — Return to task selection (shows menu again)
//   model  — Show current model info
//   clear  — Clear screen and redraw banner
//   exit   — End the session
// ──────────────────────────────────────────────────────────────────────────────

while (true)
{
    ConsoleUI.ShowUserPrompt();

    var input = Console.ReadLine()?.Trim();

    if (string.IsNullOrEmpty(input)) continue;

    // Handle commands
    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase) ||
        input.Equals("quit", StringComparison.OrdinalIgnoreCase))
    {
        ConsoleUI.ShowGoodbye();
        break;
    }

    if (input.Equals("tools", StringComparison.OrdinalIgnoreCase))
    {
        ConsoleUI.ShowToolList(activeTools.Select(t => (t.Name, (string?)t.Description)));
        continue;
    }

    if (input.Equals("clear", StringComparison.OrdinalIgnoreCase))
    {
        ConsoleUI.ShowBanner();
        ConsoleUI.ShowSessionInfo(modelDisplayName, taskDisplayName);
        ConsoleUI.ShowSuccess("Screen cleared. Continue chatting.");
        continue;
    }

    if (input.Equals("menu", StringComparison.OrdinalIgnoreCase))
    {
        ConsoleUI.ShowTaskMenu();
        ConsoleUI.ShowStatus("Note: To fully switch modes, restart the app. Showing menu for reference.", ConsoleColor.Yellow);
        continue;
    }

    if (input.Equals("model", StringComparison.OrdinalIgnoreCase))
    {
        ConsoleUI.ShowSessionInfo(modelDisplayName, taskDisplayName);
        continue;
    }

    // Handle 'push' command — automated git push workflow
    if (input.Equals("push", StringComparison.OrdinalIgnoreCase))
    {
        var projectRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        // Use the solution directory if we can find it, otherwise use current directory
        if (!File.Exists(Path.Combine(projectRoot, "CopilotApp.sln")) &&
            !File.Exists(Path.Combine(projectRoot, "CopilotSdkTest.sln")))
        {
            projectRoot = Directory.GetCurrentDirectory();
        }
        await GitPushHelper.RunPushWorkflow(projectRoot);
        continue;
    }

    // ── Handle @git prefix: create a temporary session with git tools ──
    if (input.StartsWith("@git", StringComparison.OrdinalIgnoreCase))
    {
        var gitQuery = input[4..].Trim();
        if (string.IsNullOrEmpty(gitQuery))
        {
            ConsoleUI.ShowStatus("Usage: @git <your git question>", ConsoleColor.Yellow);
            ConsoleUI.ShowStatus("Examples: @git status | @git show recent commits | @git what changed?", ConsoleColor.DarkGray);
            continue;
        }

        ConsoleUI.ShowStatus("[GIT] ", ConsoleColor.DarkMagenta);

        // Create a one-off git session with git tools
        await using var gitSession = await client.CreateSessionAsync(new SessionConfig
        {
            Model = selectedModelId,
            Streaming = true,
            Tools = gitTools,
        });

        var gitDone = new TaskCompletionSource();
        ConsoleUI.ShowCopilotLabel();

        using var gitSub = gitSession.On(evt =>
        {
            switch (evt)
            {
                case AssistantMessageDeltaEvent delta:
                    ConsoleUI.WriteStreamChunk(delta.Data.DeltaContent);
                    break;
                case SessionIdleEvent:
                    ConsoleUI.EndCopilotResponse();
                    gitDone.TrySetResult();
                    break;
            }
        });

        await gitSession.SendAsync(new MessageOptions
        {
            Prompt = $"You are a git operations assistant. The user's working directory is: {Directory.GetCurrentDirectory()}. "
                   + $"Answer the following git-related request using the available git tools: {gitQuery}"
        });

        await gitDone.Task;
        continue;
    }

    // ── Send the message and handle the streamed response ──
    var done = new TaskCompletionSource();

    ConsoleUI.ShowCopilotLabel();

    using var subscription = session.On(evt =>
    {
        switch (evt)
        {
            case AssistantMessageDeltaEvent delta:
                ConsoleUI.WriteStreamChunk(delta.Data.DeltaContent);
                break;

            case SessionIdleEvent:
                ConsoleUI.EndCopilotResponse();
                done.TrySetResult();
                break;
        }
    });

    await session.SendAsync(new MessageOptions
    {
        Prompt = input
    });

    await done.Task;
}
