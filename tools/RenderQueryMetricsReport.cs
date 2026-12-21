#:property PublishAot=false
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

const int MaxInputBytes = 1024 * 1024;

JsonSerializerOptions jsonOptions = new()
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = false,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
};

string? inputPath = null;
string? outputPath = null;

int index = 0;
while (index < args.Length)
{
    string argument = args[index++];
    switch (argument)
    {
        case "--input":
            if (index >= args.Length)
                return Usage("Missing value for --input.");
            inputPath = args[index++];
            break;
        case "--output":
            if (index >= args.Length)
                return Usage("Missing value for --output.");
            outputPath = args[index++];
            break;
        default:
            return Usage($"Unknown argument: {argument}");
    }
}

if (inputPath is null || outputPath is null)
    return Usage("Missing required argument.");

if (!File.Exists(inputPath))
    return Fail($"Input file not found: {inputPath}");

string json;
try
{
    using FileStream stream = File.OpenRead(inputPath);
    byte[] buffer = new byte[MaxInputBytes + 1];
    int total = 0;
    int read;
    while (total < buffer.Length && (read = stream.Read(buffer, total, buffer.Length - total)) > 0)
        total += read;
    if (total > MaxInputBytes)
        return Fail($"Input file exceeds the size limit of {MaxInputBytes} bytes.");
    json = new UTF8Encoding(false, true).GetString(buffer, 0, total);
}
catch (DecoderFallbackException)
{
    return Fail("Input file is not valid UTF-8.");
}

ComparisonReport? report;
try
{
    report = JsonSerializer.Deserialize<ComparisonReport>(json, jsonOptions);
}
catch (JsonException exception)
{
    return Fail($"Invalid comparison JSON: {exception.Message}");
}

if (report is null)
    return Fail("Invalid comparison JSON: empty document.");
if (report.Status is not ("pass" or "overridden" or "failed"))
    return Fail($"Invalid comparison JSON: unknown status '{report.Status}'.");

StringBuilder markdown = new();
markdown.AppendLine("# Query metrics report");
markdown.AppendLine();
markdown.AppendLine(CultureInfo.InvariantCulture, $"**Status:** {FormatStatus(report.Status)}");
markdown.AppendLine();
markdown.AppendLine("| Compared | Failures | Warnings | New | Removed |");
markdown.AppendLine("| ---: | ---: | ---: | ---: | ---: |");
markdown.AppendLine(
    CultureInfo.InvariantCulture,
    $"| {report.Scenarios.Count} | {report.Failures.Count} | {report.Warnings.Count} | {report.NewScenarios.Count} | {report.RemovedScenarios.Count} |"
);
markdown.AppendLine();

if (report.Failures.Count > 0)
{
    markdown.AppendLine("## Failures");
    markdown.AppendLine();
    markdown.AppendLine("| Scenario | Changes |");
    markdown.AppendLine("| --- | --- |");
    foreach (ScenarioComparison failure in report.Failures)
        markdown.AppendLine(
            CultureInfo.InvariantCulture,
            $"| {Escape(failure.Name)} | {DescribeChanges(failure)} |"
        );
    markdown.AppendLine();
}

if (report.Warnings.Count > 0)
{
    markdown.AppendLine("## Warnings");
    markdown.AppendLine();
    markdown.AppendLine("| Scenario | Base | Head | Change |");
    markdown.AppendLine("| --- | ---: | ---: | ---: |");
    foreach (ScenarioComparison warning in report.Warnings)
        markdown.AppendLine(
            CultureInfo.InvariantCulture,
            $"| {Escape(warning.Name)} | {FormatDuration(warning.BaseDurationMs)} | {FormatDuration(warning.HeadDurationMs)} | {FormatChange(warning.DurationChangePercent)} |"
        );
    markdown.AppendLine();
}

if (report.NewScenarios.Count > 0)
{
    markdown.AppendLine("<details>");
    markdown.AppendLine(
        CultureInfo.InvariantCulture,
        $"<summary>New scenarios ({report.NewScenarios.Count})</summary>"
    );
    markdown.AppendLine();
    foreach (string name in report.NewScenarios)
        markdown.AppendLine(CultureInfo.InvariantCulture, $"- {Escape(name)}");
    markdown.AppendLine();
    markdown.AppendLine("</details>");
    markdown.AppendLine();
}

if (report.RemovedScenarios.Count > 0)
{
    markdown.AppendLine("<details>");
    markdown.AppendLine(
        CultureInfo.InvariantCulture,
        $"<summary>Removed scenarios ({report.RemovedScenarios.Count})</summary>"
    );
    markdown.AppendLine();
    foreach (string name in report.RemovedScenarios)
        markdown.AppendLine(CultureInfo.InvariantCulture, $"- {Escape(name)}");
    markdown.AppendLine();
    markdown.AppendLine("</details>");
    markdown.AppendLine();
}

markdown.AppendLine("## Scenarios");
markdown.AppendLine();
markdown.AppendLine("| Scenario | Commands | SQL shape | Base | Head | Change |");
markdown.AppendLine("| --- | ---: | --- | ---: | ---: | ---: |");
foreach (ScenarioComparison scenario in report.Scenarios)
{
    string commands = scenario.CommandCountChanged
        ? $"**{scenario.BaseCommandCount} → {scenario.HeadCommandCount}**"
        : scenario.HeadCommandCount.ToString(CultureInfo.InvariantCulture);
    string sqlShape = scenario.SqlShapeChanged ? "**changed**" : "unchanged";
    string change = FormatChange(scenario.DurationChangePercent);
    if (scenario.DurationWarning)
        change = $"⚠️ {change}";
    markdown.AppendLine(
        CultureInfo.InvariantCulture,
        $"| {Escape(scenario.Name)} | {commands} | {sqlShape} | {FormatDuration(scenario.BaseDurationMs)} | {FormatDuration(scenario.HeadDurationMs)} | {change} |"
    );
}

string? outputDirectory = Path.GetDirectoryName(outputPath);
if (!string.IsNullOrEmpty(outputDirectory))
    Directory.CreateDirectory(outputDirectory);
File.WriteAllText(outputPath, markdown.ToString(), new UTF8Encoding(false));

Console.WriteLine($"Query metrics report written to {outputPath}");
return 0;

int Usage(string message)
{
    Console.Error.WriteLine(message);
    Console.Error.WriteLine(
        "Usage: dotnet run RenderQueryMetricsReport.cs -- --input <file> --output <file>"
    );
    return 2;
}

int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}

string FormatStatus(string status) =>
    status switch
    {
        "pass" => "✅ Pass",
        "overridden" => "⚠️ Overridden",
        _ => "❌ Failed",
    };

string DescribeChanges(ScenarioComparison scenario)
{
    List<string> changes = [];
    if (scenario.CommandCountChanged)
        changes.Add($"command count {scenario.BaseCommandCount} → {scenario.HeadCommandCount}");
    if (scenario.SqlShapeChanged)
        changes.Add("SQL shape changed");
    return changes.Count == 0 ? "no change" : string.Join(", ", changes);
}

string FormatDuration(double durationMs) =>
    durationMs.ToString("0.0", CultureInfo.InvariantCulture) + " ms";

string FormatChange(double? changePercent) =>
    changePercent is double percent
        ? percent.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + "%"
        : "n/a";

string Escape(string value)
{
    StringBuilder builder = new(value.Length);
    foreach (char character in value)
    {
        switch (character)
        {
            case '&':
                builder.Append("&amp;");
                break;
            case '<':
                builder.Append("&lt;");
                break;
            case '>':
                builder.Append("&gt;");
                break;
            case '"':
                builder.Append("&quot;");
                break;
            case '\'':
                builder.Append("&#39;");
                break;
            case '@':
                builder.Append("&#64;");
                break;
            case '\n':
            case '\r':
            case '\t':
                builder.Append(' ');
                break;
            case '\\':
            case '`':
            case '*':
            case '_':
            case '{':
            case '}':
            case '[':
            case ']':
            case '(':
            case ')':
            case '#':
            case '+':
            case '-':
            case '.':
            case '!':
            case '|':
            case '~':
                builder.Append('\\').Append(character);
                break;
            default:
                builder.Append(char.IsControl(character) ? ' ' : character);
                break;
        }
    }
    return builder.ToString();
}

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
