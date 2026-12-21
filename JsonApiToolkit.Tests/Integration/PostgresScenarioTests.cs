using System.Net;
using System.Text.Json;
using JsonApiToolkit.Models.Documents;
using JsonApiToolkit.Models.Resources;

namespace JsonApiToolkit.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class PostgresScenarioTests : IAsyncLifetime
{
    private readonly PostgresFixture _postgres;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };
    private PostgresScenarioHost? _host;

    public PostgresScenarioTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    public async Task InitializeAsync()
    {
        _host = await PostgresScenarioHost.StartAsync(_postgres);
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
            await _host.DisposeAsync();
    }

    [Fact]
    public async Task GetArticlesAsync_WithNestedIncludes_ReturnsSeededDataAndRecordsCommandsAsync()
    {
        PostgresScenarioHost host = _host!;
        host.Commands.Clear();

        HttpResponseMessage response = await host.Client.GetAsync(
            "/api/scenario/articles?include=comments,tags,comments.author&sort=id"
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiCollectionDocument<ResourceObject>? document = JsonSerializer.Deserialize<
            JsonApiCollectionDocument<ResourceObject>
        >(await response.Content.ReadAsStringAsync(), _jsonOptions);

        Assert.NotNull(document?.Data);
        Assert.Equal(ScenarioData.RowCount, document.Data.Count());
        Assert.Equal("1", document.Data.First().Id);

        Assert.NotNull(document.Included);
        Assert.Equal(
            ScenarioData.RowCount * ScenarioData.CommentsPerArticle,
            document.Included.Count(IsType("scenarioComment"))
        );
        Assert.Equal(
            ScenarioData.RowCount * ScenarioData.TagsPerArticle,
            document.Included.Count(IsType("scenarioTag"))
        );
        Assert.Equal(ScenarioData.AuthorCount, document.Included.Count(IsType("scenarioAuthor")));

        IReadOnlyList<string> commands = host.Commands.Commands;
        Assert.NotEmpty(commands);
        Assert.Contains(commands, sql => sql.Contains("SELECT"));
    }

    private static Func<ResourceObject, bool> IsType(string type) =>
        resource => resource.Type == type;
}

public class ScenarioDataTests
{
    [Theory]
    [InlineData(null, ScenarioData.DefaultRowCount)]
    [InlineData("", ScenarioData.DefaultRowCount)]
    [InlineData("12", 12)]
    public void ParseRowCount_WithValidValue_ReturnsCount(string? value, int expected)
    {
        Assert.Equal(expected, ScenarioData.ParseRowCount(value));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("abc")]
    public void ParseRowCount_WithInvalidValue_Throws(string value)
    {
        Assert.Throws<InvalidOperationException>(() => ScenarioData.ParseRowCount(value));
    }
}
