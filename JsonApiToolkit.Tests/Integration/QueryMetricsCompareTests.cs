using System.Diagnostics;
using System.Text.Json;

namespace JsonApiToolkit.Tests.Integration;

public class QueryMetricsCompareTests
{
    private static readonly string RepoRoot = FindRepoRoot();
    private static readonly string ToolPath = Path.Combine(
        RepoRoot,
        "tools",
        "CompareQueryMetrics.cs"
    );
    private static readonly SemaphoreSlim BuildLock = new(1, 1);
    private static bool _toolBuilt;

    private const string BaseJson = """
        {
          "scenarios": [
            {
              "name": "ScenarioA",
              "commandCount": 3,
              "rowsRead": 12,
              "durationMs": 100,
              "sqlHash": "hash-a"
            },
            {
              "name": "Removed",
              "commandCount": 1,
              "rowsRead": 1,
              "durationMs": 10,
              "sqlHash": "hash-r"
            }
          ]
        }
        """;

    [Fact]
    public async Task Compare_WithSameCountAndShape_ListsNewAndRemovedScenariosAsync()
    {
        string head = """
            {
              "scenarios": [
                {
                  "name": "ScenarioA",
                  "commandCount": 3,
                  "rowsRead": 12,
                  "durationMs": 105,
                  "sqlHash": "hash-a"
                },
                {
                  "name": "NewScenario",
                  "commandCount": 2,
                  "rowsRead": 4,
                  "durationMs": 20,
                  "sqlHash": "hash-n"
                }
              ]
            }
            """;

        ToolResult result = await RunToolAsync(BaseJson, head);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("pass", result.Json.GetProperty("status").GetString());
        Assert.Empty(result.Json.GetProperty("failures").EnumerateArray());
        Assert.Empty(result.Json.GetProperty("warnings").EnumerateArray());
        Assert.Equal(
            ["NewScenario"],
            result.Json.GetProperty("newScenarios").EnumerateArray().Select(e => e.GetString())
        );
        Assert.Equal(
            ["Removed"],
            result.Json.GetProperty("removedScenarios").EnumerateArray().Select(e => e.GetString())
        );
    }

    [Fact]
    public async Task Compare_WithChangedCommandCount_FailsAndListsScenarioAsync()
    {
        string head = """
            {
              "scenarios": [
                {
                  "name": "ScenarioA",
                  "commandCount": 4,
                  "rowsRead": 12,
                  "durationMs": 100,
                  "sqlHash": "hash-a"
                }
              ]
            }
            """;

        ToolResult result = await RunToolAsync(BaseJson, head);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal("failed", result.Json.GetProperty("status").GetString());
        JsonElement failure = Assert.Single(result.Json.GetProperty("failures").EnumerateArray());
        Assert.Equal("ScenarioA", failure.GetProperty("name").GetString());
        Assert.True(failure.GetProperty("commandCountChanged").GetBoolean());
        Assert.False(failure.GetProperty("sqlShapeChanged").GetBoolean());
    }

    [Fact]
    public async Task Compare_WithChangedSqlHash_FailsAndListsScenarioAsync()
    {
        string head = """
            {
              "scenarios": [
                {
                  "name": "ScenarioA",
                  "commandCount": 3,
                  "rowsRead": 12,
                  "durationMs": 100,
                  "sqlHash": "hash-b"
                }
              ]
            }
            """;

        ToolResult result = await RunToolAsync(BaseJson, head);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal("failed", result.Json.GetProperty("status").GetString());
        JsonElement failure = Assert.Single(result.Json.GetProperty("failures").EnumerateArray());
        Assert.Equal("ScenarioA", failure.GetProperty("name").GetString());
        Assert.False(failure.GetProperty("commandCountChanged").GetBoolean());
        Assert.True(failure.GetProperty("sqlShapeChanged").GetBoolean());
    }

    [Fact]
    public async Task Compare_WithDurationMoreThan25PercentSlower_WarnsAndPassesAsync()
    {
        string head = """
            {
              "scenarios": [
                {
                  "name": "ScenarioA",
                  "commandCount": 3,
                  "rowsRead": 12,
                  "durationMs": 130,
                  "sqlHash": "hash-a"
                }
              ]
            }
            """;

        ToolResult result = await RunToolAsync(BaseJson, head);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("pass", result.Json.GetProperty("status").GetString());
        JsonElement warning = Assert.Single(result.Json.GetProperty("warnings").EnumerateArray());
        Assert.Equal("ScenarioA", warning.GetProperty("name").GetString());
        Assert.Equal(100, warning.GetProperty("baseDurationMs").GetDouble());
        Assert.Equal(130, warning.GetProperty("headDurationMs").GetDouble());
    }

    [Fact]
    public async Task Compare_WithDurationExactly25PercentSlower_DoesNotWarnAsync()
    {
        string head = """
            {
              "scenarios": [
                {
                  "name": "ScenarioA",
                  "commandCount": 3,
                  "rowsRead": 12,
                  "durationMs": 125,
                  "sqlHash": "hash-a"
                }
              ]
            }
            """;

        ToolResult result = await RunToolAsync(BaseJson, head);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("pass", result.Json.GetProperty("status").GetString());
        Assert.Empty(result.Json.GetProperty("warnings").EnumerateArray());
    }

    [Fact]
    public async Task Compare_WithZeroBaseDuration_DoesNotWarnAsync()
    {
        string baseJson = """
            {
              "scenarios": [
                {
                  "name": "ScenarioA",
                  "commandCount": 3,
                  "rowsRead": 12,
                  "durationMs": 0,
                  "sqlHash": "hash-a"
                }
              ]
            }
            """;
        string head = """
            {
              "scenarios": [
                {
                  "name": "ScenarioA",
                  "commandCount": 3,
                  "rowsRead": 12,
                  "durationMs": 50,
                  "sqlHash": "hash-a"
                }
              ]
            }
            """;

        ToolResult result = await RunToolAsync(baseJson, head);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("pass", result.Json.GetProperty("status").GetString());
        Assert.Empty(result.Json.GetProperty("warnings").EnumerateArray());
        JsonElement scenario = Assert.Single(result.Json.GetProperty("scenarios").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, scenario.GetProperty("durationChangePercent").ValueKind);
    }

    [Fact]
    public async Task Compare_WithRealMetricsReportTypes_DetectsCountChangeAsync()
    {
        JsonSerializerOptions options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        string baseJson = JsonSerializer.Serialize(
            new QueryMetricsReport([new QueryScenarioMetrics("ScenarioA", 3, 12, 100, "hash-a")]),
            options
        );
        string headJson = JsonSerializer.Serialize(
            new QueryMetricsReport([new QueryScenarioMetrics("ScenarioA", 4, 12, 100, "hash-a")]),
            options
        );

        ToolResult result = await RunToolAsync(baseJson, headJson);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal("failed", result.Json.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Compare_WithShapeChangeAndLabelOverride_PassesAndListsFailureAsync()
    {
        string head = """
            {
              "scenarios": [
                {
                  "name": "ScenarioA",
                  "commandCount": 4,
                  "rowsRead": 12,
                  "durationMs": 100,
                  "sqlHash": "hash-b"
                }
              ]
            }
            """;

        ToolResult result = await RunToolAsync(BaseJson, head, overrideChanges: true);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("overridden", result.Json.GetProperty("status").GetString());
        JsonElement failure = Assert.Single(result.Json.GetProperty("failures").EnumerateArray());
        Assert.Equal("ScenarioA", failure.GetProperty("name").GetString());
    }

    private static async Task<ToolResult> RunToolAsync(
        string baseJson,
        string headJson,
        bool overrideChanges = false
    )
    {
        string directory = Path.Combine(Path.GetTempPath(), $"jsonapi-compare-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        try
        {
            await EnsureToolBuiltAsync();
            string basePath = Path.Combine(directory, "base.json");
            string headPath = Path.Combine(directory, "head.json");
            string outputPath = Path.Combine(directory, "comparison.json");
            await File.WriteAllTextAsync(basePath, baseJson);
            await File.WriteAllTextAsync(headPath, headJson);

            ProcessStartInfo startInfo = new("dotnet")
            {
                WorkingDirectory = RepoRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            startInfo.ArgumentList.Add("run");
            startInfo.ArgumentList.Add(ToolPath);
            startInfo.ArgumentList.Add("--no-build");
            startInfo.ArgumentList.Add("--");
            startInfo.ArgumentList.Add("--base");
            startInfo.ArgumentList.Add(basePath);
            startInfo.ArgumentList.Add("--head");
            startInfo.ArgumentList.Add(headPath);
            startInfo.ArgumentList.Add("--output");
            startInfo.ArgumentList.Add(outputPath);
            if (overrideChanges)
                startInfo.ArgumentList.Add("--override");

            using Process process = Process.Start(startInfo)!;
            string stdout = await process.StandardOutput.ReadToEndAsync();
            string stderr = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            Assert.True(
                File.Exists(outputPath),
                $"No output file. Exit {process.ExitCode}. Out: {stdout}. Err: {stderr}"
            );
            using JsonDocument document = JsonDocument.Parse(
                await File.ReadAllTextAsync(outputPath)
            );
            return new ToolResult(process.ExitCode, document.RootElement.Clone());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static async Task EnsureToolBuiltAsync()
    {
        if (_toolBuilt)
            return;

        await BuildLock.WaitAsync();
        try
        {
            if (_toolBuilt)
                return;

            ProcessStartInfo startInfo = new("dotnet")
            {
                WorkingDirectory = RepoRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            startInfo.ArgumentList.Add("build");
            startInfo.ArgumentList.Add(ToolPath);
            startInfo.ArgumentList.Add("--nologo");

            using Process process = Process.Start(startInfo)!;
            Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
            Task<string> stderrTask = process.StandardError.ReadToEndAsync();
            string stderr = await stderrTask;
            await stdoutTask;
            await process.WaitForExitAsync();
            Assert.True(process.ExitCode == 0, $"Tool build failed. Err: {stderr}");
            _toolBuilt = true;
        }
        finally
        {
            BuildLock.Release();
        }
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "JsonApiToolkit.sln")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not find the repository root.");
    }

    private sealed record ToolResult(int ExitCode, JsonElement Json);
}
