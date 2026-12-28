using System.Text.Json;
using JsonApiToolkit.Controllers;
using JsonApiToolkit.Extensions;
using JsonApiToolkit.Models.Documents;
using JsonApiToolkit.Models.Resources;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace JsonApiToolkit.Tests.Integration;

/// <summary>
/// Starts a TestServer host on Postgres with the shared scenario data and the command recorder.
/// </summary>
public sealed class PostgresScenarioHost : IAsyncDisposable
{
    private static readonly JsonSerializerOptions DocumentJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly IHost _host;

    private PostgresScenarioHost(IHost host, HttpClient client, CommandRecorder commands)
    {
        _host = host;
        Client = client;
        Commands = commands;
    }

    public HttpClient Client { get; }

    public CommandRecorder Commands { get; }

    public static async Task<PostgresScenarioHost> StartAsync(
        PostgresFixture postgres,
        QuerySplittingBehavior? querySplitting = null,
        int? rowCount = null
    )
    {
        string connectionString = await postgres.CreateDatabaseAsync();

        IHost host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddDbContext<ScenarioDbContext>(options =>
                        {
                            options.UseNpgsql(connectionString, npgsql =>
                            {
                                if (querySplitting is QuerySplittingBehavior behavior)
                                    npgsql.UseQuerySplittingBehavior(behavior);
                            });
                            options.AddInterceptors(postgres.Commands);
                        });
                        services.AddControllers();
                        services.AddJsonApiToolkit(options =>
                            options.EnableDatabaseProjection = true
                        );
                    })
                    .Configure(app =>
                    {
                        app.UseRouting();
                        app.UseEndpoints(endpoints => endpoints.MapControllers());
                    });
            })
            .Build();

        try
        {
            using IServiceScope scope = host.Services.CreateScope();
            ScenarioDbContext context =
                scope.ServiceProvider.GetRequiredService<ScenarioDbContext>();
            await context.Database.EnsureCreatedAsync();
            await ScenarioData.SeedAsync(context, rowCount);
            await host.StartAsync();
        }
        catch
        {
            host.Dispose();
            throw;
        }

        return new PostgresScenarioHost(host, host.GetTestClient(), postgres.Commands);
    }

    /// <summary>
    /// Deserializes a JSON:API document with one resource from a response and checks that it is not null.
    /// </summary>
    public async Task<JsonApiDocument<ResourceObject>> ReadDocumentAsync(
        HttpResponseMessage response
    )
    {
        JsonApiDocument<ResourceObject>? document = JsonSerializer.Deserialize<
            JsonApiDocument<ResourceObject>
        >(await response.Content.ReadAsStringAsync(), DocumentJsonOptions);
        Assert.NotNull(document);
        return document;
    }

    /// <summary>
    /// Deserializes a JSON:API collection document from a response and checks that it is not null.
    /// </summary>
    public async Task<JsonApiCollectionDocument<ResourceObject>> ReadCollectionDocumentAsync(
        HttpResponseMessage response
    )
    {
        JsonApiCollectionDocument<ResourceObject>? document = JsonSerializer.Deserialize<
            JsonApiCollectionDocument<ResourceObject>
        >(await response.Content.ReadAsStringAsync(), DocumentJsonOptions);
        Assert.NotNull(document);
        return document;
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _host.StopAsync();
        _host.Dispose();
    }
}

/// <summary>
/// Starts one scenario host per test class on the shared Postgres fixture.
/// </summary>
public sealed class PostgresScenarioHostFixture : IAsyncLifetime
{
    private readonly PostgresFixture _postgres;
    private PostgresScenarioHost? _host;

    public PostgresScenarioHostFixture(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    public PostgresScenarioHost Host => _host!;

    public async Task InitializeAsync()
    {
        _host = await PostgresScenarioHost.StartAsync(_postgres);
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
            await _host.DisposeAsync();
    }
}

/// <summary>
/// Starts one single-query and one split-query scenario host per test class on the shared Postgres fixture.
/// </summary>
public sealed class IncludeSqlShapeHostFixture : IAsyncLifetime
{
    private readonly PostgresFixture _postgres;

    public IncludeSqlShapeHostFixture(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    public PostgresScenarioHost SingleQueryHost { get; private set; } = null!;

    public PostgresScenarioHost SplitQueryHost { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        SingleQueryHost = await PostgresScenarioHost.StartAsync(
            _postgres,
            QuerySplittingBehavior.SingleQuery
        );
        SplitQueryHost = await PostgresScenarioHost.StartAsync(
            _postgres,
            QuerySplittingBehavior.SplitQuery
        );
    }

    public async Task DisposeAsync()
    {
        await SingleQueryHost.DisposeAsync();
        await SplitQueryHost.DisposeAsync();
    }
}

[ApiController]
[Route("api/scenario/articles")]
public class ScenarioController : JsonApiController
{
    private readonly ScenarioDbContext _context;

    public ScenarioController(ScenarioDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetArticlesAsync()
    {
        return await JsonApiQueryAsync(_context.Articles, "articles");
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetArticleAsync(int id)
    {
        return await JsonApiOkAsync(
            _context.Articles.Where(article => article.Id == id),
            "articles"
        );
    }

    [HttpGet("filtered-count")]
    public async Task<IActionResult> GetFilteredCountAsync()
    {
        IQueryable<ScenarioArticle> query = ApplyFiltersOnly(_context.Articles);
        int count = await query.CountAsync();
        return Ok(new { count });
    }
}
