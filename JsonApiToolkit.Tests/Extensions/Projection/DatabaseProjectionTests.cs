using System.Collections.Concurrent;
using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using JsonApiToolkit.Controllers;
using JsonApiToolkit.Extensions;
using JsonApiToolkit.Extensions.Projection;
using JsonApiToolkit.Mapping;
using JsonApiToolkit.Models.Documents;
using JsonApiToolkit.Models.Resources;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JsonApiToolkit.Tests.Extensions.Projection;

// ---------------------------------------------------------------------------
// Unit tests
// ---------------------------------------------------------------------------

public class DynamicTypeBuilderTests
{
    [Fact]
    public void Build_WithScalarProperties_CreatesTypeWithCorrectPropertyTypes()
    {
        var props = new[]
        {
            ("Id", typeof(int)),
            ("Name", typeof(string)),
            ("Count", typeof(long)),
        };

        Type projType = DynamicTypeBuilder.Build(props);

        Assert.NotNull(projType);
        Assert.NotNull(projType.GetProperty("Id"));
        Assert.Equal(typeof(int), projType.GetProperty("Id")!.PropertyType);
        Assert.Equal(typeof(string), projType.GetProperty("Name")!.PropertyType);
        Assert.Equal(typeof(long), projType.GetProperty("Count")!.PropertyType);
    }

    [Fact]
    public void Build_GeneratedProperties_HavePublicGetterAndSetter()
    {
        Type projType = DynamicTypeBuilder.Build([("Title", typeof(string))]);

        PropertyInfo? prop = projType.GetProperty("Title");
        Assert.NotNull(prop);
        Assert.NotNull(prop!.GetGetMethod());
        Assert.NotNull(prop.GetSetMethod());
    }

    [Fact]
    public void Build_GetterAndSetter_RoundTripValueCorrectly()
    {
        Type projType = DynamicTypeBuilder.Build([("Name", typeof(string))]);

        object instance = Activator.CreateInstance(projType)!;
        projType.GetProperty("Name")!.SetValue(instance, "hello");
        object? value = projType.GetProperty("Name")!.GetValue(instance);

        Assert.Equal("hello", value);
    }

    [Fact]
    public void Build_MultipleCallsWithSameProps_ReturnDistinctTypes()
    {
        var props = new[] { ("Id", typeof(int)), ("Name", typeof(string)) };

        Type t1 = DynamicTypeBuilder.Build(props);
        Type t2 = DynamicTypeBuilder.Build(props);

        // Each call produces a new type (caching is ProjectionTypeCache's job)
        Assert.NotSame(t1, t2);
    }

    [Fact]
    public void Build_WithJsonPropertyName_AppliesAttributeToGeneratedProperty()
    {
        Type projType = DynamicTypeBuilder.Build([("FamilyName", typeof(string), "family.name")]);

        PropertyInfo? prop = projType.GetProperty("FamilyName");
        Assert.NotNull(prop);
        JsonPropertyNameAttribute? attr = prop!.GetCustomAttribute<JsonPropertyNameAttribute>();
        Assert.NotNull(attr);
        Assert.Equal("family.name", attr!.Name);
    }

    [Fact]
    public void Build_WithNullableValueType_CreatesPropertyWithCorrectType()
    {
        Type projType = DynamicTypeBuilder.Build([("PublishedAt", typeof(DateTime?))]);

        PropertyInfo? prop = projType.GetProperty("PublishedAt");
        Assert.Equal(typeof(DateTime?), prop!.PropertyType);
    }
}

public class ProjectionPropertySelectorTests
{
    [Fact]
    public void Determine_AlwaysIncludesIdProperty()
    {
        var selected = ProjectionPropertySelector.Determine(typeof(ProjSelectorArticle), ["title"]);

        Assert.Contains(selected, p => p.Name == "Id");
    }

    [Fact]
    public void Determine_IncludesRequestedAttributeFields()
    {
        var selected = ProjectionPropertySelector.Determine(typeof(ProjSelectorArticle), ["title"]);

        Assert.Contains(selected, p => p.Name == "Title");
    }

    [Fact]
    public void Determine_ExcludesUnrequestedAttributeFields()
    {
        var selected = ProjectionPropertySelector.Determine(typeof(ProjSelectorArticle), ["title"]);

        Assert.DoesNotContain(selected, p => p.Name == "Summary");
    }

    [Fact]
    public void Determine_IncludesRequestedPropertyFromDerivedType()
    {
        var selected = ProjectionPropertySelector.Determine(typeof(ProjSelectorComment), ["cveId"]);

        Assert.Contains(selected, p => p.Name == "CveId");
    }

    [Fact]
    public void Determine_MultipleDerivedTypesWithSamePropertyName_ReturnsBothProperties()
    {
        var selected = ProjectionPropertySelector.Determine(typeof(ProjSelectorComment), ["cveId"]);

        Assert.Equal(2, selected.Count(p => p.Name == "CveId"));
        Assert.Contains(selected, p => p.DeclaringType == typeof(ProjSelectorCveComment));
        Assert.Contains(selected, p => p.DeclaringType == typeof(ProjSelectorAdvisoryComment));
    }
}

public class ProjectionTypeCacheTests
{
    [Fact]
    public void GetOrCreate_SameProperties_ReturnsSameProjectionType()
    {
        var props = typeof(ProjSelectorArticle)
            .GetProperties()
            .Where(p => p.Name is "Id" or "Title")
            .ToList();

        var (type1, _) = ProjectionTypeCache.GetOrCreate(typeof(ProjSelectorArticle), props);
        var (type2, _) = ProjectionTypeCache.GetOrCreate(typeof(ProjSelectorArticle), props);

        Assert.Same(type1, type2);
    }

    [Fact]
    public void GetOrCreate_DifferentPropertySets_ReturnDifferentTypes()
    {
        var propsA = typeof(ProjSelectorArticle)
            .GetProperties()
            .Where(p => p.Name == "Id")
            .ToList();
        var propsB = typeof(ProjSelectorArticle)
            .GetProperties()
            .Where(p => p.Name is "Id" or "Title")
            .ToList();

        var (typeA, _) = ProjectionTypeCache.GetOrCreate(typeof(ProjSelectorArticle), propsA);
        var (typeB, _) = ProjectionTypeCache.GetOrCreate(typeof(ProjSelectorArticle), propsB);

        Assert.NotSame(typeA, typeB);
    }

    [Fact]
    public void GetOrCreate_ReturnsExpressionWithCorrectSourceType()
    {
        var props = typeof(ProjSelectorArticle)
            .GetProperties()
            .Where(p => p.Name is "Id" or "Title")
            .ToList();

        var (_, expr) = ProjectionTypeCache.GetOrCreate(typeof(ProjSelectorArticle), props);

        Assert.Equal(typeof(ProjSelectorArticle), expr.Parameters[0].Type);
    }

    [Fact]
    public void GetOrCreate_PropertiesWithDifferentJsonPropertyName_ReturnDifferentTypes()
    {
        PropertyInfo id = typeof(ProjCacheRoot).GetProperty(nameof(ProjCacheRoot.Id))!;
        PropertyInfo codeA = typeof(ProjCacheA).GetProperty(nameof(ProjCacheA.Code))!;
        PropertyInfo codeB = typeof(ProjCacheB).GetProperty(nameof(ProjCacheB.Code))!;

        var (typeA, _) = ProjectionTypeCache.GetOrCreate(typeof(ProjCacheRoot), [id, codeA]);
        var (typeB, _) = ProjectionTypeCache.GetOrCreate(typeof(ProjCacheRoot), [id, codeB]);

        Assert.NotSame(typeA, typeB);
    }
}

// Shared test entities for unit tests
public class ProjSelectorArticle
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public ProjSelectorAuthor? Author { get; set; }
}

public class ProjSelectorAuthor
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<ProjSelectorArticle> Articles { get; set; } = new();
}

public abstract class ProjSelectorComment
{
    public int Id { get; set; }
    public string Body { get; set; } = string.Empty;
}

public class ProjSelectorCveComment : ProjSelectorComment
{
    public string CveId { get; set; } = string.Empty;
}

public class ProjSelectorAdvisoryComment : ProjSelectorComment
{
    public string CveId { get; set; } = string.Empty;
}

public abstract class ProjCacheRoot
{
    public int Id { get; set; }
}

public class ProjCacheA : ProjCacheRoot
{
    [JsonPropertyName("a")]
    public string Code { get; set; } = string.Empty;
}

public class ProjCacheB : ProjCacheRoot
{
    [JsonPropertyName("b")]
    public string Code { get; set; } = string.Empty;
}

// ---------------------------------------------------------------------------
// Integration tests
// ---------------------------------------------------------------------------

public class DatabaseProjectionIntegrationTests : IDisposable
{
    private readonly IHost _host;
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ConcurrentQueue<string> _logMessages = new();

    public DatabaseProjectionIntegrationTests()
    {
        var databaseName = $"ProjTestDb_{Guid.NewGuid()}";

        _host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .UseTestServer()
                    .ConfigureLogging(logging =>
                        logging.AddProvider(new CapturingLoggerProvider(_logMessages))
                    )
                    .ConfigureServices(services =>
                    {
                        services.AddDbContext<ProjTestDbContext>(options =>
                            options.UseInMemoryDatabase(databaseName)
                        );
                        services.AddControllers();
                        services.AddJsonApiToolkit(options =>
                        {
                            options.EnableDatabaseProjection = true;
                        });
                    })
                    .Configure(app =>
                    {
                        app.UseRouting();
                        app.UseEndpoints(endpoints => endpoints.MapControllers());

                        using var scope = app.ApplicationServices.CreateScope();
                        var db = scope.ServiceProvider.GetRequiredService<ProjTestDbContext>();
                        SeedData(db);
                    });
            })
            .Build();

        _host.Start();
        _client = _host.GetTestClient();
        _jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
    }

    private static void SeedData(ProjTestDbContext db)
    {
        var author = new ProjTestAuthor
        {
            Id = 1,
            Name = "Alice",
            Email = "alice@test.com",
        };
        db.Authors.Add(author);

        db.Articles.AddRange(
            new ProjTestArticle
            {
                Id = 1,
                Title = "First",
                Body = "Body A",
                ViewCount = 10,
                FamilyName = "Einstein",
                Author = author,
            },
            new ProjTestArticle
            {
                Id = 2,
                Title = "Second",
                Body = "Body B",
                ViewCount = 20,
                FamilyName = "Bohr",
                Author = author,
            }
        );

        db.Comments.AddRange(
            new ProjTestCveComment
            {
                Id = 1,
                Body = "Bounds check",
                CveId = "CVE-2026-0001",
                Score = 7,
            },
            new ProjTestPlainComment { Id = 2, Body = "Plain" },
            new ProjTestAdvisoryComment
            {
                Id = 3,
                Body = "Advisory",
                CveId = "CVE-2026-0002",
            }
        );

        db.SaveChanges();
    }

    [Fact]
    public async Task Projection_OnlyRequestedFieldsAppearInAttributes()
    {
        var response = await _client.GetAsync("/api/proj-articles?fields[articles]=title");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var doc = await Deserialize(response);
        var attrs = doc!.Data!.First().Attributes!;

        Assert.True(attrs.ContainsKey("title"));
        Assert.False(attrs.ContainsKey("body"));
        Assert.False(attrs.ContainsKey("viewCount"));
    }

    [Fact]
    public async Task Projection_IdAlwaysPresentRegardlessOfFields()
    {
        var response = await _client.GetAsync("/api/proj-articles?fields[articles]=title");

        var doc = await Deserialize(response);
        Assert.All(doc!.Data!, r => Assert.NotNull(r.Id));
    }

    [Fact]
    public async Task Projection_MultipleRequestedFields_AllPresent()
    {
        var response = await _client.GetAsync(
            "/api/proj-articles?fields[articles]=title,viewCount"
        );

        var doc = await Deserialize(response);
        var attrs = doc!.Data!.First().Attributes!;

        Assert.True(attrs.ContainsKey("title"));
        Assert.True(attrs.ContainsKey("viewCount"));
        Assert.False(attrs.ContainsKey("body"));
    }

    [Fact]
    public async Task Projection_WithInclude_IncludedDataPresent()
    {
        var response = await _client.GetAsync(
            "/api/proj-articles?fields[articles]=title&include=author"
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var doc = await Deserialize(response);
        Assert.NotNull(doc!.Included);
        Assert.NotEmpty(doc.Included!);
    }

    [Fact]
    public async Task Projection_WithPagination_ReturnsCorrectPage()
    {
        var response = await _client.GetAsync(
            "/api/proj-articles?fields[articles]=title&page[number]=1&page[size]=1"
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var doc = await Deserialize(response);
        Assert.Single(doc!.Data!);
    }

    [Fact]
    public async Task Projection_WithFilter_FiltersAppliedCorrectly()
    {
        var response = await _client.GetAsync(
            "/api/proj-articles?fields[articles]=title&filter[title]=First"
        );

        var doc = await Deserialize(response);
        Assert.Single(doc!.Data!);
        Assert.Equal("First", doc.Data!.First().Attributes!["title"].ToString());
    }

    [Fact]
    public async Task Projection_DisabledWhenNoFieldsSpecified_ReturnsAllAttributes()
    {
        // No fields param: projection should not run; all attributes returned
        var response = await _client.GetAsync("/api/proj-articles");

        var doc = await Deserialize(response);
        var attrs = doc!.Data!.First().Attributes!;

        Assert.True(attrs.ContainsKey("title"));
        Assert.True(attrs.ContainsKey("body"));
        Assert.True(attrs.ContainsKey("viewCount"));
    }

    [Fact]
    public async Task Projection_ReturnsCorrectResourceCount()
    {
        var response = await _client.GetAsync("/api/proj-articles?fields[articles]=title");

        var doc = await Deserialize(response);
        Assert.Equal(2, doc!.Data!.Count());
    }

    [Fact]
    public async Task Projection_PreservesJsonPropertyNameAttribute()
    {
        var response = await _client.GetAsync("/api/proj-articles?fields[articles]=family.name");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var doc = await Deserialize(response);
        var attrs = doc!.Data!.First().Attributes!;

        Assert.True(attrs.ContainsKey("family.name"));
        Assert.False(attrs.ContainsKey("familyName"));
        Assert.Equal("Einstein", attrs["family.name"].ToString());
        AssertNoProjectionFallback();
    }

    [Fact]
    public async Task Projection_IncludesDerivedTypeProperty()
    {
        var response = await _client.GetAsync(
            "/api/proj-comments?fields[comments]=body,cveId,score"
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var doc = await Deserialize(response);
        var resources = doc!.Data!.ToDictionary(r => r.Id!);
        var cveAttrs = resources["1"].Attributes!;

        Assert.True(cveAttrs.ContainsKey("body"));
        Assert.True(cveAttrs.ContainsKey("cveId"));
        Assert.Equal("CVE-2026-0001", cveAttrs["cveId"].ToString());
        Assert.Equal("7", cveAttrs["score"].ToString());
        AssertNoProjectionFallback();
    }

    [Fact]
    public async Task Projection_FollowsRuntimeSubtypeForDerivedAttributes()
    {
        var response = await _client.GetAsync(
            "/api/proj-comments?fields[comments]=body,cveId,score"
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var doc = await Deserialize(response);
        var resources = doc!.Data!.ToDictionary(r => r.Id!);

        var plainAttrs = resources["2"].Attributes!;
        Assert.True(plainAttrs.ContainsKey("body"));
        Assert.False(plainAttrs.ContainsKey("cveId"));
        Assert.False(plainAttrs.ContainsKey("score"));

        var advisoryAttrs = resources["3"].Attributes!;
        Assert.True(advisoryAttrs.ContainsKey("body"));
        Assert.Equal("CVE-2026-0002", advisoryAttrs["cveId"].ToString());
        Assert.False(advisoryAttrs.ContainsKey("score"));
        AssertNoProjectionFallback();
    }

    private void AssertNoProjectionFallback()
    {
        Assert.DoesNotContain(_logMessages, message =>
            message.Contains("Database projection failed")
        );
    }

    private async Task<JsonApiCollectionDocument<ResourceObject>?> Deserialize(
        HttpResponseMessage response
    )
    {
        var content = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<JsonApiCollectionDocument<ResourceObject>>(
            content,
            _jsonOptions
        );
    }

    public void Dispose()
    {
        _client.Dispose();
        _host.Dispose();
    }
}

public class DatabaseProjectionCancellationTests
{
    [Fact]
    public async Task JsonApiQueryAsync_WhenRequestCancelledDuringProjection_ThrowsOperationCanceled()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddJsonApiToolkit(options => options.EnableDatabaseProjection = true);
        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        var dbOptions = new DbContextOptionsBuilder<ProjTestDbContext>()
            .UseInMemoryDatabase($"ProjCancelTestDb_{Guid.NewGuid()}")
            .Options;
        using var db = new ProjTestDbContext(dbOptions);
        db.Articles.Add(
            new ProjTestArticle
            {
                Id = 1,
                Title = "First",
                Body = "Body",
            }
        );
        await db.SaveChangesAsync();

        var controller = new CancelProjectionController(db);
        var httpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("api.example.com");
        httpContext.Request.Path = "/api/proj-articles";
        httpContext.Request.QueryString = new QueryString("?fields[articles]=title");
        httpContext.RequestAborted = new CancellationToken(canceled: true);
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.GetAsync());
    }

    private sealed class CancelProjectionController(ProjTestDbContext db) : JsonApiController
    {
        public Task<IActionResult> GetAsync() => JsonApiQueryAsync(db.Articles, "articles");
    }
}

// ---------------------------------------------------------------------------
// Test entities, DbContext, and controller for integration tests
// ---------------------------------------------------------------------------

public class ProjTestArticle
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public int ViewCount { get; set; }

    [JsonPropertyName("family.name")]
    public string? FamilyName { get; set; }

    public int? AuthorId { get; set; }
    public ProjTestAuthor? Author { get; set; }
}

public class ProjTestAuthor
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public List<ProjTestArticle> Articles { get; set; } = new();
}

public abstract class ProjTestComment
{
    public int Id { get; set; }
    public string Body { get; set; } = string.Empty;
}

public class ProjTestCveComment : ProjTestComment
{
    public string CveId { get; set; } = string.Empty;
    public int Score { get; set; }
}

public class ProjTestPlainComment : ProjTestComment { }

public class ProjTestAdvisoryComment : ProjTestComment
{
    public string CveId { get; set; } = string.Empty;
}

public class ProjTestDbContext : DbContext
{
    public DbSet<ProjTestArticle> Articles { get; set; } = null!;
    public DbSet<ProjTestAuthor> Authors { get; set; } = null!;
    public DbSet<ProjTestComment> Comments { get; set; } = null!;

    public ProjTestDbContext(DbContextOptions<ProjTestDbContext> options)
        : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProjTestArticle>().HasOne(a => a.Author).WithMany(au => au.Articles);
        modelBuilder.Entity<ProjTestCveComment>();
        modelBuilder.Entity<ProjTestPlainComment>();
        modelBuilder.Entity<ProjTestAdvisoryComment>();
    }
}

[ApiController]
[Route("api/proj-articles")]
public class ProjTestArticlesController : JsonApiController
{
    private readonly ProjTestDbContext _db;

    public ProjTestArticlesController(ProjTestDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public Task<IActionResult> GetAsync() => JsonApiQueryAsync(_db.Articles, "articles");
}

[ApiController]
[Route("api/proj-comments")]
public class ProjTestCommentsController : JsonApiController
{
    private readonly ProjTestDbContext _db;

    public ProjTestCommentsController(ProjTestDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public Task<IActionResult> GetAsync() => JsonApiQueryAsync(_db.Comments, "comments");
}

internal sealed class CapturingLoggerProvider(ConcurrentQueue<string> messages) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new CapturingLogger(messages);

    public void Dispose() { }

    private sealed class CapturingLogger(ConcurrentQueue<string> messages) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        ) => messages.Enqueue(formatter(state, exception));
    }
}
