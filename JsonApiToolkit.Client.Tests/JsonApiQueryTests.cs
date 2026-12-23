using JsonApiToolkit.Client;

namespace JsonApiToolkit.Client.Tests;

public class JsonApiQueryTests
{
    [Fact]
    public void Build_CombinesAllParametersInDocumentedSyntax()
    {
        string built = new JsonApiQuery()
            .Filter("published", "true")
            .Filter("author.name", "like", "Berg")
            .Sort("-publishedAt", "title")
            .Include("author", "comments.author")
            .Fields("articles", "title", "publishedAt")
            .Page(1, 10)
            .Build();

        Assert.Equal(
            "filter[published]=true"
                + "&filter[author.name][like]=Berg"
                + "&sort=-publishedAt,title"
                + "&include=author,comments.author"
                + "&fields[articles]=title,publishedAt"
                + "&page[number]=1&page[size]=10",
            Uri.UnescapeDataString(built)
        );
        Assert.DoesNotContain("[", built);
    }

    [Fact]
    public void Parse_KeepsUnknownParametersInOrderAndRemovesMatches()
    {
        JsonApiQuery query = JsonApiQuery.Parse(
            "?z=1&filter[companyCode]=ACME&filter%5Btitle%5D=Hi&a=2"
        );

        bool removed = query.RemoveWhere(
            (key, _) => key.Contains("companycode", StringComparison.OrdinalIgnoreCase)
        );

        Assert.True(removed);
        Assert.Equal("z=1&filter[title]=Hi&a=2", Uri.UnescapeDataString(query.Build()));
    }

    [Fact]
    public void Parse_RoundTripsEncodedKeysAndValues()
    {
        JsonApiQuery query = JsonApiQuery.Parse(
            "filter%5Btitle%5D=a%20b%26c%3Dd&sort=-publishedAt"
        );

        Assert.Equal("a b&c=d", query.Parameters[0].Value);
        Assert.Equal("filter%5Btitle%5D=a%20b%26c%3Dd&sort=-publishedAt", query.Build());
    }
}
