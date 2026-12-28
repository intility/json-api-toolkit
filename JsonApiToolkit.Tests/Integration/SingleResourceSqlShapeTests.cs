using System.Net;
using System.Text.Json;
using JsonApiToolkit.Models.Documents;
using JsonApiToolkit.Models.Resources;

namespace JsonApiToolkit.Tests.Integration;

/// <summary>
/// Checks the SQL shape of the single-resource query path against Postgres.
/// </summary>
[Collection(PostgresCollection2.Name2)]
public class SingleResourceSqlShapeTests : IClassFixture<PostgresScenarioHostFixture>
{
    private readonly PostgresScenarioHost _host;

    public SingleResourceSqlShapeTests(PostgresScenarioHostFixture fixture)
    {
        _host = fixture.Host;
    }

    [Fact]
    public async Task SingleResource_WithNestedIncludes_LoadsRelatedResourcesAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync("/api/scenario/articles/1?include=comments.author")
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiDocument<ResourceObject> document = await _host.ReadDocumentAsync(response);
        Assert.Equal("1", document.Data!.Id);

        Assert.NotNull(document.Included);
        Assert.Equal(
            ScenarioData.CommentsPerArticle,
            document.Included.Count(resource => resource.Type == "scenarioComment")
        );
        Assert.Equal(
            Math.Min(ScenarioData.CommentsPerArticle, ScenarioData.AuthorCount),
            document.Included.Count(resource => resource.Type == "scenarioAuthor")
        );

        string sql = Assert.Single(_host.Commands.Commands);
        Assert.Contains("\"Comments\"", sql);
        Assert.Contains("\"Authors\"", sql);
    }

    [Fact]
    public async Task SingleResource_WithFilteredInclude_FiltersIncludedResourcesAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync(
                "/api/scenario/articles/1?include=comments"
                    + "&filter[comments][text][eq]="
                    + Uri.EscapeDataString("Sample comment 1 on article 1")
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiDocument<ResourceObject> document = await _host.ReadDocumentAsync(response);
        Assert.Equal("1", document.Data!.Id);

        Assert.NotNull(document.Included);
        ResourceObject comment = Assert.Single(document.Included);
        Assert.Equal("scenarioComment", comment.Type);

        string sql = Assert.Single(_host.Commands.Commands);
        Assert.Contains("\"Text\" = ", sql);
    }

    [Fact]
    public async Task SingleResource_WithFilterExcludingResource_ReturnsNotFoundAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync("/api/scenario/articles/1?filter[title]=Sample%20Article%202")
        );

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Single(_host.Commands.Commands);
    }
}
