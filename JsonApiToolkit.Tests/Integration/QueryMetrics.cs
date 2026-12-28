using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace JsonApiToolkit.Tests.Integration;

/// <summary>
/// Records query metrics for relational test scenarios when a report path is configured.
/// </summary>
public static class QueryMetrics
{
    public const string PathVariable = "JSONAPI_TEST_METRICS_PATH";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };
    private const int TimedRunCount = 3;

    private static readonly Lock Sync = new();
    private static readonly Dictionary<string, Dictionary<string, QueryScenarioMetrics>> Reports =
        new();

    /// <summary>
    /// Runs a scenario on the host and writes its metrics to the report when the path variable is set.
    /// The scenario name defaults to the calling test method name.
    /// </summary>
    public static Task<T> MeasureAsync<T>(
        PostgresScenarioHost host,
        Func<Task<T>> scenario,
        [CallerMemberName] string scenarioName = ""
    ) => MeasureAsync(host.Commands, scenario, scenarioName);

    /// <summary>
    /// Runs a scenario and writes its query metrics to the report when the path variable is set.
    /// The scenario name defaults to the calling test method name.
    /// </summary>
    public static Task<T> MeasureAsync<T>(
        CommandRecorder commands,
        Func<Task<T>> scenario,
        [CallerMemberName] string scenarioName = ""
    ) =>
        MeasureWithPathAsync(
            commands,
            scenario,
            Environment.GetEnvironmentVariable(PathVariable),
            scenarioName
        );

    /// <summary>
    /// Runs a scenario and writes its query metrics to an explicit report path. A null path does not record metrics.
    /// </summary>
    internal static async Task<T> MeasureWithPathAsync<T>(
        CommandRecorder commands,
        Func<Task<T>> scenario,
        string? path,
        [CallerMemberName] string scenarioName = ""
    )
    {
        int runCount = string.IsNullOrWhiteSpace(path) ? 1 : TimedRunCount;
        List<double> durations = new(runCount);
        T result = default!;
        IReadOnlyList<RecordedCommand> snapshot = [];

        for (int run = 0; run < runCount; run++)
        {
            commands.Clear();
            Stopwatch stopwatch = Stopwatch.StartNew();
            result = await scenario();
            stopwatch.Stop();
            durations.Add(stopwatch.Elapsed.TotalMilliseconds);
            snapshot = commands.Snapshot();
        }

        if (!string.IsNullOrWhiteSpace(path))
            Record(path, snapshot, scenarioName, TimeSpan.FromMilliseconds(Median(durations)));

        return result;
    }

    internal static double Median(List<double> values)
    {
        values.Sort();
        int middle = values.Count / 2;
        return values.Count % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) / 2;
    }

    private static void Record(
        string path,
        IReadOnlyList<RecordedCommand> commands,
        string scenarioName,
        TimeSpan duration
    )
    {
        QueryScenarioMetrics metrics = new(
            scenarioName,
            commands.Count,
            commands.Sum(command => command.RowsRead),
            duration.TotalMilliseconds,
            HashSql(commands)
        );

        lock (Sync)
        {
            if (!Reports.TryGetValue(path, out Dictionary<string, QueryScenarioMetrics>? scenarios))
            {
                scenarios = new Dictionary<string, QueryScenarioMetrics>();
                Reports[path] = scenarios;
            }

            scenarios[scenarioName] = metrics;
            QueryMetricsReport report = new([
                .. scenarios.Values.OrderBy(scenario => scenario.Name),
            ]);
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(path, JsonSerializer.Serialize(report, SerializerOptions));
        }
    }

    internal static string HashSql(IReadOnlyList<RecordedCommand> commands)
    {
        string normalized = string.Join(
            "\n",
            commands.Select(command => NormalizeSql(command.Sql))
        );
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string NormalizeSql(string sql) =>
        string.Join(' ', sql.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

/// <summary>
/// Query metrics for the scenarios in a test run.
/// </summary>
public sealed record QueryMetricsReport(IReadOnlyList<QueryScenarioMetrics> Scenarios);

/// <summary>
/// Query metrics for one test scenario.
/// </summary>
public sealed record QueryScenarioMetrics(
    string Name,
    int CommandCount,
    long RowsRead,
    double DurationMs,
    string SqlHash
);
