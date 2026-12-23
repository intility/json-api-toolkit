using ContractApi;
using JsonApiToolkit.Client;
using Microsoft.AspNetCore.Mvc.Testing;

namespace JsonApiToolkit.Client.Tests;

public class ContractApiClientTests
{
    private sealed record CreateArticleBody(string Title, bool Published);

    private sealed record PatchArticleBody(int ViewCount);

    [Fact]
    public async Task Client_WorksEndToEndAgainstContractApi()
    {
        await using WebApplicationFactory<global::Program> factory =
            new WebApplicationFactory<global::Program>().WithWebHostBuilder(builder =>
                builder.UseSetting("JSONAPI_STRICT", "true")
            );
        JsonApiClient client = new(factory.CreateClient());

        Article article = await client.GetAsync<Article>(
            1,
            new JsonApiQuery().Include("author", "comments", "comments.author")
        );
        Assert.Equal(1, article.Id);
        Assert.Equal("Article 01", article.Title);
        Assert.Equal("Astrid Berg", article.Author?.Name);
        Assert.Equal(2, article.Comments.Count);
        Assert.Equal("Carmen Diaz", article.Comments[0].Author?.Name);

        JsonApiCollectionResult<Article> page = await client.ListAsync<Article>(
            new JsonApiQuery()
                .Filter("published", "true")
                .Include("author")
                .Sort("-viewCount")
                .Page(1, 5)
        );
        Assert.Equal(5, page.Data.Count);
        Assert.Equal(13, page.Pagination?.TotalResources);
        Assert.Equal(25, page.Data[0].Id);
        Assert.Equal("Astrid Berg", page.Data[0].Author?.Name);

        Article created = await client.PostAsync<Article>(new CreateArticleBody("New one", true));
        Assert.Equal(26, created.Id);
        Assert.Equal("New one", created.Title);

        Article patched = await client.PatchAsync<Article>(created.Id, new PatchArticleBody(5));
        Assert.Equal("New one", patched.Title);
        Assert.Equal(5, patched.ViewCount);

        await client.DeleteAsync<Article>(created.Id);
        JsonApiRequestException notFound = await Assert.ThrowsAsync<JsonApiRequestException>(() =>
            client.GetAsync<Article>(created.Id)
        );
        Assert.Equal(404, notFound.StatusCode);
        Assert.True(notFound.HasCode("RESOURCE_NOT_FOUND"));

        JsonApiRawResponse raw = await client.SendRawAsync(HttpMethod.Get, "articles/999");
        Assert.Equal(404, raw.StatusCode);
        Assert.Equal("RESOURCE_NOT_FOUND", Assert.Single(raw.Errors).Code);
        Assert.Contains("\"errors\"", raw.Body);
    }
}
