namespace JsonApiToolkit.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class QueryMetricsTests
{
    [Fact]
    public async Task MeasureAsync_WithMetricsPathSet_RunsScenarioThreeTimesAsync()
    {
        string path = Path.Combine(Path.GetTempPath(), $"jsonapi-metrics-{Guid.NewGuid():N}.json");
        string? previousPath = Environment.GetEnvironmentVariable(QueryMetrics.PathVariable);
        Environment.SetEnvironmentVariable(QueryMetrics.PathVariable, path);

        try
        {
            int calls = 0;
            int result = await QueryMetrics.MeasureAsync(
                new CommandRecorder(),
                () =>
                {
                    calls++;
                    return Task.FromResult(42);
                },
                "RepeatedScenario"
            );

            Assert.Equal(42, result);
            Assert.Equal(3, calls);
            Assert.True(File.Exists(path));
        }
        finally
        {
            Environment.SetEnvironmentVariable(QueryMetrics.PathVariable, previousPath);
            File.Delete(path);
        }
    }

    [Fact]
    public void Median_WithUnsortedValues_ReturnsMiddleValue()
    {
        Assert.Equal(10, QueryMetrics.Median([100, 1, 10]));
    }

    [Fact]
    public void HashSql_WithWhitespaceDifferences_ReturnsSameHash()
    {
        string first = QueryMetrics.HashSql([
            new RecordedCommand { Sql = "SELECT a, b\nFROM t WHERE id = @p0" },
        ]);
        string second = QueryMetrics.HashSql([
            new RecordedCommand { Sql = "SELECT   a, b\r\n  FROM t   WHERE id = @p0" },
        ]);

        Assert.Equal(first, second);
    }

    [Fact]
    public void HashSql_WithDifferentSql_ReturnsDifferentHash()
    {
        string first = QueryMetrics.HashSql([new RecordedCommand { Sql = "SELECT a FROM t" }]);
        string second = QueryMetrics.HashSql([new RecordedCommand { Sql = "SELECT a FROM u" }]);

        Assert.NotEqual(first, second);
    }
}
