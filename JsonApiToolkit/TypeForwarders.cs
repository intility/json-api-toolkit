using System.Runtime.CompilerServices;
using JsonApiToolkit.Attributes;
using JsonApiToolkit.Extensions;
using JsonApiToolkit.Mapping;
using JsonApiToolkit.Models.Documents;
using JsonApiToolkit.Models.Errors;
using JsonApiToolkit.Models.Metadata;
using JsonApiToolkit.Models.Resources;

// Moved to Intility.JsonApiToolkit.Core. Forwarders keep binaries compiled
// against earlier versions working without a recompile.
[assembly: TypeForwardedTo(typeof(JsonApiResourceAttribute))]
[assembly: TypeForwardedTo(typeof(StringExtensions))]
[assembly: TypeForwardedTo(typeof(EntityMapper))]
[assembly: TypeForwardedTo(typeof(JsonApiDocument<>))]
[assembly: TypeForwardedTo(typeof(JsonApiCollectionDocument<>))]
[assembly: TypeForwardedTo(typeof(Relationship))]
[assembly: TypeForwardedTo(typeof(ResourceIdentifier))]
[assembly: TypeForwardedTo(typeof(ResourceObject))]
[assembly: TypeForwardedTo(typeof(Links))]
[assembly: TypeForwardedTo(typeof(PaginationMeta))]
[assembly: TypeForwardedTo(typeof(ErrorSource))]
[assembly: TypeForwardedTo(typeof(JsonApiError))]
[assembly: TypeForwardedTo(typeof(JsonApiErrorCodes))]
[assembly: TypeForwardedTo(typeof(JsonApiErrorResponse))]
[assembly: TypeForwardedTo(typeof(JsonApiErrors))]
[assembly: TypeForwardedTo(typeof(JsonApiException))]
[assembly: TypeForwardedTo(typeof(JsonApiBadRequestException))]
[assembly: TypeForwardedTo(typeof(JsonApiNotFoundException))]
[assembly: TypeForwardedTo(typeof(JsonApiConflictException))]
[assembly: TypeForwardedTo(typeof(JsonApiUnauthorizedException))]
[assembly: TypeForwardedTo(typeof(JsonApiForbiddenException))]
[assembly: TypeForwardedTo(typeof(JsonApiTooManyRequestsException))]
[assembly: TypeForwardedTo(typeof(JsonApiHttpException))]
