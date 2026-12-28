using System.Net;
using System.Text.RegularExpressions;
using JsonApiToolkit.Models.Documents;
using JsonApiToolkit.Models.Resources;

namespace JsonApiToolkit.Tests.Integration;

/// <summary>
/// Checks the SQL shape of the main query paths against Postgres.
/// </summary>
[Collection(PostgresCollection2.Name2)]
public class SqlShapeTests : IClassFixture<PostgresScenarioHostFixture>
{
    private readonly PostgresScenarioHost _host;

    public SqlShapeTests(PostgresScenarioHostFixture fixture)
    {
        _host = fixture.Host;
    }

    [Fact]
    public async Task Filter_IsTranslatedToWhereClauseAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync("/api/scenario/articles?filter[title]=Sample%20Article%201")
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiCollectionDocument<ResourceObject> document =
            await _host.ReadCollectionDocumentAsync(response);
        Assert.Equal(["1"], document.Data.Select(resource => resource.Id));

        string dataSql = GetDataSql();
        Assert.Contains("WHERE", dataSql);
        Assert.Contains("\"Title\" = ", dataSql);
    }

    [Fact]
    public async Task Sort_IncludesSortKeyAndIdTieBreakerInOrderByAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync("/api/scenario/articles?sort=-title&page[number]=1&page[size]=2")
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        string dataSql = GetDataSql();
        Assert.Contains("ORDER BY", dataSql);
        Assert.Matches("ORDER BY .*\"Title\" DESC, .*\"Id\" DESC", dataSql);
    }

    [Fact]
    public async Task Sort_WithMultipleFields_ChainsOrderByWithIdTieBreakerAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync(
                "/api/scenario/articles?sort=authorId,-title&page[number]=1&page[size]=2"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        string dataSql = GetDataSql();
        Assert.Matches("ORDER BY .*\"AuthorId\", .*\"Title\" DESC, .*\"Id\" DESC", dataSql);
    }

    [Fact]
    public async Task Pagination_UsesLimitAndOffsetAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync("/api/scenario/articles?page[number]=2&page[size]=1")
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        string dataSql = GetDataSql();
        Assert.Contains("LIMIT", dataSql);
        if (ScenarioData.RowCount > 1)
            Assert.Contains("OFFSET", dataSql);
    }

    [Fact]
    public async Task SparseFieldset_SelectsOnlyRequestedColumnsAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync("/api/scenario/articles?fields[articles]=title")
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        string dataSql = GetDataSql();
        int selectEnd = dataSql.IndexOf(" FROM ", StringComparison.Ordinal);
        Assert.True(selectEnd > 0);
        string selectList = dataSql["SELECT ".Length..selectEnd];
        Assert.Contains("\"Id\"", selectList);
        Assert.Contains("\"Title\"", selectList);
        Assert.DoesNotContain("\"AuthorId\"", selectList);
    }

    [Fact]
    public async Task TotalCount_RunsAsOneCountQueryAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync("/api/scenario/articles?page[number]=1&page[size]=2")
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        string countSql = Assert.Single(_host.Commands.Commands, sql =>
            sql.Contains("count(", StringComparison.OrdinalIgnoreCase)
        );
        Assert.Contains("FROM \"Articles\"", countSql);
    }

    private string GetDataSql()
    {
        string sql = Assert.Single(_host.Commands.Commands, command =>
            !command.Contains("count(", StringComparison.OrdinalIgnoreCase)
        );
        return Regex.Replace(sql, @"\s+", " ").Trim();
    }
}
