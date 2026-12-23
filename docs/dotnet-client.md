# .NET client

`Intility.JsonApiToolkit.Client` calls JSON:API endpoints built with JsonApiToolkit from another .NET backend.
It has four parts. They cover a query builder and parser, a typed client with include hydration, error parsing, and a raw call for relays.
It uses only `HttpClient` and `System.Text.Json`, with no ASP.NET Core or EF Core dependency.

## Installation

```bash
dotnet add package Intility.JsonApiToolkit.Client
```

The client takes a caller-owned `HttpClient`.
Set the base address, auth handler, and timeout on the HTTP client, for example through `IHttpClientFactory`.

```csharp
builder.Services
    .AddHttpClient("VaspService", client => client.BaseAddress = new Uri("https://vasp.example.com"))
    .AddHttpMessageHandler<AzureAdAuthHandler>();

builder.Services.AddTransient<JsonApiClient>(sp =>
    new JsonApiClient(sp.GetRequiredService<IHttpClientFactory>().CreateClient("VaspService"))
);
```

## Typed client

Mark DTOs with `[JsonApiResource]`, the same attribute the server uses.
The client reads the wire type from the attribute and reuses the server's attribute and relationship rules.

```csharp
[JsonApiResource("articles")]
public class Article
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public Author? Author { get; set; }
    public List<Comment> Comments { get; set; } = [];
}

var client = new JsonApiClient(httpClient);

Article article = await client.GetAsync<Article>(1, new JsonApiQuery().Include("author"));
var page = await client.ListAsync<Article>(new JsonApiQuery().Filter("published", "true").Page(1, 20));

Article created = await client.PostAsync<Article>(new { title = "Hello", published = true });
await client.PatchAsync<Article>(created.Id, new { viewCount = 5 });
await client.DeleteAsync<Article>(created.Id);
```

Reads map attributes to DTO properties and fill included relationships from `included`.
The wire id is assigned to an `Id` property, a `{Type}Id` property, or another property ending in `Id`.
Values the wire omits stay at their DTO defaults.
A relationship that has no matching resource in `included` stays at its default.

The path defaults to the `[JsonApiResource]` type name.
Pass a path argument to call another route, for example `client.ListAsync<Article>(path: "v2/articles")`.

POST and PATCH bodies are plain camelCase JSON objects, not JSON:API envelopes.
The client sends `Content-Type: application/vnd.api+json`, which the server requires.

`ListAsync` returns `Data` plus `Pagination` from `meta.pagination`, the raw `Meta` object, and `Links`.

## Query builder and parser

`JsonApiQuery` builds parameters with the same syntax as the TypeScript client.

```csharp
string query = new JsonApiQuery()
    .Filter("published", "true")
    .Filter("author.name", "like", "Berg")
    .Sort("-publishedAt")
    .Include("author", "comments.author")
    .Fields("articles", "title", "publishedAt")
    .Page(1, 10)
    .Build();
```

The result is `filter[published]=true&filter[author.name][like]=Berg&sort=-publishedAt&include=author,comments.author&fields[articles]=title,publishedAt&page[number]=1&page[size]=10`, percent-encoded.

- `Filter(field, value)` is equality. `Filter(field, op, value)` takes `eq`, `ne`, `gt`, `ge`, `lt`, `le`, `like`, `in`, `nin`.
- `FilterNull` and `FilterNotNull` add `isnull` and `isnotnull` checks.
- Repeated `Filter`, `Sort`, `Include`, and `Fields` calls append.
- `Page(number, size)` sets both page parameters.

`JsonApiQuery.Parse` reads an incoming query string into ordered decoded key and value pairs.
Unknown parameters are kept, so a relay can edit what it needs and forward the rest unchanged.

```csharp
JsonApiQuery query = JsonApiQuery.Parse(Request.QueryString.Value);
query.RemoveWhere((key, _) => key.Contains("companycode", StringComparison.OrdinalIgnoreCase));
query.Add("filter[companyCode]", tenantCompanyCode);
```

`Build()` encodes keys and values with `Uri.EscapeDataString` and omits the leading question mark.

## Error handling

A typed call throws `JsonApiRequestException` on a non-2xx response.
It carries `StatusCode`, the parsed `Errors`, and the raw `Body`.

```csharp
try
{
    Article article = await client.GetAsync<Article>(999);
}
catch (JsonApiRequestException ex) when (ex.HasCode("RESOURCE_NOT_FOUND"))
{
    // handle not found
}
```

`Message` is the first error's `detail`, then `title`.

## Raw calls for relays

`SendRawAsync` sends a request and returns the status, headers, raw body, and parsed errors without throwing.

```csharp
JsonApiRawResponse response = await client.SendRawAsync(
    HttpMethod.Get,
    "articles",
    JsonApiQuery.Parse(Request.QueryString.Value)
);

return StatusCode(response.StatusCode, response.Body);
```

Use this when a backend forwards JSON:API responses unchanged.
The caller keeps full control of the body, status, and headers.

## Caching and retries

The client does not cache or retry.
Use a `DelegatingHandler` for retries, and cache in the caller where company or tenant keys apply.
