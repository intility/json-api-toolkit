using System.Collections;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using JsonApiToolkit.Attributes;
using JsonApiToolkit.Extensions;
using JsonApiToolkit.Extensions.Querying;
using JsonApiToolkit.Mapping;
using JsonApiToolkit.Models.Errors;
using JsonApiToolkit.Models.Metadata;

namespace JsonApiToolkit.Client;

/// <summary>
/// Result of a collection read: mapped resources plus document metadata and links.
/// </summary>
/// <typeparam name="T">Mapped resource type.</typeparam>
public sealed class JsonApiCollectionResult<T>
{
    /// <summary>
    /// The mapped resources from <c>data</c>.
    /// </summary>
    public required IReadOnlyList<T> Data { get; init; }

    /// <summary>
    /// Pagination metadata from <c>meta.pagination</c>, when present.
    /// </summary>
    public PaginationMeta? Pagination { get; init; }

    /// <summary>
    /// The raw <c>meta</c> object, when present.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? Meta { get; init; }

    /// <summary>
    /// The document <c>links</c>, when present.
    /// </summary>
    public Links? Links { get; init; }
}

/// <summary>
/// Result of a raw request. The client does not throw on a non-2xx response.
/// </summary>
public sealed class JsonApiRawResponse
{
    /// <summary>
    /// The HTTP status code.
    /// </summary>
    public required int StatusCode { get; init; }

    /// <summary>
    /// True when the status code is 200 to 299.
    /// </summary>
    public required bool IsSuccessStatusCode { get; init; }

    /// <summary>
    /// The response body as received.
    /// </summary>
    public required string Body { get; init; }

    /// <summary>
    /// The response headers, including content headers such as <c>Content-Type</c>.
    /// </summary>
    public required IReadOnlyDictionary<string, string[]> Headers { get; init; }

    /// <summary>
    /// Errors parsed from an error document. Empty when the body is not an error document.
    /// </summary>
    public required IReadOnlyList<JsonApiError> Errors { get; init; }
}

/// <summary>
/// Thrown by typed calls when the response status is not 2xx.
/// </summary>
public sealed class JsonApiRequestException : Exception
{
    /// <summary>
    /// Initializes an exception with the response status, errors, and raw body.
    /// </summary>
    public JsonApiRequestException(
        int statusCode,
        string message,
        IReadOnlyList<JsonApiError> errors,
        string body
    )
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors;
        Body = body;
    }

    /// <summary>
    /// The HTTP status code of the response.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    /// Errors parsed from the response error document.
    /// </summary>
    public IReadOnlyList<JsonApiError> Errors { get; }

    /// <summary>
    /// The response body as received.
    /// </summary>
    public string Body { get; }

    /// <summary>
    /// True when any error in the document has the given code.
    /// </summary>
    public bool HasCode(string code) =>
        Errors.Any(error => string.Equals(error.Code, code, StringComparison.Ordinal));
}

/// <summary>
/// Typed client for a JSON:API endpoint. Takes a caller-configured <see cref="HttpClient"/>.
/// </summary>
public sealed class JsonApiClient
{
    private const string MediaType = "application/vnd.api+json";
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;

    /// <summary>
    /// Creates a client over the given HTTP client. Set the base address on the HTTP client.
    /// </summary>
    public JsonApiClient(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    /// <summary>
    /// Reads one resource by id. The path defaults to the <c>[JsonApiResource]</c> type name.
    /// </summary>
    public async Task<T> GetAsync<T>(
        object id,
        JsonApiQuery? query = null,
        string? path = null,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(id);
        using HttpRequestMessage request = new(
            HttpMethod.Get,
            BuildUrl(ResolvePath<T>(path), id, query)
        );
        string body = await SendTypedAsync(request, cancellationToken).ConfigureAwait(false);
        return ReadSingle<T>(body);
    }

    /// <summary>
    /// Reads a collection. The path defaults to the <c>[JsonApiResource]</c> type name.
    /// </summary>
    public async Task<JsonApiCollectionResult<T>> ListAsync<T>(
        JsonApiQuery? query = null,
        string? path = null,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        using HttpRequestMessage request = new(
            HttpMethod.Get,
            BuildUrl(ResolvePath<T>(path), null, query)
        );
        string body = await SendTypedAsync(request, cancellationToken).ConfigureAwait(false);
        return ReadCollection<T>(body);
    }

    /// <summary>
    /// Creates a resource. The body is serialized as a plain camelCase JSON object.
    /// </summary>
    public async Task<T> PostAsync<T>(
        object body,
        JsonApiQuery? query = null,
        string? path = null,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        using HttpRequestMessage request = new(
            HttpMethod.Post,
            BuildUrl(ResolvePath<T>(path), null, query)
        )
        {
            Content = CreateJsonContent(body),
        };
        string response = await SendTypedAsync(request, cancellationToken).ConfigureAwait(false);
        return ReadSingle<T>(response);
    }

    /// <summary>
    /// Updates a resource with a plain camelCase JSON object.
    /// </summary>
    public async Task<T> PatchAsync<T>(
        object id,
        object body,
        JsonApiQuery? query = null,
        string? path = null,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(id);
        using HttpRequestMessage request = new(
            HttpMethod.Patch,
            BuildUrl(ResolvePath<T>(path), id, query)
        )
        {
            Content = CreateJsonContent(body),
        };
        string response = await SendTypedAsync(request, cancellationToken).ConfigureAwait(false);
        return ReadSingle<T>(response);
    }

    /// <summary>
    /// Deletes a resource.
    /// </summary>
    public async Task DeleteAsync<T>(
        object id,
        JsonApiQuery? query = null,
        string? path = null,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(id);
        using HttpRequestMessage request = new(
            HttpMethod.Delete,
            BuildUrl(ResolvePath<T>(path), id, query)
        );
        await SendTypedAsync(request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Sends a request and returns the raw response. Never throws for a non-2xx status.
    /// </summary>
    public async Task<JsonApiRawResponse> SendRawAsync(
        HttpMethod method,
        string path,
        JsonApiQuery? query = null,
        object? body = null,
        CancellationToken cancellationToken = default
    )
    {
        using HttpRequestMessage request = new(method, BuildUrl(path, null, query));
        if (body != null)
            request.Content = CreateJsonContent(body);

        return await SendRawCoreAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private async Task<string> SendTypedAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        JsonApiRawResponse raw = await SendRawCoreAsync(request, cancellationToken)
            .ConfigureAwait(false);
        if (!raw.IsSuccessStatusCode)
            throw new JsonApiRequestException(
                raw.StatusCode,
                BuildMessage(raw),
                raw.Errors,
                raw.Body
            );

        return raw.Body;
    }

    private async Task<JsonApiRawResponse> SendRawCoreAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        using HttpResponseMessage response = await _httpClient
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        string body = await response
            .Content.ReadAsStringAsync(cancellationToken)
            .ConfigureAwait(false);
        IReadOnlyList<JsonApiError> errors = response.IsSuccessStatusCode ? [] : ParseErrors(body);
        Dictionary<string, string[]> headers = new(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, IEnumerable<string>> header in response.Headers)
            headers[header.Key] = [.. header.Value];
        foreach (KeyValuePair<string, IEnumerable<string>> header in response.Content.Headers)
            headers[header.Key] = [.. header.Value];

        return new JsonApiRawResponse
        {
            StatusCode = (int)response.StatusCode,
            IsSuccessStatusCode = response.IsSuccessStatusCode,
            Headers = headers,
            Body = body,
            Errors = errors,
        };
    }

    private static T ReadSingle<T>(string body)
        where T : class
    {
        using JsonDocument document = JsonDocument.Parse(body);
        if (
            !document.RootElement.TryGetProperty("data", out JsonElement data)
            || data.ValueKind != JsonValueKind.Object
        )
            throw new InvalidOperationException("Expected a single resource document.");

        return new DocumentReader(document.RootElement).Read<T>(data);
    }

    private static JsonApiCollectionResult<T> ReadCollection<T>(string body)
        where T : class
    {
        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement root = document.RootElement;
        if (
            !root.TryGetProperty("data", out JsonElement data)
            || data.ValueKind != JsonValueKind.Array
        )
            throw new InvalidOperationException("Expected a collection document.");

        DocumentReader reader = new(root);
        List<T> items = [];
        foreach (JsonElement item in data.EnumerateArray())
            items.Add(reader.Read<T>(item));

        PaginationMeta? pagination = null;
        IReadOnlyDictionary<string, JsonElement>? meta = null;
        if (
            root.TryGetProperty("meta", out JsonElement metaElement)
            && metaElement.ValueKind == JsonValueKind.Object
        )
        {
            meta = metaElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone());
            if (
                metaElement.TryGetProperty("pagination", out JsonElement paginationElement)
                && paginationElement.ValueKind == JsonValueKind.Object
            )
                pagination = paginationElement.Deserialize<PaginationMeta>(_jsonOptions);
        }

        Links? links = root.TryGetProperty("links", out JsonElement linksElement)
            ? linksElement.Deserialize<Links>(_jsonOptions)
            : null;

        return new JsonApiCollectionResult<T>
        {
            Data = items,
            Pagination = pagination,
            Meta = meta,
            Links = links,
        };
    }

    private static List<JsonApiError> ParseErrors(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return [];

        try
        {
            return JsonSerializer.Deserialize<JsonApiErrorResponse>(body, _jsonOptions)?.Errors
                ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static string BuildMessage(JsonApiRawResponse raw)
    {
        JsonApiError? first = raw.Errors.Count > 0 ? raw.Errors[0] : null;
        return first?.Detail
            ?? first?.Title
            ?? $"Request failed with status {raw.StatusCode.ToString(CultureInfo.InvariantCulture)}.";
    }

    private static string ResolvePath<T>(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path))
            return path.Trim('/');

        JsonApiResourceAttribute? attribute =
            typeof(T).GetCustomAttribute<JsonApiResourceAttribute>();
        if (attribute is null)
            throw new InvalidOperationException(
                $"Type {typeof(T).Name} has no [JsonApiResource] attribute. Pass a path."
            );

        return attribute.TypeName;
    }

    private static string BuildUrl(string path, object? id, JsonApiQuery? query)
    {
        string url = path.Trim('/');
        if (
            url.Length == 0
            || Uri.TryCreate(url, UriKind.Absolute, out _)
            || url.Contains('\\')
            || WebUtility.UrlDecode(url).Split('/').Contains("..")
        )
            throw new ArgumentException(
                "Path must be a relative path without '..' segments.",
                nameof(path)
            );

        if (id != null)
        {
            string idText = Convert.ToString(id, CultureInfo.InvariantCulture)
                ?? throw new InvalidOperationException("Resource id cannot be null.");
            url = $"{url}/{Uri.EscapeDataString(idText)}";
        }

        string queryString = query?.Build() ?? "";
        return queryString.Length == 0 ? url : $"{url}?{queryString}";
    }

    private static StringContent CreateJsonContent(object body) =>
        new(JsonSerializer.Serialize(body, body.GetType(), _jsonOptions), Encoding.UTF8, MediaType);

    private sealed class DocumentReader
    {
        private readonly Dictionary<(string Type, string Id), JsonElement> _included = [];
        private readonly Dictionary<(string Type, string Id, Type ClrType), object> _mapped = [];

        public DocumentReader(JsonElement root)
        {
            if (
                !root.TryGetProperty("included", out JsonElement included)
                || included.ValueKind != JsonValueKind.Array
            )
                return;

            foreach (JsonElement item in included.EnumerateArray())
            {
                if (TryGetIdentifier(item, out string? type, out string? id))
                    _included[(type!, id!)] = item;
            }
        }

        public T Read<T>(JsonElement resource)
            where T : class => (T)MapResource(typeof(T), resource);

        private object MapResource(Type clrType, JsonElement resource)
        {
            if (!TryGetIdentifier(resource, out string? type, out string? id))
                throw new InvalidOperationException("Resource object has no type or id.");

            (string, string, Type) key = (type!, id!, clrType);
            if (_mapped.TryGetValue(key, out object? existing))
                return existing;

            object instance = Activator.CreateInstance(clrType)
                ?? throw new InvalidOperationException($"Cannot create {clrType.Name}.");
            _mapped[key] = instance;

            if (
                resource.TryGetProperty("attributes", out JsonElement attributes)
                && attributes.ValueKind == JsonValueKind.Object
            )
            {
                foreach (
                    PropertyInfo property in EntityMapper
                        .GetAttributeProperties(clrType)
                        .Where(property => property.CanWrite)
                )
                {
                    string wireName = EntityMapper.GetAttributeName(property);
                    if (!attributes.TryGetProperty(wireName, out JsonElement value))
                        continue;
                    property.SetValue(
                        instance,
                        value.Deserialize(property.PropertyType, _jsonOptions)
                    );
                }
            }

            PropertyInfo? idProperty = EntityMapper.GetIdProperty(clrType);
            if (idProperty?.CanWrite == true)
                idProperty.SetValue(instance, ConvertId(id!, idProperty.PropertyType));

            if (
                resource.TryGetProperty("relationships", out JsonElement relationships)
                && relationships.ValueKind == JsonValueKind.Object
            )
            {
                foreach (
                    PropertyInfo property in EntityMapper
                        .GetRelationshipProperties(clrType)
                        .Where(property => property.CanWrite)
                )
                {
                    string wireName = property.Name.ToCamelCase();
                    if (
                        !relationships.TryGetProperty(wireName, out JsonElement relationship)
                        || !relationship.TryGetProperty("data", out JsonElement data)
                        || data.ValueKind == JsonValueKind.Null
                    )
                        continue;

                    Type? elementType = TypeHelpers.GetCollectionElementType(property.PropertyType);
                    object? value =
                        elementType != null && property.PropertyType != typeof(string)
                            ? ReadCollection(property.PropertyType, elementType, data)
                            : ReadToOne(property.PropertyType, data);
                    if (value != null)
                        property.SetValue(instance, value);
                }
            }

            return instance;
        }

        private object? ReadToOne(Type targetType, JsonElement identifier)
        {
            if (!TryGetIdentifier(identifier, out string? type, out string? id))
                return null;
            if (!_included.TryGetValue((type!, id!), out JsonElement included))
                return null;

            return MapResource(targetType, included);
        }

        private object? ReadCollection(
            Type collectionType,
            Type elementType,
            JsonElement identifiers
        )
        {
            if (identifiers.ValueKind != JsonValueKind.Array)
                return null;

            IList list = (IList)
                Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType))!;
            foreach (JsonElement identifier in identifiers.EnumerateArray())
            {
                object? item = ReadToOne(elementType, identifier);
                if (item != null)
                    list.Add(item);
            }

            // Linkage without included resources leaves the DTO default untouched.
            if (list.Count == 0 && identifiers.GetArrayLength() > 0)
                return null;

            if (collectionType.IsArray)
            {
                Array array = Array.CreateInstance(elementType, list.Count);
                list.CopyTo(array, 0);
                return array;
            }

            if (collectionType.IsAssignableFrom(list.GetType()))
                return list;

            Type enumerableType = typeof(IEnumerable<>).MakeGenericType(elementType);
            Type hashSetType = typeof(HashSet<>).MakeGenericType(elementType);
            if (collectionType.IsAssignableFrom(hashSetType))
                return hashSetType.GetConstructor([enumerableType])!.Invoke([list]);

            Type ilistType = typeof(IList<>).MakeGenericType(elementType);
            ConstructorInfo? constructor = collectionType.GetConstructor([enumerableType])
                ?? collectionType.GetConstructor([ilistType]);
            return constructor?.Invoke([list]);
        }

        private static bool TryGetIdentifier(JsonElement resource, out string? type, out string? id)
        {
            type = null;
            id = null;
            if (resource.ValueKind != JsonValueKind.Object)
                return false;
            if (
                !resource.TryGetProperty("type", out JsonElement typeElement)
                || typeElement.ValueKind != JsonValueKind.String
            )
                return false;
            if (
                !resource.TryGetProperty("id", out JsonElement idElement)
                || idElement.ValueKind != JsonValueKind.String
            )
                return false;

            type = typeElement.GetString();
            id = idElement.GetString();
            return type != null && id != null;
        }

        private static object ConvertId(string id, Type propertyType)
        {
            Type target = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
            if (target == typeof(string))
                return id;
            if (target == typeof(Guid))
                return Guid.Parse(id);
            return Convert.ChangeType(id, target, CultureInfo.InvariantCulture);
        }
    }
}
