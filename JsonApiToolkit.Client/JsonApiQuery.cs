using System.Globalization;

namespace JsonApiToolkit.Client;

/// <summary>
/// JSON:API query parameters as an ordered list of decoded key and value pairs.
/// Builds parameters with fluent helpers, or parses an incoming query string and
/// edits it without dropping unknown parameters.
/// </summary>
public sealed class JsonApiQuery
{
    private readonly List<KeyValuePair<string, string>> _parameters = [];

    /// <summary>
    /// Creates an empty query.
    /// </summary>
    public JsonApiQuery() { }

    /// <summary>
    /// The decoded parameters in order.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> Parameters => _parameters;

    /// <summary>
    /// Parses a query string with or without a leading question mark.
    /// </summary>
    public static JsonApiQuery Parse(string? queryString)
    {
        JsonApiQuery query = new();
        if (string.IsNullOrEmpty(queryString))
            return query;

        ReadOnlySpan<char> trimmed = queryString.AsSpan().TrimStart('?');
        if (trimmed.IsEmpty)
            return query;

        foreach (Range range in trimmed.Split('&'))
        {
            ReadOnlySpan<char> part = trimmed[range];
            if (part.IsEmpty)
                continue;

            int separator = part.IndexOf('=');
            string rawKey = separator < 0 ? part.ToString() : part[..separator].ToString();
            string rawValue = separator < 0 ? "" : part[(separator + 1)..].ToString();
            query._parameters.Add(new(Decode(rawKey), Decode(rawValue)));
        }

        return query;
    }

    /// <summary>
    /// Adds an equality filter: <c>filter[field]=value</c>.
    /// </summary>
    public JsonApiQuery Filter(string field, string value) => Add($"filter[{field}]", value);

    /// <summary>
    /// Adds a filter with an operator: <c>filter[field][op]=value</c>.
    /// </summary>
    public JsonApiQuery Filter(string field, string op, string value) =>
        Add($"filter[{field}][{op}]", value);

    /// <summary>
    /// Adds <c>filter[field][isnull]=true</c>.
    /// </summary>
    public JsonApiQuery FilterNull(string field) => Filter(field, "isnull", "true");

    /// <summary>
    /// Adds <c>filter[field][isnotnull]=true</c>.
    /// </summary>
    public JsonApiQuery FilterNotNull(string field) => Filter(field, "isnotnull", "true");

    /// <summary>
    /// Appends sort fields to <c>sort</c>. Prefix a field with <c>-</c> for descending.
    /// </summary>
    public JsonApiQuery Sort(params string[] fields) => AppendJoined("sort", fields);

    /// <summary>
    /// Appends include paths to <c>include</c>.
    /// </summary>
    public JsonApiQuery Include(params string[] include) => AppendJoined("include", include);

    /// <summary>
    /// Appends sparse fields for a resource type to <c>fields[type]</c>.
    /// </summary>
    public JsonApiQuery Fields(string resourceType, params string[] fields) =>
        AppendJoined($"fields[{resourceType}]", fields);

    /// <summary>
    /// Sets <c>page[number]</c> and <c>page[size]</c>.
    /// </summary>
    public JsonApiQuery Page(int number, int size)
    {
        Set("page[number]", number.ToString(CultureInfo.InvariantCulture));
        return Set("page[size]", size.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Adds a parameter as is.
    /// </summary>
    public JsonApiQuery Add(string key, string value)
    {
        _parameters.Add(new(key, value));
        return this;
    }

    /// <summary>
    /// Replaces the first parameter with this key, or adds it when missing.
    /// </summary>
    public JsonApiQuery Set(string key, string value)
    {
        int index = _parameters.FindIndex(p => p.Key == key);
        if (index < 0)
            return Add(key, value);

        _parameters[index] = new(key, value);
        return this;
    }

    /// <summary>
    /// Removes every parameter that matches the predicate. Returns true when one was removed.
    /// </summary>
    public bool RemoveWhere(Func<string, string, bool> predicate) =>
        _parameters.RemoveAll(p => predicate(p.Key, p.Value)) > 0;

    /// <summary>
    /// Percent-encodes the parameters into a query string without a leading question mark.
    /// </summary>
    public string Build() =>
        string.Join(
            "&",
            _parameters.Select(p =>
                $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}"
            )
        );

    /// <inheritdoc />
    public override string ToString() => Build();

    private JsonApiQuery AppendJoined(string key, string[] values)
    {
        if (values.Length == 0)
            return this;

        string joined = string.Join(',', values);
        int index = _parameters.FindIndex(p => p.Key == key);
        if (index < 0)
            return Add(key, joined);

        _parameters[index] = new(key, $"{_parameters[index].Value},{joined}");
        return this;
    }

    private static string Decode(string value) => Uri.UnescapeDataString(value.Replace('+', ' '));
}
