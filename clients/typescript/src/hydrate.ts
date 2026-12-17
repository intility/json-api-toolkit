import type {
  HydratedList,
  HydratedSingle,
  JsonApiArrayResponse,
  JsonApiResource,
  JsonApiResourceDescriptors,
  JsonApiSingleResponse,
} from "./types/jsonapi.ts";

type IncludedMap = Record<string, Record<string, JsonApiResource>>;

function buildIncludedMap(included: JsonApiResource[] = []): IncludedMap {
  const map: IncludedMap = Object.create(null);
  for (const res of included) {
    (map[res.type] ??= Object.create(null))[res.id] = res;
  }
  return map;
}

/**
 * Flattens one resource: `{ id, ...attributes, ...relationships }`. Relationships resolve from
 * `included`; a linked resource that is not included resolves to `null` (to-one) or is dropped
 * (to-many). A cycle back to a resource already on the current path resolves to `null`.
 *
 * With a descriptor for the resource's wire type, what the wire omits is filled in: null-stripped
 * attributes as `null`, un-included relationships as `null` (to-one) or `[]` (to-many).
 */
function hydrateOne<T>(
  resource: JsonApiResource,
  map: IncludedMap,
  descriptors: JsonApiResourceDescriptors,
  path: Set<string>,
): T {
  const key = `${resource.type}:${resource.id}`;
  const out: Record<string, unknown> = {
    id: resource.id,
    ...resource.attributes,
  };
  const nextPath = new Set(path).add(key);

  const resolve = (ref: { id: string; type: string }): unknown => {
    const related = map[ref.type]?.[ref.id];
    if (!related || nextPath.has(`${ref.type}:${ref.id}`)) return null;
    return hydrateOne(related, map, descriptors, nextPath);
  };

  for (const [name, rel] of Object.entries(resource.relationships ?? {})) {
    out[name] = Array.isArray(rel.data)
      ? rel.data.map(resolve).filter((r) => r !== null)
      : rel.data
        ? resolve(rel.data)
        : null;
  }

  const descriptor = Object.hasOwn(descriptors, resource.type)
    ? descriptors[resource.type]
    : undefined;
  if (descriptor) {
    for (const name of [...descriptor.attributes, ...descriptor.toOne]) {
      out[name] ??= null;
    }
    for (const name of descriptor.toMany) {
      out[name] ??= [];
    }
  }
  return out as T;
}

/**
 * Hydrates a JSON:API document into plain objects. Lists return `{ data, pagination }`; single
 * resources return `{ data }`.
 *
 * Runtime validation is out of scope: the caller's `T` is trusted.
 */
export function hydrateResponse<T>(
  response: JsonApiSingleResponse,
  descriptors?: JsonApiResourceDescriptors,
): HydratedSingle<T>;
export function hydrateResponse<T>(
  response: JsonApiArrayResponse,
  descriptors?: JsonApiResourceDescriptors,
): HydratedList<T>;
export function hydrateResponse<T>(
  response: JsonApiSingleResponse | JsonApiArrayResponse | null,
  descriptors: JsonApiResourceDescriptors = {},
): HydratedSingle<T> | HydratedList<T> {
  if (response == null || response.data == null) return { data: null as T };
  const map = buildIncludedMap(response.included);
  if (Array.isArray(response.data)) {
    return {
      data: response.data.map((res) => hydrateOne<T>(res, map, descriptors, new Set())),
      pagination: response.meta?.pagination,
    };
  }
  return { data: hydrateOne<T>(response.data, map, descriptors, new Set()) };
}
