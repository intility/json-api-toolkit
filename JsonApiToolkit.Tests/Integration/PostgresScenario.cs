using Microsoft.EntityFrameworkCore;

namespace JsonApiToolkit.Tests.Integration;

/// <summary>
/// Fixed, fabricated data shared by relational query tests.
/// </summary>
public static class ScenarioData
{
    public const int DefaultRowCount = 5;
    public const int MaxAuthorCount = 50;
    public const int CommentsPerArticle = 3;
    public const int TagsPerArticle = 2;
    public const int ReactionsPerComment = 2;
    public const string RowCountVariable = "JSONAPI_TEST_ROW_COUNT";

    /// <summary>
    /// Article count for the seed data. The JSONAPI_TEST_ROW_COUNT environment variable overrides the default so metrics runs can use a larger data set.
    /// </summary>
    public static int RowCount =>
        ParseRowCount(Environment.GetEnvironmentVariable(RowCountVariable));

    /// <summary>
    /// Author count for the seed data, capped for small row counts so all seeded authors are referenced.
    /// </summary>
    public static int AuthorCount => Math.Min(MaxAuthorCount, RowCount);

    public static int ParseRowCount(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return DefaultRowCount;

        if (!int.TryParse(value, out int count) || count < 1)
            throw new InvalidOperationException(
                $"Environment variable {RowCountVariable} must be a positive integer. Value: '{value}'."
            );

        return count;
    }

    public static async Task SeedAsync(ScenarioDbContext context, int? rowCount = null)
    {
        context.Database.SetCommandTimeout(TimeSpan.FromMinutes(2));
        int articleCount = rowCount ?? RowCount;
        int authorCount = Math.Min(MaxAuthorCount, articleCount);
        int commentCount = articleCount * CommentsPerArticle;

        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Authors" ("Id", "Name")
            SELECT g, 'Sample Author ' || g
            FROM generate_series(1, {authorCount}) AS g
            """
        );
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Articles" ("Id", "Title", "AuthorId")
            SELECT g, 'Sample Article ' || g, ((g - 1) % {authorCount}) + 1
            FROM generate_series(1, {articleCount}) AS g
            """
        );
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Comments" ("Id", "Text", "ArticleId", "AuthorId")
            SELECT
                (a - 1) * {CommentsPerArticle} + n,
                'Sample comment ' || n || ' on article ' || a,
                a,
                ((a + n - 2) % {authorCount}) + 1
            FROM generate_series(1, {articleCount}) AS a
            CROSS JOIN generate_series(1, {CommentsPerArticle}) AS n
            """
        );
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Tags" ("Id", "Name", "ArticleId")
            SELECT
                (a - 1) * {TagsPerArticle} + n,
                'Sample tag ' || n || ' on article ' || a,
                a
            FROM generate_series(1, {articleCount}) AS a
            CROSS JOIN generate_series(1, {TagsPerArticle}) AS n
            """
        );
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Reactions" ("Id", "Kind", "CommentId", "AuthorId")
            SELECT
                (c - 1) * {ReactionsPerComment} + n,
                CASE n WHEN 1 THEN 'like' ELSE 'heart' END,
                c,
                ((c + n - 1) % {authorCount}) + 1
            FROM generate_series(1, {commentCount}) AS c
            CROSS JOIN generate_series(1, {ReactionsPerComment}) AS n
            """
        );
    }
}

public class ScenarioArticle
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;

    public int AuthorId { get; set; }
    public ScenarioAuthor? Author { get; set; }

    public List<ScenarioComment> Comments { get; set; } = new();
    public List<ScenarioTag> Tags { get; set; } = new();
}

public class ScenarioAuthor
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class ScenarioComment
{
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;

    public int ArticleId { get; set; }
    public ScenarioArticle? Article { get; set; }

    public int AuthorId { get; set; }
    public ScenarioAuthor? Author { get; set; }

    public List<ScenarioReaction> Reactions { get; set; } = new();
}

public class ScenarioReaction
{
    public int Id { get; set; }
    public string Kind { get; set; } = string.Empty;

    public int CommentId { get; set; }
    public ScenarioComment? Comment { get; set; }

    public int AuthorId { get; set; }
    public ScenarioAuthor? Author { get; set; }
}

public class ScenarioTag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public int ArticleId { get; set; }
    public ScenarioArticle? Article { get; set; }
}

public class ScenarioDbContext : DbContext
{
    public ScenarioDbContext(DbContextOptions<ScenarioDbContext> options)
        : base(options) { }

    public DbSet<ScenarioArticle> Articles => Set<ScenarioArticle>();
    public DbSet<ScenarioAuthor> Authors => Set<ScenarioAuthor>();
    public DbSet<ScenarioComment> Comments => Set<ScenarioComment>();
    public DbSet<ScenarioTag> Tags => Set<ScenarioTag>();
    public DbSet<ScenarioReaction> Reactions => Set<ScenarioReaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<ScenarioArticle>()
            .HasOne(a => a.Author)
            .WithMany()
            .HasForeignKey(a => a.AuthorId);

        modelBuilder
            .Entity<ScenarioArticle>()
            .HasMany(a => a.Comments)
            .WithOne(c => c.Article)
            .HasForeignKey(c => c.ArticleId);

        modelBuilder
            .Entity<ScenarioArticle>()
            .HasMany(a => a.Tags)
            .WithOne(t => t.Article)
            .HasForeignKey(t => t.ArticleId);

        modelBuilder
            .Entity<ScenarioComment>()
            .HasOne(c => c.Author)
            .WithMany()
            .HasForeignKey(c => c.AuthorId);

        modelBuilder
            .Entity<ScenarioComment>()
            .HasMany(c => c.Reactions)
            .WithOne(r => r.Comment)
            .HasForeignKey(r => r.CommentId);

        modelBuilder
            .Entity<ScenarioReaction>()
            .HasOne(r => r.Author)
            .WithMany()
            .HasForeignKey(r => r.AuthorId);
    }
}
