using System.Net;
using System.Text;
using JsonApiToolkit.Attributes;
using JsonApiToolkit.Client;
using JsonApiToolkit.Models.Errors;
using JsonApiToolkit.Models.Metadata;

namespace JsonApiToolkit.Client.Tests;

[JsonApiResource("articles")]
public class ArticleDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Body { get; set; }
    public List<string> Tags { get; set; } = [];
    public AuthorDto? Author { get; set; }
    public List<CommentDto> Comments { get; set; } = [];
}

[JsonApiResource("authors")]
public class AuthorDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

[JsonApiResource("comments")]
public class CommentDto
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
    public AuthorDto? Author { get; set; }
}

[JsonApiResource("articles")]
public class ArticleCollectionsDto
{
    public int Id { get; set; }
    public IReadOnlyList<CommentDto> Comments { get; set; } = [];
    public ISet<AuthorDto> Authors { get; set; } = new HashSet<AuthorDto>();
}

public class JsonApiClientTests
{
    private const string VendorJson = "application/vnd.api+json";

    [Fact]
    public async Task GetAsync_MapsAttributesIdAndIncludedRelationships()
    {
        StubHandler handler = new(
            (request, _) =>
            {
                Assert.Equal(HttpMethod.Get, request.Method);
                Assert.Equal("/articles/1", request.RequestUri!.AbsolutePath);
                Assert.Equal(
                    "?include=author,comments.author",
                    Uri.UnescapeDataString(request.RequestUri.Query)
                );
                return JsonResponse(
                    """
                    {
                      "data": {
                        "type": "articles",
                        "id": "1",
                        "attributes": { "title": "Hello", "tags": ["tech", "news"] },
                        "relationships": {
                          "author": { "data": { "type": "authors", "id": "7" } },
                          "comments": { "data": [ { "type": "comments", "id": "10" } ] }
                        }
                      },
                      "included": [
                        { "type": "authors", "id": "7", "attributes": { "name": "Astrid Berg" } },
                        {
                          "type": "comments",
                          "id": "10",
                          "attributes": { "text": "Nice" },
                          "relationships": {
                            "author": { "data": { "type": "authors", "id": "8" } }
                          }
                        },
                        { "type": "authors", "id": "8", "attributes": { "name": "Bjarne Moen" } }
                      ]
                    }
                    """
                );
            }
        );
        JsonApiClient client = CreateClient(handler);

        ArticleDto article = await client.GetAsync<ArticleDto>(
            1,
            new JsonApiQuery().Include("author", "comments.author")
        );

        Assert.Equal(1, article.Id);
        Assert.Equal("Hello", article.Title);
        Assert.Null(article.Body);
        Assert.Equal(["tech", "news"], article.Tags);
        Assert.Equal("Astrid Berg", article.Author?.Name);
        CommentDto comment = Assert.Single(article.Comments);
        Assert.Equal(10, comment.Id);
        Assert.Equal("Nice", comment.Text);
        Assert.Equal("Bjarne Moen", comment.Author?.Name);
    }

    [Fact]
    public async Task GetAsync_LeavesOmittedValuesAtDtoDefaults()
    {
        StubHandler handler = new(
            (_, _) =>
                JsonResponse(
                    """
                    {
                      "data": {
                        "type": "articles",
                        "id": "2",
                        "attributes": { "title": "Minimal" }
                      }
                    }
                    """
                )
        );
        JsonApiClient client = CreateClient(handler);

        ArticleDto article = await client.GetAsync<ArticleDto>(2);

        Assert.Equal(2, article.Id);
        Assert.Equal("Minimal", article.Title);
        Assert.Null(article.Body);
        Assert.Empty(article.Comments);
        Assert.Null(article.Author);
    }

    [Fact]
    public async Task ListAsync_ReturnsMappedDataPaginationAndLinks()
    {
        StubHandler handler = new(
            (request, _) =>
            {
                Assert.Equal("/articles", request.RequestUri!.AbsolutePath);
                Assert.Equal(
                    "?page[number]=2&page[size]=10",
                    Uri.UnescapeDataString(request.RequestUri.Query)
                );
                return JsonResponse(
                    """
                    {
                      "data": [
                        { "type": "articles", "id": "21", "attributes": { "title": "Article 21" } },
                        { "type": "articles", "id": "22", "attributes": { "title": "Article 22" } }
                      ],
                      "meta": {
                        "pagination": {
                          "totalResources": 25,
                          "totalPages": 3,
                          "currentPage": 2,
                          "pageSize": 10
                        }
                      },
                      "links": { "self": "http://api.test/articles?page[number]=2&page[size]=10" }
                    }
                    """
                );
            }
        );
        JsonApiClient client = CreateClient(handler);

        JsonApiCollectionResult<ArticleDto> result = await client.ListAsync<ArticleDto>(
            new JsonApiQuery().Page(2, 10)
        );

        Assert.Equal([21, 22], result.Data.Select(a => a.Id));
        Assert.Equal(25, result.Pagination?.TotalResources);
        Assert.Equal(3, result.Pagination?.TotalPages);
        Assert.Equal(2, result.Pagination?.CurrentPage);
        Assert.Equal(10, result.Pagination?.PageSize);
        Assert.Equal("http://api.test/articles?page[number]=2&page[size]=10", result.Links?.Self);
    }

    [Fact]
    public async Task PostAsync_SendsPlainCamelCaseBodyWithVendorContentType()
    {
        StubHandler handler = new(
            (request, body) =>
            {
                Assert.Equal(HttpMethod.Post, request.Method);
                Assert.Equal("/articles", request.RequestUri!.AbsolutePath);
                Assert.Equal(VendorJson, request.Content!.Headers.ContentType!.MediaType);
                Assert.Equal("""{"title":"New","published":true}""", body);
                return JsonResponse(
                    """
                    {
                      "data": {
                        "type": "articles",
                        "id": "26",
                        "attributes": { "title": "New", "published": true }
                      }
                    }
                    """,
                    HttpStatusCode.Created
                );
            }
        );
        JsonApiClient client = CreateClient(handler);

        ArticleDto created = await client.PostAsync<ArticleDto>(new CreateArticleBody("New", true));

        Assert.Equal(26, created.Id);
        Assert.Equal("New", created.Title);
    }

    [Fact]
    public async Task PatchAndDeleteAsync_UseResourcePathAndNoBodyOnDelete()
    {
        StubHandler handler = new(
            (request, body) =>
            {
                Assert.Equal("/articles/26", request.RequestUri!.AbsolutePath);
                if (request.Method == HttpMethod.Patch)
                {
                    Assert.Equal(VendorJson, request.Content!.Headers.ContentType!.MediaType);
                    Assert.Equal("""{"viewCount":5}""", body);
                    return JsonResponse(
                        """
                        {
                          "data": {
                            "type": "articles",
                            "id": "26",
                            "attributes": { "title": "New" }
                          }
                        }
                        """
                    );
                }

                Assert.Equal(HttpMethod.Delete, request.Method);
                Assert.Null(request.Content);
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }
        );
        JsonApiClient client = CreateClient(handler);

        ArticleDto patched = await client.PatchAsync<ArticleDto>(26, new PatchArticleBody(5));
        await client.DeleteAsync<ArticleDto>(26);

        Assert.Equal(26, patched.Id);
        Assert.Equal("New", patched.Title);
    }

    [Fact]
    public async Task ErrorResponse_ThrowsWithStatusErrorsAndBody()
    {
        const string body = """
            {
              "errors": [
                {
                  "status": "403",
                  "code": "INCLUDE_NOT_ALLOWED",
                  "title": "Forbidden",
                  "detail": "Include 'bogus' is not allowed.",
                  "source": { "parameter": "include" },
                  "meta": { "allowedIncludes": ["author"] }
                }
              ]
            }
            """;
        StubHandler handler = new((_, _) => JsonResponse(body, HttpStatusCode.Forbidden));
        JsonApiClient client = CreateClient(handler);

        JsonApiRequestException exception = await Assert.ThrowsAsync<JsonApiRequestException>(() =>
            client.GetAsync<ArticleDto>(1)
        );

        Assert.Equal(403, exception.StatusCode);
        JsonApiError error = Assert.Single(exception.Errors);
        Assert.Equal("INCLUDE_NOT_ALLOWED", error.Code);
        Assert.Equal("Forbidden", error.Title);
        Assert.Equal("Include 'bogus' is not allowed.", error.Detail);
        Assert.Equal("include", error.Source?.Parameter);
        Assert.NotNull(error.Meta);
        Assert.True(error.Meta!.ContainsKey("allowedIncludes"));
        Assert.Equal(body, exception.Body);
        Assert.Equal("Include 'bogus' is not allowed.", exception.Message);
        Assert.True(exception.HasCode("INCLUDE_NOT_ALLOWED"));
        Assert.False(exception.HasCode("OTHER_CODE"));
    }

    [Fact]
    public async Task SendRawAsync_ReturnsStatusBodyAndErrorsWithoutThrowing()
    {
        const string body = """
            {
              "errors": [
                {
                  "status": "404",
                  "code": "RESOURCE_NOT_FOUND",
                  "title": "Not Found",
                  "detail": "Resource not found"
                }
              ]
            }
            """;
        StubHandler handler = new(
            (request, _) =>
            {
                Assert.Equal(HttpMethod.Get, request.Method);
                Assert.Equal("/articles/999", request.RequestUri!.AbsolutePath);
                return JsonResponse(body, HttpStatusCode.NotFound);
            }
        );
        JsonApiClient client = CreateClient(handler);

        JsonApiRawResponse response = await client.SendRawAsync(HttpMethod.Get, "articles/999");

        Assert.Equal(404, response.StatusCode);
        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal(body, response.Body);
        Assert.StartsWith(
            "application/vnd.api+json",
            Assert.Single(response.Headers["Content-Type"])
        );
        Assert.Equal("RESOURCE_NOT_FOUND", Assert.Single(response.Errors).Code);
    }

    [Fact]
    public async Task GetAsync_LeavesRelationshipDefaultWhenIncludedResourceIsMissing()
    {
        StubHandler handler = new(
            (_, _) =>
                JsonResponse(
                    """
                    {
                      "data": {
                        "type": "articles",
                        "id": "1",
                        "attributes": { "title": "No includes" },
                        "relationships": {
                          "author": { "data": { "type": "authors", "id": "7" } },
                          "comments": { "data": [ { "type": "comments", "id": "10" } ] }
                        }
                      }
                    }
                    """
                )
        );
        JsonApiClient client = CreateClient(handler);

        ArticleDto article = await client.GetAsync<ArticleDto>(1);

        Assert.Null(article.Author);
        Assert.Empty(article.Comments);
    }

    [Fact]
    public async Task GetAsync_HydratesReadOnlyListAndSetCollections()
    {
        StubHandler handler = new(
            (_, _) =>
                JsonResponse(
                    """
                    {
                      "data": {
                        "type": "articles",
                        "id": "1",
                        "relationships": {
                          "comments": { "data": [ { "type": "comments", "id": "10" } ] },
                          "authors": { "data": [ { "type": "authors", "id": "7" } ] }
                        }
                      },
                      "included": [
                        { "type": "comments", "id": "10", "attributes": { "text": "Nice" } },
                        { "type": "authors", "id": "7", "attributes": { "name": "Astrid Berg" } }
                      ]
                    }
                    """
                )
        );
        JsonApiClient client = CreateClient(handler);

        ArticleCollectionsDto article = await client.GetAsync<ArticleCollectionsDto>(1);

        Assert.Equal("Nice", Assert.Single(article.Comments).Text);
        Assert.Equal("Astrid Berg", Assert.Single(article.Authors).Name);
    }

    [Fact]
    public async Task TypedCalls_RejectNullId()
    {
        StubHandler handler = new((_, _) => throw new InvalidOperationException("No request"));
        JsonApiClient client = CreateClient(handler);

        await Assert.ThrowsAsync<ArgumentNullException>(() => client.GetAsync<ArticleDto>(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            client.PatchAsync<ArticleDto>(null!, new PatchArticleBody(5))
        );
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            client.DeleteAsync<ArticleDto>(null!)
        );
    }

    [Fact]
    public async Task PathRejectsAbsoluteUrlsAndParentSegments()
    {
        StubHandler handler = new((_, _) => throw new InvalidOperationException("No request"));
        JsonApiClient client = CreateClient(handler);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            client.SendRawAsync(HttpMethod.Get, "https://attacker.example/x")
        );
        await Assert.ThrowsAsync<ArgumentException>(() =>
            client.SendRawAsync(HttpMethod.Get, "articles/../admin")
        );
        await Assert.ThrowsAsync<ArgumentException>(() =>
            client.SendRawAsync(HttpMethod.Get, "articles/%2e%2e/admin")
        );
    }

    [Fact]
    public async Task NonJsonErrorBody_LeavesErrorsEmptyAndFallsBackToStatusMessage()
    {
        StubHandler handler = new(
            (_, _) =>
                new HttpResponseMessage(HttpStatusCode.InternalServerError)
                {
                    Content = new StringContent("oops", Encoding.UTF8, "text/plain"),
                }
        );
        JsonApiClient client = CreateClient(handler);

        JsonApiRawResponse raw = await client.SendRawAsync(HttpMethod.Get, "articles");
        Assert.Equal(500, raw.StatusCode);
        Assert.Empty(raw.Errors);
        Assert.Equal("oops", raw.Body);

        JsonApiRequestException exception = await Assert.ThrowsAsync<JsonApiRequestException>(() =>
            client.GetAsync<ArticleDto>(1)
        );
        Assert.Equal(500, exception.StatusCode);
        Assert.Empty(exception.Errors);
        Assert.Equal("Request failed with status 500.", exception.Message);
    }

    private static JsonApiClient CreateClient(HttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("http://api.test") });

    private static HttpResponseMessage JsonResponse(
        string json,
        HttpStatusCode status = HttpStatusCode.OK
    ) =>
        new(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/vnd.api+json"),
        };

    private sealed record CreateArticleBody(string Title, bool Published);

    private sealed record PatchArticleBody(int ViewCount);

    private sealed class StubHandler(Func<HttpRequestMessage, string, HttpResponseMessage> respond)
        : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            string body = request.Content is null
                ? ""
                : await request.Content.ReadAsStringAsync(cancellationToken);
            return respond(request, body);
        }
    }
}
