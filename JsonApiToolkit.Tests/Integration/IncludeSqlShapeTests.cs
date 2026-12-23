using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using JsonApiToolkit.Models.Documents;
using JsonApiToolkit.Models.Resources;
using Microsoft.EntityFrameworkCore;

namespace JsonApiToolkit.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class IncludeSqlShapeTests : IAsyncLifetime
{
    private const string FilteredCommentText = "Sample comment 1 on article 1";
    private const string FilterPredicate = $"\"Text\" = '{FilteredCommentText}'";
    private const string TieBreakerOrderBy = "ORDER BY a.\"AuthorId\", a.\"Id\"";
    private readonly PostgresFixture _postgres;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };
    private PostgresScenarioHost _singleQueryHost = null!;
    private PostgresScenarioHost _splitQueryHost = null!;

    public IncludeSqlShapeTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    public async Task InitializeAsync()
    {
        _singleQueryHost = await PostgresScenarioHost.StartAsync(
            _postgres,
            QuerySplittingBehavior.SingleQuery
        );
        _splitQueryHost = await PostgresScenarioHost.StartAsync(
            _postgres,
            QuerySplittingBehavior.SplitQuery
        );
    }

    public async Task DisposeAsync()
    {
        await _singleQueryHost.DisposeAsync();
        await _splitQueryHost.DisposeAsync();
    }

    [Fact]
    public async Task Include_WithSingleAndNestedInclude_SendsCountPlusOneCommandSingleAndTwoSplitAsync()
    {
        const string query = "?include=author,comments.author&sort=id";

        (HostResult single, HostResult split) = await GetBothAsync(query);

        Assert.Equal(2, single.Commands.Count);
        Assert.Equal(3, split.Commands.Count);
        Assert.Contains(single.Commands, sql => sql.Contains("\"Articles\""));
        Assert.Contains(single.Commands, sql => sql.Contains("\"Comments\""));
        Assert.Contains(split.Commands, sql => sql.Contains("\"Comments\""));
        Assert.Equal(
            ScenarioData.RowCount * ScenarioData.CommentsPerArticle,
            IncludedCount(single.Document, "scenarioComment")
        );
        Assert.Equal(
            ScenarioData.RowCount * ScenarioData.CommentsPerArticle,
            IncludedCount(split.Document, "scenarioComment")
        );
        Assert.Equal(ScenarioData.AuthorCount, IncludedCount(single.Document, "scenarioAuthor"));
        Assert.Equal(ScenarioData.AuthorCount, IncludedCount(split.Document, "scenarioAuthor"));
    }

    [Fact]
    public async Task Include_WithSeveralCollectionIncludes_HasNoCartesianJoinInSplitModeAsync()
    {
        const string query = "?include=comments,tags&sort=id";

        (HostResult single, HostResult split) = await GetBothAsync(query);

        Assert.Equal(2, single.Commands.Count);
        Assert.Equal(4, split.Commands.Count);
        Assert.Contains(single.Commands, sql =>
            sql.Contains("\"Comments\"") && sql.Contains("\"Tags\"")
        );
        AssertNoCartesianJoin(split.Commands);
        Assert.Equal(
            ScenarioData.RowCount * ScenarioData.CommentsPerArticle,
            IncludedCount(single.Document, "scenarioComment")
        );
        Assert.Equal(
            ScenarioData.RowCount * ScenarioData.CommentsPerArticle,
            IncludedCount(split.Document, "scenarioComment")
        );
        Assert.Equal(
            ScenarioData.RowCount * ScenarioData.TagsPerArticle,
            IncludedCount(single.Document, "scenarioTag")
        );
        Assert.Equal(
            ScenarioData.RowCount * ScenarioData.TagsPerArticle,
            IncludedCount(split.Document, "scenarioTag")
        );
    }

    [Fact]
    public async Task Include_WithFilteredInclude_PutsFilterInSqlAsync()
    {
        string query =
            $"?include=comments&filter[comments][text][eq]={Uri.EscapeDataString(FilteredCommentText)}&sort=id";

        (HostResult single, HostResult split) = await GetBothAsync(query);

        Assert.Equal(2, single.Commands.Count);
        Assert.Equal(3, split.Commands.Count);
        Assert.Contains(single.Commands, sql => sql.Contains(FilterPredicate));
        Assert.Contains(split.Commands, sql => sql.Contains(FilterPredicate));
        Assert.Equal(1, IncludedCount(single.Document, "scenarioComment"));
        Assert.Equal(1, IncludedCount(split.Document, "scenarioComment"));
    }

    [Fact]
    public async Task Include_WithFilteredAndUnfilteredIncludes_FiltersOnlyOneCollectionAsync()
    {
        string query =
            $"?include=comments,tags&filter[comments][text][eq]={Uri.EscapeDataString(FilteredCommentText)}&sort=id";

        (HostResult single, HostResult split) = await GetBothAsync(query);

        Assert.Equal(2, single.Commands.Count);
        Assert.Equal(4, split.Commands.Count);
        Assert.Contains(single.Commands, sql => sql.Contains(FilterPredicate));
        AssertNoCartesianJoin(split.Commands);
        Assert.Contains(split.Commands, sql =>
            sql.Contains("\"Comments\"") && sql.Contains(FilterPredicate)
        );
        Assert.Contains(split.Commands, sql =>
            sql.Contains("\"Tags\"") && !sql.Contains(FilterPredicate)
        );
        Assert.Equal(1, IncludedCount(single.Document, "scenarioComment"));
        Assert.Equal(1, IncludedCount(split.Document, "scenarioComment"));
        Assert.Equal(
            ScenarioData.RowCount * ScenarioData.TagsPerArticle,
            IncludedCount(single.Document, "scenarioTag")
        );
        Assert.Equal(
            ScenarioData.RowCount * ScenarioData.TagsPerArticle,
            IncludedCount(split.Document, "scenarioTag")
        );
    }

    [Fact]
    public async Task Include_WithPagination_OrdersByIdTieBreakerAsync()
    {
        const string query = "?include=comments,tags&page[number]=1&page[size]=2&sort=authorId";

        (HostResult single, HostResult split) = await GetBothAsync(query);

        Assert.Equal(2, single.Commands.Count);
        Assert.Equal(4, split.Commands.Count);
        Assert.Contains(single.Commands, sql => sql.Contains(TieBreakerOrderBy));
        Assert.Contains(split.Commands, sql => sql.Contains(TieBreakerOrderBy));
        AssertNoCartesianJoin(split.Commands);

        string[] expectedIds = Enumerable
            .Range(1, ScenarioData.RowCount)
            .OrderBy(id => ((id - 1) % ScenarioData.AuthorCount) + 1)
            .ThenBy(id => id)
            .Take(2)
            .Select(id => id.ToString())
            .ToArray();
        Assert.Equal(expectedIds, single.Document.Data!.Select(resource => resource.Id));
        Assert.Equal(expectedIds, split.Document.Data!.Select(resource => resource.Id));

        int pageSize = expectedIds.Length;
        Assert.Equal(
            pageSize * ScenarioData.CommentsPerArticle,
            IncludedCount(split.Document, "scenarioComment")
        );
        Assert.Equal(
            pageSize * ScenarioData.TagsPerArticle,
            IncludedCount(split.Document, "scenarioTag")
        );
    }

    [Fact]
    public async Task Include_WithFilteredIncludeOnNestedField_PutsFilterInSqlAsync()
    {
        string query =
            "?include=comments&filter[comments][author.name][eq]="
            + Uri.EscapeDataString("Sample Author 1");

        (HostResult single, HostResult split) = await GetBothAsync(query);

        Assert.Equal(2, single.Commands.Count);
        Assert.Equal(3, split.Commands.Count);
        Assert.Contains(single.Commands, sql => sql.Contains("\"Name\" = "));
        Assert.Contains(split.Commands, sql => sql.Contains("\"Name\" = "));
        int expectedComments = Enumerable
            .Range(1, ScenarioData.RowCount)
            .Count(articleId =>
                Enumerable
                    .Range(1, ScenarioData.CommentsPerArticle)
                    .Any(commentNumber =>
                        ((articleId + commentNumber - 2) % ScenarioData.AuthorCount) + 1 == 1
                    )
            );
        Assert.Equal(expectedComments, IncludedCount(single.Document, "scenarioComment"));
        Assert.Equal(expectedComments, IncludedCount(split.Document, "scenarioComment"));
    }

    [Fact]
    public async Task Include_WithSparseFieldsets_SkipsDatabaseProjectionAsync()
    {
        const string query =
            "?include=author&fields[articles]=title&fields[scenarioAuthor]=name&sort=id";

        (HostResult single, HostResult split) = await GetBothAsync(query);

        Assert.Equal(2, single.Commands.Count);
        Assert.Equal(2, split.Commands.Count);
        Assert.Contains(single.Commands, sql => sql.Contains("\"AuthorId\""));
        Assert.Contains(split.Commands, sql => sql.Contains("\"AuthorId\""));

        ResourceObject article = single.Document.Data.First();
        Assert.Equal(["title"], article.Attributes!.Keys);
        ResourceObject author = single.Document.Included!.First(resource =>
            resource.Type == "scenarioAuthor"
        );
        Assert.Equal(["name"], author.Attributes!.Keys);
        Assert.Equal(ScenarioData.AuthorCount, IncludedCount(single.Document, "scenarioAuthor"));
    }

    private async Task<(HostResult Single, HostResult Split)> GetBothAsync(
        string query,
        [CallerMemberName] string scenarioName = ""
    )
    {
        HostResult single = await GetAsync(_singleQueryHost, query, $"{scenarioName}_SingleQuery");
        HostResult split = await GetAsync(_splitQueryHost, query, $"{scenarioName}_SplitQuery");
        return (single, split);
    }

    private async Task<HostResult> GetAsync(
        PostgresScenarioHost host,
        string query,
        string scenarioName
    )
    {
        HttpResponseMessage response = await QueryMetrics.MeasureAsync(
            host,
            () => host.Client.GetAsync($"/api/scenario/articles{query}"),
            scenarioName
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonApiCollectionDocument<ResourceObject>? document = JsonSerializer.Deserialize<
            JsonApiCollectionDocument<ResourceObject>
        >(await response.Content.ReadAsStringAsync(), _jsonOptions);
        Assert.NotNull(document?.Data);
        return new HostResult(document, host.Commands.Commands);
    }

    private static void AssertNoCartesianJoin(IReadOnlyList<string> commands)
    {
        Assert.DoesNotContain(commands, sql =>
            sql.Contains("\"Comments\"") && sql.Contains("\"Tags\"")
        );
    }

    private static int IncludedCount(
        JsonApiCollectionDocument<ResourceObject> document,
        string type
    ) => document.Included!.Count(resource => resource.Type == type);

    private sealed record HostResult(
        JsonApiCollectionDocument<ResourceObject> Document,
        IReadOnlyList<string> Commands
    );
}
