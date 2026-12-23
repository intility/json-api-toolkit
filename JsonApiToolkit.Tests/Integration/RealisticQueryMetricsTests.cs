using System.Diagnostics;
using System.Net;
using JsonApiToolkit.Models.Documents;
using JsonApiToolkit.Models.Resources;
using Microsoft.EntityFrameworkCore;

namespace JsonApiToolkit.Tests.Integration;

/// <summary>
/// Acceptance tests for realistic query metrics data and scenarios.
/// </summary>
[Collection(PostgresCollection.Name)]
public class RealisticQueryMetricsTests : IAsyncLifetime
{
    private const int ScenarioRowCount = 200;
    private const int SeedRowCount = 1000;
    private const int ReactionsPerComment = 2;

    private readonly PostgresFixture _postgres;
    private PostgresScenarioHost _host = null!;

    public RealisticQueryMetricsTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    public async Task InitializeAsync()
    {
        string? previous = Environment.GetEnvironmentVariable(ScenarioData.RowCountVariable);
        Environment.SetEnvironmentVariable(
            ScenarioData.RowCountVariable,
            ScenarioRowCount.ToString()
        );
        try
        {
            _host = await PostgresScenarioHost.StartAsync(_postgres);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ScenarioData.RowCountVariable, previous);
        }
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
            await _host.DisposeAsync();
    }

    [Fact]
    public async Task DeepInclude_WithPagination_ReturnsRealisticSliceAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_host, () =>
            _host.Client.GetAsync(
                "/api/scenario/articles?include=comments.reactions.author"
                    + "&page[number]=1&page[size]=100&sort=id"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiCollectionDocument<ResourceObject> document =
            await _host.ReadCollectionDocumentAsync(response);
        Assert.Equal(100, document.Data.Count());
        Assert.Equal(100 * ScenarioData.CommentsPerArticle, CountType(document, "scenarioComment"));
        Assert.Equal(
            100 * ScenarioData.CommentsPerArticle * ReactionsPerComment,
            CountType(document, "scenarioReaction")
        );
        Assert.True(CountType(document, "scenarioAuthor") > 0);
    }

    [Fact]
    public async Task SeedAsync_WithLargeRowCount_UsesBulkInsertsAsync()
    {
        string connectionString = await _postgres.CreateDatabaseAsync();
        DbContextOptions<ScenarioDbContext> options =
            new DbContextOptionsBuilder<ScenarioDbContext>()
                .UseNpgsql(connectionString)
                .AddInterceptors(_postgres.Commands)
                .Options;

        await using ScenarioDbContext context = new(options);
        await context.Database.EnsureCreatedAsync();

        string? previous = Environment.GetEnvironmentVariable(ScenarioData.RowCountVariable);
        Environment.SetEnvironmentVariable(ScenarioData.RowCountVariable, SeedRowCount.ToString());

        try
        {
            _postgres.Commands.Clear();
            await ScenarioData.SeedAsync(context);
            IReadOnlyList<string> commands = _postgres.Commands.Commands;

            int insertCommands = commands.Count(command =>
                command.Contains("INSERT INTO", StringComparison.OrdinalIgnoreCase)
            );
            Assert.InRange(insertCommands, 1, 5);
            Assert.Equal(SeedRowCount, await context.Articles.CountAsync());
            Assert.Equal(
                SeedRowCount * ScenarioData.CommentsPerArticle,
                await context.Comments.CountAsync()
            );
            Assert.Equal(
                SeedRowCount * ScenarioData.TagsPerArticle,
                await context.Tags.CountAsync()
            );
            Assert.Equal(
                SeedRowCount * ScenarioData.CommentsPerArticle * ReactionsPerComment,
                await context
                    .Database.SqlQueryRaw<int>(
                        "SELECT count(*)::int AS \"Value\" FROM \"Reactions\""
                    )
                    .SingleAsync()
            );
            Assert.Equal(ScenarioData.AuthorCount, await context.Authors.CountAsync());

            ScenarioArticle first = await context.Articles.SingleAsync(article => article.Id == 1);
            Assert.Equal("Sample Article 1", first.Title);
            Assert.Equal(1, first.AuthorId);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ScenarioData.RowCountVariable, previous);
        }
    }

    private static int CountType(JsonApiCollectionDocument<ResourceObject> document, string type) =>
        document.Included!.Count(resource => resource.Type == type);
}
