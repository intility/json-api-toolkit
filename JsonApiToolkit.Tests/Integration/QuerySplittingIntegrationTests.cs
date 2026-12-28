using System.Net;
using System.Text.Json;
using JsonApiToolkit.Extensions;
using JsonApiToolkit.Models.Documents;
using JsonApiToolkit.Models.Resources;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace JsonApiToolkit.Tests.Integration;

/// <summary>
/// Integration tests that run against Postgres to observe query splitting.
/// </summary>
[Collection(PostgresCollection3.Name3)]
public class QuerySplittingIntegrationTests : IAsyncLifetime
{
    private readonly PostgresFixture _postgres;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };
    private IHost _host = null!;
    private HttpClient _client = null!;

    public QuerySplittingIntegrationTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    public async Task InitializeAsync()
    {
        string connectionString = await _postgres.CreateDatabaseAsync();

        _host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddDbContext<QueryTestDbContext>(options =>
                            options
                                .UseNpgsql(connectionString, npgsql =>
                                    npgsql.UseQuerySplittingBehavior(
                                        QuerySplittingBehavior.SplitQuery
                                    )
                                )
                                .AddInterceptors(_postgres.Commands)
                        );
                        services.AddControllers();
                        services.AddJsonApiToolkit();
                    })
                    .Configure(app =>
                    {
                        app.UseRouting();
                        app.UseEndpoints(endpoints => endpoints.MapControllers());

                        using var scope = app.ApplicationServices.CreateScope();
                        var context =
                            scope.ServiceProvider.GetRequiredService<QueryTestDbContext>();
                        context.Database.EnsureCreated();
                        SeedData(context);
                    });
            })
            .Build();

        _host.Start();
        _client = _host.GetTestClient();
    }

    public Task DisposeAsync()
    {
        _client?.Dispose();
        _host?.Dispose();
        return Task.CompletedTask;
    }

    private static void SeedData(QueryTestDbContext context)
    {
        context.Articles.AddRange(
            new QueryTestArticle
            {
                Id = 1,
                Title = "First Article",
                Content = "Content A",
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                IsPublished = true,
                ViewCount = 10,
                Comments =
                {
                    new QueryTestComment { Id = 11, Text = "Keep" },
                    new QueryTestComment { Id = 12, Text = "Drop" },
                },
                Tags =
                {
                    new QueryTestTag { Id = 101, Name = "news" },
                    new QueryTestTag { Id = 102, Name = "tech" },
                },
            },
            new QueryTestArticle
            {
                Id = 2,
                Title = "Second Article",
                Content = "Content B",
                CreatedAt = new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                IsPublished = true,
                ViewCount = 20,
                Comments =
                {
                    new QueryTestComment { Id = 21, Text = "Keep" },
                    new QueryTestComment { Id = 22, Text = "Drop" },
                },
                Tags =
                {
                    new QueryTestTag { Id = 201, Name = "tech" },
                },
            },
            new QueryTestArticle
            {
                Id = 3,
                Title = "Third Article",
                Content = "Content C",
                CreatedAt = new DateTime(2024, 1, 3, 0, 0, 0, DateTimeKind.Utc),
                IsPublished = true,
                ViewCount = 30,
                Comments =
                {
                    new QueryTestComment { Id = 31, Text = "Drop" },
                },
            }
        );
        context.SaveChanges();
    }

    [Fact]
    public async Task BuildJsonApiQueryAsync_WithFilteredAndUnfilteredCollectionIncludes_SplitsQueryAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_postgres.Commands, () =>
            _client.GetAsync(
                "/api/articles/build?include=comments,tags&filter[comments][text][eq]=Keep"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var articles = JsonSerializer.Deserialize<List<BuildArticleResponse>>(
            await response.Content.ReadAsStringAsync(),
            _jsonOptions
        );

        Assert.NotNull(articles);
        Assert.Equal(3, articles.Count);

        var first = articles.Single(a => a.Id == 1);
        Assert.Equal(new[] { 11 }, first.CommentIds);
        Assert.Equal(new[] { 101, 102 }, first.TagIds.Order());

        var second = articles.Single(a => a.Id == 2);
        Assert.Equal(new[] { 21 }, second.CommentIds);
        Assert.Equal(new[] { 201 }, second.TagIds);

        var third = articles.Single(a => a.Id == 3);
        Assert.Empty(third.CommentIds);
        Assert.Empty(third.TagIds);

        AssertSplitQueriesForCommentsAndTags();
    }

    [Fact]
    public async Task JsonApiQueryAsync_WithPaginationAndIncludes_SplitsQueryAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_postgres.Commands, () =>
            _client.GetAsync(
                "/api/articles?include=comments,tags&page[number]=1&page[size]=2&sort=id"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = JsonSerializer.Deserialize<JsonApiCollectionDocument<ResourceObject>>(
            await response.Content.ReadAsStringAsync(),
            _jsonOptions
        );

        Assert.NotNull(document?.Data);
        Assert.Equal(new[] { "1", "2" }, document.Data.Select(r => r.Id));

        Assert.NotNull(document.Included);
        var commentIds = document
            .Included.Where(r => r.Type == "queryTestComment")
            .Select(r => r.Id)
            .OrderBy(id => id);
        var tagIds = document
            .Included.Where(r => r.Type == "queryTestTag")
            .Select(r => r.Id)
            .OrderBy(id => id);
        Assert.Equal(new[] { "11", "12", "21", "22" }, commentIds);
        Assert.Equal(new[] { "101", "102", "201" }, tagIds);

        AssertSplitQueriesForCommentsAndTags();
    }

    [Fact]
    public async Task JsonApiQueryAsync_WithPaginationAndFilteredInclude_SplitsQueryAsync()
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(_postgres.Commands, () =>
            _client.GetAsync(
                "/api/articles?include=comments,tags&filter[comments][text][eq]=Keep&page[number]=1&page[size]=2&sort=id"
            )
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = JsonSerializer.Deserialize<JsonApiCollectionDocument<ResourceObject>>(
            await response.Content.ReadAsStringAsync(),
            _jsonOptions
        );

        Assert.NotNull(document?.Data);
        Assert.Equal(new[] { "1", "2" }, document.Data.Select(r => r.Id));

        Assert.NotNull(document.Included);
        var commentIds = document
            .Included.Where(r => r.Type == "queryTestComment")
            .Select(r => r.Id)
            .OrderBy(id => id);
        var tagIds = document
            .Included.Where(r => r.Type == "queryTestTag")
            .Select(r => r.Id)
            .OrderBy(id => id);
        Assert.Equal(new[] { "11", "21" }, commentIds);
        Assert.Equal(new[] { "101", "102", "201" }, tagIds);

        AssertSplitQueriesForCommentsAndTags();
    }

    private void AssertSplitQueriesForCommentsAndTags()
    {
        IReadOnlyList<string> commands = _postgres.Commands.Commands;
        Assert.DoesNotContain(commands, sql =>
            sql.Contains("\"Comments\"") && sql.Contains("\"Tags\"")
        );
        Assert.Contains(commands, sql => sql.Contains("\"Comments\""));
        Assert.Contains(commands, sql => sql.Contains("\"Tags\""));
    }

    private sealed class BuildArticleResponse
    {
        public int Id { get; set; }
        public List<int> CommentIds { get; set; } = new();
        public List<int> TagIds { get; set; } = new();
    }
}
