using JsonApiToolkit.Controllers;
using JsonApiToolkit.Extensions;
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
        QuerySplittingBehavior? querySplitting = null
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
                        services.AddJsonApiToolkit();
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
            await ScenarioData.SeedAsync(context);
            await host.StartAsync();
        }
        catch
        {
            host.Dispose();
            throw;
        }

        return new PostgresScenarioHost(host, host.GetTestClient(), postgres.Commands);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _host.StopAsync();
        _host.Dispose();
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
}
