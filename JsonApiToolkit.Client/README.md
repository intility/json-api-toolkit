# JsonApiToolkit Client

Typed client for JSON:API endpoints built with [JsonApiToolkit](https://intility.github.io/json-api-toolkit/).
It covers query building and parsing, typed resource mapping with include hydration, and JSON:API error parsing.
It uses only `HttpClient` and `System.Text.Json`, with no ASP.NET Core or EF Core dependency.

## Install

```sh
dotnet add package Intility.JsonApiToolkit.Client
```

Pass a caller-owned `HttpClient` with its base address and auth handler.

```csharp
var client = new JsonApiClient(httpClient);

Article article = await client.GetAsync<Article>(1, new JsonApiQuery().Include("author"));
var page = await client.ListAsync<Article>(new JsonApiQuery().Filter("published", "true").Page(1, 20));
```

Mark DTOs with `[JsonApiResource("articles")]`. The client reuses the same attribute and relationship rules as the server.

```csharp
[JsonApiResource("articles")]
public class Article
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public Author? Author { get; set; }
    public List<Comment> Comments { get; set; } = [];
}
```

POST and PATCH bodies are plain camelCase JSON objects. The client sends `Content-Type: application/vnd.api+json`.

## Query parser for relays

`JsonApiQuery.Parse` reads an incoming query string and keeps unknown parameters in order.
Edit what you need and forward the rest.

```csharp
JsonApiQuery query = JsonApiQuery.Parse(Request.QueryString.Value);
query.RemoveWhere((key, _) => key.Contains("companycode", StringComparison.OrdinalIgnoreCase));
query.Add("filter[companyCode]", tenantCompanyCode);
```

`SendRawAsync` returns status, headers, raw body, and parsed errors without throwing, so a relay can forward responses unchanged.

## Links

- **Documentation**: <https://intility.github.io/json-api-toolkit/dotnet-client/>
- **Source**: <https://github.com/intility/json-api-toolkit>
- **Issues**: <https://github.com/intility/json-api-toolkit/issues>
- **License**: MIT
