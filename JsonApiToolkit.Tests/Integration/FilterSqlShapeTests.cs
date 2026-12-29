using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using JsonApiToolkit.Models.Documents;
using JsonApiToolkit.Models.Resources;

namespace JsonApiToolkit.Tests.Integration;

/// <summary>
/// Checks the SQL shape of filter operators, groups, and relationship paths against Postgres.
/// </summary>
[Collection(PostgresCollection3.Name3)]
public class FilterSqlShapeTests : IClassFixture<PostgresScenarioHostFixture>
{
    private readonly PostgresScenarioHost _host;

    public FilterSqlShapeTests(PostgresScenarioHostFixture fixture)
    {
        _host = fixture.Host;
    }

    [Fact]
    public async Task Filter_WithComparisonOperators_TranslatesToWhereClauseAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync(
                "/api/scenario/articles?filter[id][gt]=1&filter[id][lt]=5"
                    + "&filter[id][ge]=1&filter[id][le]=5&filter[id][ne]=3&sort=id"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiCollectionDocument<ResourceObject> document =
            await _host.ReadCollectionDocumentAsync(response);
        int[] expected = Enumerable
            .Range(1, ScenarioData.RowCount)
            .Where(id => id > 1 && id < 5 && id >= 1 && id <= 5 && id != 3)
            .ToArray();
        Assert.Equal(expected.Select(id => id.ToString()), document.Data.Select(r => r.Id));

        string dataSql = GetDataSql();
        Assert.Contains("\"Id\" > ", dataSql);
        Assert.Contains("\"Id\" < ", dataSql);
        Assert.Contains("\"Id\" >= ", dataSql);
        Assert.Contains("\"Id\" <= ", dataSql);
        Assert.Contains("\"Id\" <> ", dataSql);
    }

    [Fact]
    public async Task Filter_WithLikeInAndNinOperators_TranslatesToSqlAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync(
                "/api/scenario/articles?filter[title][like]=Sample%20Article"
                    + "&filter[id][in]=1,2,3&filter[id][nin]=2&sort=id"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiCollectionDocument<ResourceObject> document =
            await _host.ReadCollectionDocumentAsync(response);
        int[] expected = Enumerable
            .Range(1, Math.Min(ScenarioData.RowCount, 3))
            .Where(id => id != 2)
            .ToArray();
        Assert.Equal(expected.Select(id => id.ToString()), document.Data.Select(r => r.Id));

        string dataSql = GetDataSql();
        Assert.Contains("LIKE", dataSql);
        Assert.Contains("\"Id\" = ANY (@", dataSql.Split("NOT (")[0]);
        Assert.Contains("NOT (a.\"Id\" = ANY (@", dataSql);
    }

    [Fact]
    public async Task Filter_WithOrGroup_TranslatesToOrInSqlAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync(
                "/api/scenario/articles?filter[or][0][title]=Sample%20Article%201"
                    + "&filter[or][1][authorId]=2&sort=id"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiCollectionDocument<ResourceObject> document =
            await _host.ReadCollectionDocumentAsync(response);
        int[] expected = Enumerable
            .Range(1, ScenarioData.RowCount)
            .Where(id => id == 1 || ((id - 1) % ScenarioData.AuthorCount) + 1 == 2)
            .ToArray();
        Assert.Equal(expected.Select(id => id.ToString()), document.Data.Select(r => r.Id));

        string dataSql = GetDataSql();
        Assert.Contains(" OR ", dataSql);
    }

    [Fact]
    public async Task Filter_WithNotGroup_TranslatesToNegatedPredicateAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync(
                "/api/scenario/articles?filter[not][0][title]=Sample%20Article%201&sort=id"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiCollectionDocument<ResourceObject> document =
            await _host.ReadCollectionDocumentAsync(response);
        int[] expected = Enumerable.Range(2, Math.Max(ScenarioData.RowCount - 1, 0)).ToArray();
        Assert.Equal(expected.Select(id => id.ToString()), document.Data.Select(r => r.Id));

        string dataSql = GetDataSql();
        Assert.Contains("\"Title\" <> @", dataSql);
    }

    [Fact]
    public async Task Filter_WithReferenceNavigation_JoinsRelatedTableAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync(
                "/api/scenario/articles?filter[author.name]=Sample%20Author%201&sort=id"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiCollectionDocument<ResourceObject> document =
            await _host.ReadCollectionDocumentAsync(response);
        int[] expected = Enumerable
            .Range(1, ScenarioData.RowCount)
            .Where(id => ((id - 1) % ScenarioData.AuthorCount) + 1 == 1)
            .ToArray();
        Assert.Equal(expected.Select(id => id.ToString()), document.Data.Select(r => r.Id));

        string dataSql = GetDataSql();
        Assert.Contains("\"Authors\"", dataSql);
        Assert.Contains("\"Name\" = ", dataSql);
    }

    [Fact]
    public async Task Filter_WithCollectionNavigation_UsesExistsSubqueryAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync(
                "/api/scenario/articles?filter[comments.text]="
                    + Uri.EscapeDataString("Sample comment 1 on article 1")
                    + "&sort=id"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiCollectionDocument<ResourceObject> document =
            await _host.ReadCollectionDocumentAsync(response);
        Assert.Equal(["1"], document.Data.Select(r => r.Id));

        string dataSql = GetDataSql();
        Assert.Contains("EXISTS", dataSql);
        Assert.Contains("\"Comments\"", dataSql);
    }

    [Fact]
    public async Task Filter_WithPagination_CountQueryIncludesFilterAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync(
                "/api/scenario/articles?filter[authorId]=1&page[number]=1&page[size]=2&sort=id"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiCollectionDocument<ResourceObject> document =
            await _host.ReadCollectionDocumentAsync(response);

        int matchingCount = Enumerable
            .Range(1, ScenarioData.RowCount)
            .Count(id => ((id - 1) % ScenarioData.AuthorCount) + 1 == 1);
        Assert.Equal(matchingCount, GetPaginationValue(document.Meta!, "totalResources"));

        string countSql = GetCountSql();
        Assert.Contains("WHERE", countSql);
        Assert.Contains("\"AuthorId\" = ", countSql);

        string dataSql = GetDataSql();
        Assert.Contains("WHERE", dataSql);
        Assert.Contains("LIMIT", dataSql);
    }

    [Fact]
    public async Task ApplyFiltersOnly_WithFilter_TranslatesToWhereClauseAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync("/api/scenario/articles/filtered-count?filter[authorId]=1")
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        int matchingCount = Enumerable
            .Range(1, ScenarioData.RowCount)
            .Count(id => ((id - 1) % ScenarioData.AuthorCount) + 1 == 1);
        Assert.Equal(matchingCount, json.RootElement.GetProperty("count").GetInt32());

        string countSql = GetCountSql();
        Assert.Contains("WHERE", countSql);
        Assert.Contains("\"AuthorId\" = ", countSql);
    }

    private string GetDataSql()
    {
        string sql = Assert.Single(_host.Commands.Commands, command =>
            !command.Contains("count(", StringComparison.OrdinalIgnoreCase)
        );
        return Regex.Replace(sql, @"\s+", " ").Trim();
    }

    private string GetCountSql()
    {
        string sql = Assert.Single(_host.Commands.Commands, command =>
            command.Contains("count(", StringComparison.OrdinalIgnoreCase)
        );
        return Regex.Replace(sql, @"\s+", " ").Trim();
    }

    private static int GetPaginationValue(Dictionary<string, object> meta, string key)
    {
        Assert.True(meta.TryGetValue("pagination", out object? pagination));
        Assert.Equal(JsonValueKind.Object, ((JsonElement)pagination).ValueKind);
        return ((JsonElement)pagination).GetProperty(key).GetInt32();
    }
}
