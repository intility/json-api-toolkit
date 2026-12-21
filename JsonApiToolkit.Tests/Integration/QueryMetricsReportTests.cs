namespace JsonApiToolkit.Tests.Integration;

public class QueryMetricsReportTests
{
    private static readonly string ToolPath = FileBasedTool.PathFor("RenderQueryMetricsReport.cs");

    [Fact]
    public async Task Render_WithHostileNames_EscapesMarkdownAndHtmlAsync()
    {
        string hostileName =
            "Evil <script>alert(1)</script> [link](https://example.com) *bold* | pipe `tick` @team\nnext line";
        string comparisonJson = $$"""
            {
              "status": "failed",
              "failures": [
                {
                  "name": {{System.Text.Json.JsonSerializer.Serialize(hostileName)}},
                  "baseCommandCount": 3,
                  "headCommandCount": 4,
                  "commandCountChanged": true,
                  "baseSqlHash": "hash-a",
                  "headSqlHash": "hash-b",
                  "sqlShapeChanged": true,
                  "baseDurationMs": 100,
                  "headDurationMs": 130,
                  "durationChangePercent": 30.0,
                  "durationWarning": true
                }
              ],
              "warnings": [],
              "newScenarios": ["<img src=x onerror=alert(1)>"],
              "removedScenarios": ["# heading"],
              "scenarios": [
                {
                  "name": {{System.Text.Json.JsonSerializer.Serialize(hostileName)}},
                  "baseCommandCount": 3,
                  "headCommandCount": 4,
                  "commandCountChanged": true,
                  "baseSqlHash": "hash-a",
                  "headSqlHash": "hash-b",
                  "sqlShapeChanged": true,
                  "baseDurationMs": 100,
                  "headDurationMs": 130,
                  "durationChangePercent": 30.0,
                  "durationWarning": true
                }
              ]
            }
            """;

        ToolResult result = await RunRendererAsync(comparisonJson);

        Assert.Equal(0, result.ExitCode);
        string report = result.Report!;
        Assert.Contains("**Status:** ❌ Failed", report);
        Assert.Contains(@"&lt;script&gt;alert\(1\)&lt;/script&gt;", report);
        Assert.DoesNotContain("<script", report);
        Assert.Contains(@"\[link\]\(https://example\.com\)", report);
        Assert.Contains(@"\*bold\*", report);
        Assert.Contains(@"\| pipe", report);
        Assert.Contains(@"\`tick\`", report);
        Assert.Contains("&#64;team", report);
        Assert.Contains("next line", report);
        Assert.Contains(@"&lt;img src=x onerror=alert\(1\)&gt;", report);
        Assert.DoesNotContain("<img", report);
        Assert.Contains(@"\# heading", report);
        Assert.Contains("3 → 4", report);
        Assert.Contains("100.0 ms", report);
        Assert.Contains("130.0 ms", report);
        Assert.Contains("+30.0%", report);
        Assert.Contains("<summary>New scenarios (1)</summary>", report);
        Assert.Contains("<summary>Removed scenarios (1)</summary>", report);
    }

    [Fact]
    public async Task Render_WithInvalidSchema_ExitsNonZeroAndWritesNoReportAsync()
    {
        string invalidJson = """
            {
              "status": "pass",
              "failures": [],
              "warnings": [],
              "newScenarios": [],
              "removedScenarios": [],
              "unexpected": true
            }
            """;

        ToolResult result = await RunRendererAsync(invalidJson);

        Assert.NotEqual(0, result.ExitCode);
        Assert.False(result.OutputExists);
        Assert.Contains("Invalid comparison JSON", result.Stderr);
    }

    [Fact]
    public async Task Render_WithUnknownStatus_ExitsNonZeroAndWritesNoReportAsync()
    {
        string invalidJson = """
            {
              "status": "unknown",
              "failures": [],
              "warnings": [],
              "newScenarios": [],
              "removedScenarios": [],
              "scenarios": []
            }
            """;

        ToolResult result = await RunRendererAsync(invalidJson);

        Assert.NotEqual(0, result.ExitCode);
        Assert.False(result.OutputExists);
        Assert.Contains("unknown status", result.Stderr);
    }

    [Fact]
    public async Task Render_WithInputLargerThanOneMiB_ExitsNonZeroAndWritesNoReportAsync()
    {
        string padding = new('a', 1024 * 1024);
        string largeJson = $$"""
            {
              "status": "pass",
              "failures": [],
              "warnings": [],
              "newScenarios": ["{{padding}}"],
              "removedScenarios": [],
              "scenarios": []
            }
            """;

        ToolResult result = await RunRendererAsync(largeJson);

        Assert.NotEqual(0, result.ExitCode);
        Assert.False(result.OutputExists);
        Assert.Contains("1048576", result.Stderr);
    }

    private static async Task<ToolResult> RunRendererAsync(string comparisonJson)
    {
        string directory = Path.Combine(Path.GetTempPath(), $"jsonapi-report-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        try
        {
            string inputPath = Path.Combine(directory, "comparison.json");
            string outputPath = Path.Combine(directory, "report.md");
            await File.WriteAllTextAsync(inputPath, comparisonJson);

            ToolProcessResult result = await FileBasedTool.RunAsync(
                ToolPath,
                ["--input", inputPath, "--output", outputPath]
            );

            bool outputExists = File.Exists(outputPath);
            string? report = outputExists ? await File.ReadAllTextAsync(outputPath) : null;
            return new ToolResult(result.ExitCode, report, outputExists, result.StandardError);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed record ToolResult(
        int ExitCode,
        string? Report,
        bool OutputExists,
        string Stderr
    );
}
