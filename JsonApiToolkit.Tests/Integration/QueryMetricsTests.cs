namespace JsonApiToolkit.Tests.Integration;

public class QueryMetricsTests
{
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
