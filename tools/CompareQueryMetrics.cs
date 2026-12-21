#:property PublishAot=false
using System.Text.Json;

const double DurationWarnPercent = 25;
const double DurationWarnMinMs = 50;

JsonSerializerOptions jsonOptions = new()
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    WriteIndented = true,
};

string? basePath = null;
string? headPath = null;
string? outputPath = null;
bool overrideChanges = false;

int index = 0;
while (index < args.Length)
{
    string argument = args[index++];
    switch (argument)
    {
        case "--base":
            if (index >= args.Length)
                return Usage("Missing value for --base.");
            basePath = args[index++];
            break;
        case "--head":
            if (index >= args.Length)
                return Usage("Missing value for --head.");
            headPath = args[index++];
            break;
        case "--output":
            if (index >= args.Length)
                return Usage("Missing value for --output.");
            outputPath = args[index++];
            break;
        case "--override":
            overrideChanges = true;
            break;
        default:
            return Usage($"Unknown argument: {argument}");
    }
}

if (basePath is null || headPath is null || outputPath is null)
    return Usage("Missing required argument.");

QueryMetricsReport baseReport = ReadReport(basePath);
QueryMetricsReport headReport = ReadReport(headPath);

Dictionary<string, QueryScenarioMetrics> baseScenarios = baseReport.Scenarios.ToDictionary(
    scenario => scenario.Name
);
Dictionary<string, QueryScenarioMetrics> headScenarios = headReport.Scenarios.ToDictionary(
    scenario => scenario.Name
);

List<ScenarioComparison> scenarios = [];
List<ScenarioComparison> failures = [];
List<ScenarioComparison> warnings = [];
List<string> newScenarios = [];
List<string> removedScenarios = [];

foreach (string name in baseScenarios.Keys.Union(headScenarios.Keys).Order(StringComparer.Ordinal))
{
    if (!baseScenarios.TryGetValue(name, out QueryScenarioMetrics? baseMetrics))
    {
        newScenarios.Add(name);
        continue;
    }

    if (!headScenarios.TryGetValue(name, out QueryScenarioMetrics? headMetrics))
    {
        removedScenarios.Add(name);
        continue;
    }

    double? durationChangePercent =
        baseMetrics.DurationMs > 0
            ? Math.Round(
                (headMetrics.DurationMs - baseMetrics.DurationMs) / baseMetrics.DurationMs * 100,
                1
            )
            : null;
    bool durationWarning =
        baseMetrics.DurationMs > 0
        && headMetrics.DurationMs - baseMetrics.DurationMs >= DurationWarnMinMs
        && headMetrics.DurationMs > baseMetrics.DurationMs * (1 + DurationWarnPercent / 100);

    ScenarioComparison comparison = new(
        name,
        baseMetrics.CommandCount,
        headMetrics.CommandCount,
        baseMetrics.CommandCount != headMetrics.CommandCount,
        baseMetrics.SqlHash,
        headMetrics.SqlHash,
        baseMetrics.SqlHash != headMetrics.SqlHash,
        baseMetrics.DurationMs,
        headMetrics.DurationMs,
        durationChangePercent,
        durationWarning
    );
    scenarios.Add(comparison);

    if (comparison.CommandCountChanged || comparison.SqlShapeChanged)
        failures.Add(comparison);
    if (comparison.DurationWarning)
        warnings.Add(comparison);
}

string status =
    failures.Count == 0 ? "pass"
    : overrideChanges ? "overridden"
    : "failed";
ComparisonReport report = new(
    status,
    failures,
    warnings,
    newScenarios,
    removedScenarios,
    scenarios
);

string? outputDirectory = Path.GetDirectoryName(outputPath);
if (!string.IsNullOrEmpty(outputDirectory))
    Directory.CreateDirectory(outputDirectory);
File.WriteAllText(outputPath, JsonSerializer.Serialize(report, jsonOptions));

Console.WriteLine($"Query metrics comparison: {status}");
foreach (ScenarioComparison failure in failures)
{
    List<string> changes = [];
    if (failure.CommandCountChanged)
        changes.Add($"command count {failure.BaseCommandCount} -> {failure.HeadCommandCount}");
    if (failure.SqlShapeChanged)
        changes.Add("SQL shape changed");
    Console.WriteLine($"  failure: {failure.Name}: {string.Join(", ", changes)}");
}
foreach (ScenarioComparison warning in warnings)
    Console.WriteLine(
        $"  warning: {warning.Name}: duration {warning.BaseDurationMs} ms -> {warning.HeadDurationMs} ms ({warning.DurationChangePercent:+0.0;-0.0}%)"
    );
foreach (string name in newScenarios)
    Console.WriteLine($"  new scenario: {name}");
foreach (string name in removedScenarios)
    Console.WriteLine($"  removed scenario: {name}");

return status == "failed" ? 1 : 0;

int Usage(string message)
{
    Console.Error.WriteLine(message);
    Console.Error.WriteLine(
        "Usage: dotnet run CompareQueryMetrics.cs -- --base <file> --head <file> --output <file> [--override]"
    );
    return 2;
}

QueryMetricsReport ReadReport(string path)
{
    QueryMetricsReport? report = JsonSerializer.Deserialize<QueryMetricsReport>(
        File.ReadAllText(path),
        jsonOptions
    );
    return report is null
        ? throw new InvalidOperationException($"Could not read a report from {path}.")
        : report;
}

sealed record QueryMetricsReport(IReadOnlyList<QueryScenarioMetrics> Scenarios);

sealed record QueryScenarioMetrics(
    string Name,
    int CommandCount,
    long RowsRead,
    double DurationMs,
    string SqlHash
);

sealed record ScenarioComparison(
    string Name,
    int BaseCommandCount,
    int HeadCommandCount,
    bool CommandCountChanged,
    string BaseSqlHash,
    string HeadSqlHash,
    bool SqlShapeChanged,
    double BaseDurationMs,
    double HeadDurationMs,
    double? DurationChangePercent,
    bool DurationWarning
);

sealed record ComparisonReport(
    string Status,
    IReadOnlyList<ScenarioComparison> Failures,
    IReadOnlyList<ScenarioComparison> Warnings,
    IReadOnlyList<string> NewScenarios,
    IReadOnlyList<string> RemovedScenarios,
    IReadOnlyList<ScenarioComparison> Scenarios
);
