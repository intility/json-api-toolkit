# JsonApiToolkit Core

Shared types for [JsonApiToolkit](https://intility.github.io/json-api-toolkit/) packages: wire models, error models, the `[JsonApiResource]` attribute, and resource classification.

You rarely install this package directly. `Intility.JsonApiToolkit` and `Intility.JsonApiToolkit.Client` reference it.

## Contents

- JSON:API document and resource models: `JsonApiDocument<T>`, `JsonApiCollectionDocument<T>`, `ResourceObject`, `Relationship`, `ResourceIdentifier`.
- Error models: `JsonApiError`, `JsonApiErrorResponse`, `ErrorSource`, `JsonApiErrorCodes`, `JsonApiException` types, and `JsonApiErrors` factories.
- `[JsonApiResource("type")]`, which sets the wire type and marks resources for TypeScript generation.
- `EntityMapper`, which classifies attributes, relationships, and ids from a C# model.

## Links

- **Documentation**: <https://intility.github.io/json-api-toolkit/>
- **Source**: <https://github.com/intility/json-api-toolkit>
- **Issues**: <https://github.com/intility/json-api-toolkit/issues>
- **License**: MIT
