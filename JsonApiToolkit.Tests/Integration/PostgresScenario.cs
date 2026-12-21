using Microsoft.EntityFrameworkCore;

namespace JsonApiToolkit.Tests.Integration;

/// <summary>
/// Fixed, fabricated data shared by relational query tests.
/// </summary>
public static class ScenarioData
{
    public const int DefaultRowCount = 5;
    public const int AuthorCount = 3;
    public const int CommentsPerArticle = 3;
    public const int TagsPerArticle = 2;
    public const string RowCountVariable = "JSONAPI_TEST_ROW_COUNT";

    /// <summary>
    /// Article count for the seed data. The JSONAPI_TEST_ROW_COUNT environment variable overrides the default so metrics runs can use a larger data set.
    /// </summary>
    public static int RowCount =>
        ParseRowCount(Environment.GetEnvironmentVariable(RowCountVariable));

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

    public static async Task SeedAsync(ScenarioDbContext context)
    {
        int articleCount = RowCount;
        List<ScenarioAuthor> authors = Enumerable
            .Range(1, AuthorCount)
            .Select(id => new ScenarioAuthor { Id = id, Name = $"Sample Author {id}" })
            .ToList();
        List<ScenarioArticle> articles = new();
        List<ScenarioComment> comments = new();
        List<ScenarioTag> tags = new();
        int commentId = 1;
        int tagId = 1;

        for (int articleId = 1; articleId <= articleCount; articleId++)
        {
            articles.Add(
                new ScenarioArticle
                {
                    Id = articleId,
                    Title = $"Sample Article {articleId}",
                    AuthorId = ((articleId - 1) % AuthorCount) + 1,
                }
            );

            for (int commentNumber = 1; commentNumber <= CommentsPerArticle; commentNumber++)
            {
                comments.Add(
                    new ScenarioComment
                    {
                        Id = commentId++,
                        Text = $"Sample comment {commentNumber} on article {articleId}",
                        ArticleId = articleId,
                        AuthorId = ((articleId + commentNumber - 2) % AuthorCount) + 1,
                    }
                );
            }

            for (int tagNumber = 1; tagNumber <= TagsPerArticle; tagNumber++)
            {
                tags.Add(
                    new ScenarioTag
                    {
                        Id = tagId++,
                        Name = $"Sample tag {tagNumber} on article {articleId}",
                        ArticleId = articleId,
                    }
                );
            }
        }

        context.Authors.AddRange(authors);
        context.Articles.AddRange(articles);
        context.Comments.AddRange(comments);
        context.Tags.AddRange(tags);
        await context.SaveChangesAsync();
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
    }
}
