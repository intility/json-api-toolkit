import { isJsonApiErrorResponse, JsonApiRequestError } from "./errors.ts";
import { hydrateResponse } from "./hydrate.ts";
import { JsonApiQueryBuilder } from "./query-builder/JsonApiQueryBuilder.ts";
import type {
  HydratedList,
  JsonApiArrayResponse,
  JsonApiResourceDescriptor,
  JsonApiResourceDescriptorBase,
  JsonApiResourceDescriptors,
  JsonApiSingleResponse,
} from "./types/jsonapi.ts";

const JSON_API_CONTENT_TYPE = "application/vnd.api+json";

export interface JsonApiClientOptions {
  /** Origin + path prefix, no trailing slash required (e.g. "https://api.example.com"). */
  baseUrl: string;
  /**
   * Standard fetch signature. Attach auth (tokens, dynamic headers) in a wrapper and pass it here;
   * the client owns content-type headers, status handling, and parsing. Defaults to the global
   * `fetch`.
   */
  fetch?: typeof fetch;
  /**
   * Generated descriptors for resources that show up as `included` but never get their own handle.
   * Descriptors passed to `resource()` are registered automatically.
   */
  resources?: readonly JsonApiResourceDescriptorBase[];
}

/** Pre-built query string, for interop with externally-built params (e.g. gjallarbru). */
export interface RawQueryParams {
  params: string;
}

export type QueryFn<T> = (builder: JsonApiQueryBuilder<T>) => unknown;

/**
 * Typed handle for one resource path. Bodies for `post`/`patch` are plain camelCase DTOs (the
 * backend has no JSON:API request deserializer); responses are JSON:API documents, hydrated into
 * plain objects.
 */
export interface JsonApiResourceHandle<T> {
  /** Collection path relative to `baseUrl`, without slashes at either end. */
  readonly path: string;
  /**
   * Serializes a query without sending it. Lets adapters build cache keys from the same string
   * `list`/`get` send when given `{ params }`.
   */
  params(query?: QueryFn<T>): string;
  list(query?: QueryFn<T> | RawQueryParams): Promise<HydratedList<T>>;
  get(id: string | number, query?: QueryFn<T> | RawQueryParams): Promise<T>;
  post(body: unknown): Promise<T>;
  patch(id: string | number, body: unknown): Promise<T>;
  /** 204 No Content on success. */
  delete(id: string | number): Promise<void>;
}

export interface JsonApiClient {
  /**
   * Handle for a generated resource. `T` is inferred from the descriptor; hydration fills what the
   * wire omits (see {@link JsonApiResourceDescriptor}).
   *
   * @param path Collection path relative to `baseUrl`; defaults to the wire type.
   */
  resource<T>(descriptor: JsonApiResourceDescriptor<T>, path?: string): JsonApiResourceHandle<T>;
  /**
   * Handle for a hand-typed resource. No descriptor, so absent attributes and un-included
   * relationships stay `undefined`.
   *
   * @param path Collection path relative to `baseUrl`, e.g. "articles".
   */
  resource<T>(path: string): JsonApiResourceHandle<T>;
}

/** Encodes a resource id for safe interpolation into a URL path segment. */
function encodeId(id: string | number): string {
  return encodeURIComponent(String(id));
}

function queryString<T>(query?: QueryFn<T> | RawQueryParams): string {
  if (!query) return "";
  if (typeof query === "function") {
    const builder = new JsonApiQueryBuilder<T>();
    query(builder);
    return builder.build();
  }
  return query.params;
}

async function readBody(res: Response): Promise<unknown> {
  if (res.status === 204) return null;
  const text = await res.text();
  if (!text) return null;
  try {
    return JSON.parse(text);
  } catch {
    return null;
  }
}

/**
 * Builds a JSON:API client. `client.resource<T>(path)` returns a typed handle covering query
 * building, fetch, hydration, and error handling for reads and writes in one call path.
 *
 * Any non-2xx response throws {@link JsonApiRequestError}.
 */
function trimTrailingSlashes(value: string): string {
  let end = value.length;
  while (end > 0 && value[end - 1] === "/") end--;
  return value.slice(0, end);
}

export function createJsonApiClient(options: JsonApiClientOptions): JsonApiClient {
  const fetchImpl = options.fetch ?? fetch;
  const baseUrl = trimTrailingSlashes(options.baseUrl);
  const descriptors: JsonApiResourceDescriptors = Object.create(null);
  for (const d of options.resources ?? []) descriptors[d.type] = d;

  async function send(
    method: string,
    path: string,
    opts: { qs?: string; body?: unknown } = {},
  ): Promise<unknown> {
    const url = opts.qs ? `${baseUrl}/${path}?${opts.qs}` : `${baseUrl}/${path}`;
    const res = await fetchImpl(url, {
      method,
      headers: opts.body !== undefined ? { "Content-Type": JSON_API_CONTENT_TYPE } : undefined,
      body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined,
    });
    const doc = await readBody(res);
    if (!res.ok) {
      throw new JsonApiRequestError(res.status, isJsonApiErrorResponse(doc) ? doc.errors : []);
    }
    return doc;
  }

  function single<T>(doc: unknown): T {
    if (Array.isArray((doc as { data?: unknown })?.data)) {
      throw new TypeError(
        "Expected a single-resource JSON:API document, got a collection " +
          "(data was an array). The endpoint likely used a list-style " +
          "response builder for a single-resource action.",
      );
    }
    return hydrateResponse<T>(doc as JsonApiSingleResponse, descriptors).data;
  }

  return {
    resource<T>(
      source: JsonApiResourceDescriptor<T> | string,
      path?: string,
    ): JsonApiResourceHandle<T> {
      if (typeof source !== "string") descriptors[source.type] = source;
      const rawPath = path ?? (typeof source === "string" ? source : source.type);
      const start = rawPath.search(/[^/]/);
      const cleanPath = start === -1 ? "" : trimTrailingSlashes(rawPath.slice(start));
      return {
        path: cleanPath,
        params: queryString,
        async list(query) {
          const doc = await send("GET", cleanPath, { qs: queryString(query) });
          return hydrateResponse<T>(doc as JsonApiArrayResponse, descriptors);
        },
        async get(id, query) {
          return single<T>(
            await send("GET", `${cleanPath}/${encodeId(id)}`, {
              qs: queryString(query),
            }),
          );
        },
        async post(body) {
          return single<T>(await send("POST", cleanPath, { body }));
        },
        async patch(id, body) {
          return single<T>(await send("PATCH", `${cleanPath}/${encodeId(id)}`, { body }));
        },
        async delete(id) {
          await send("DELETE", `${cleanPath}/${encodeId(id)}`);
        },
      };
    },
  };
}
