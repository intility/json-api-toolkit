import { describe, it, expect } from "vite-plus/test";

import { createJsonApiClient } from "./client.ts";
import { JsonApiRequestError } from "./errors.ts";
import type { JsonApiResourceDescriptor } from "./types/jsonapi.ts";

type Todo = { id: string; title: string; completed: boolean };

const todoDoc = {
  id: "1",
  type: "todos",
  attributes: { title: "a", completed: false },
};
const hydratedTodo: Todo = { id: "1", title: "a", completed: false };

/** Records the request it received and returns a canned Response. */
function fakeFetch(response: () => Response): { fetch: typeof fetch; lastRequest: () => Request } {
  let last: Request;
  return {
    fetch: ((input: string | URL | Request, init?: RequestInit) => {
      last = new Request(input, init);
      return Promise.resolve(response());
    }) as typeof fetch,
    lastRequest: () => last,
  };
}

function jsonResponse(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/vnd.api+json" },
  });
}

function setup(response: () => Response) {
  const { fetch: f, lastRequest } = fakeFetch(response);
  const client = createJsonApiClient({
    baseUrl: "https://api.test/",
    fetch: f,
  });
  return { todos: client.resource<Todo>("/todos"), lastRequest };
}

describe("list", () => {
  it("builds the URL from baseUrl, path, and query", async () => {
    const { todos, lastRequest } = setup(() => jsonResponse(200, { data: [] }));
    await todos.list((q) => q.filter("completed", true));
    expect(lastRequest().url).toEqual("https://api.test/todos?filter%5Bcompleted%5D=true");
    expect(lastRequest().method).toEqual("GET");
  });

  it("accepts pre-built params for interop", async () => {
    const { todos, lastRequest } = setup(() => jsonResponse(200, { data: [] }));
    await todos.list({ params: "page[number]=2" });
    expect(lastRequest().url).toEqual("https://api.test/todos?page[number]=2");
  });

  it("returns hydrated data and pagination", async () => {
    const pagination = {
      totalResources: 1,
      totalPages: 1,
      currentPage: 1,
      pageSize: 10,
    };
    const { todos } = setup(() => jsonResponse(200, { data: [todoDoc], meta: { pagination } }));
    expect(await todos.list()).toEqual({ data: [hydratedTodo], pagination });
  });

  it("200 with data null returns data null", async () => {
    const { todos } = setup(() => jsonResponse(200, { data: null }));
    expect((await todos.list()) as unknown).toEqual({ data: null });
  });

  it("2xx with empty body returns data null", async () => {
    const { todos } = setup(() => new Response("", { status: 200 }));
    expect((await todos.list()) as unknown).toEqual({ data: null });
  });

  it("throws JsonApiRequestError on non-2xx", async () => {
    const { todos } = setup(() =>
      jsonResponse(404, {
        errors: [{ status: "404", code: "RESOURCE_NOT_FOUND" }],
      }),
    );
    const error = (await (() => todos.list())().catch((e: unknown) => e)) as JsonApiRequestError;
    expect(error).toBeInstanceOf(JsonApiRequestError);
    expect(error.status).toEqual(404);
    expect(error.hasCode("RESOURCE_NOT_FOUND")).toEqual(true);
  });

  it("non-JSON:API error body yields empty errors", async () => {
    const { todos } = setup(() => new Response(null, { status: 415 }));
    const error = (await (() => todos.list())().catch((e: unknown) => e)) as JsonApiRequestError;
    expect(error).toBeInstanceOf(JsonApiRequestError);
    expect(error.status).toEqual(415);
    expect(error.errors).toEqual([]);
  });
});

describe("resource(descriptor)", () => {
  it("paths from the wire type and fills omissions", async () => {
    type Article = { id: string; title: string; author: Todo | null };
    const Article: JsonApiResourceDescriptor<Article> = {
      type: "articles",
      attributes: ["title"],
      toOne: ["author"],
      toMany: [],
    };
    const { fetch: f, lastRequest } = fakeFetch(() =>
      jsonResponse(200, {
        data: { id: "1", type: "articles", attributes: { title: "A" } },
      }),
    );
    const client = createJsonApiClient({
      baseUrl: "https://api.test",
      fetch: f,
    });
    const article = await client.resource(Article).get(1);
    expect(lastRequest().url).toEqual("https://api.test/articles/1");
    expect(article).toEqual({ id: "1", title: "A", author: null });
  });
});

describe("get", () => {
  it("appends the id and returns the resource", async () => {
    const { todos, lastRequest } = setup(() => jsonResponse(200, { data: todoDoc }));
    const todo = await todos.get(1, (q) => q.include("owner" as never));
    expect(lastRequest().url).toEqual("https://api.test/todos/1?include=owner");
    expect(todo).toEqual(hydratedTodo);
  });

  it("throws when the endpoint answers with a collection document", async () => {
    const { todos } = setup(() => jsonResponse(200, { data: [todoDoc] }));
    await expect((() => todos.get(1))()).rejects.toThrow(
      /Expected a single-resource JSON:API document/,
    );
  });
});

describe("writes", () => {
  it("post sends a plain DTO with the JSON:API content type", async () => {
    const { todos, lastRequest } = setup(() => jsonResponse(201, { data: todoDoc }));
    const created = await todos.post({ title: "a" });
    const req = lastRequest();
    expect(req.method).toEqual("POST");
    expect(req.url).toEqual("https://api.test/todos");
    expect(req.headers.get("content-type")).toEqual("application/vnd.api+json");
    expect(await req.json()).toEqual({ title: "a" });
    expect(created).toEqual(hydratedTodo);
  });

  it("patch hits the id path with a partial DTO", async () => {
    const { todos, lastRequest } = setup(() => jsonResponse(200, { data: todoDoc }));
    await todos.patch("1", { completed: true });
    const req = lastRequest();
    expect(req.method).toEqual("PATCH");
    expect(req.url).toEqual("https://api.test/todos/1");
    expect(await req.json()).toEqual({ completed: true });
  });

  it("post resolves on 204", async () => {
    const { todos } = setup(() => new Response(null, { status: 204 }));
    expect(await todos.post({ title: "a" })).toEqual(null);
  });

  it("patch resolves on 204", async () => {
    const { todos } = setup(() => new Response(null, { status: 204 }));
    expect(await todos.patch("1", { completed: true })).toEqual(null);
  });

  it("delete sends no body and resolves void on 204", async () => {
    const { todos, lastRequest } = setup(() => new Response(null, { status: 204 }));
    expect(await todos.delete(1)).toEqual(undefined);
    expect(lastRequest().method).toEqual("DELETE");
    expect(lastRequest().url).toEqual("https://api.test/todos/1");
    expect(lastRequest().headers.get("content-type")).toEqual(null);
  });
});

describe("adapter surface", () => {
  it("path is the cleaned collection path", () => {
    const { todos } = setup(() => jsonResponse(200, { data: [] }));
    expect(todos.path).toEqual("todos");
  });

  it("params serializes without sending", () => {
    const { todos, lastRequest } = setup(() => jsonResponse(200, { data: [] }));
    const params = todos.params((q) => q.filter("completed", true).page(1, 20));
    expect(params).toEqual("filter%5Bcompleted%5D=true&page%5Bnumber%5D=1&page%5Bsize%5D=20");
    expect(lastRequest()).toEqual(undefined);
  });

  it("params round-trips through list and get", async () => {
    const { todos, lastRequest } = setup(() => jsonResponse(200, { data: todoDoc }));
    const params = todos.params((q) => q.sort("title"));
    await todos.get("1", { params });
    expect(lastRequest().url).toEqual(`https://api.test/todos/1?${params}`);
  });

  it("strips slashes from baseUrl and path", async () => {
    const { fetch: f, lastRequest } = fakeFetch(() => jsonResponse(200, { data: [] }));
    const client = createJsonApiClient({ baseUrl: "https://api.test///", fetch: f });
    const todos = client.resource<Todo>("///todos///");
    expect(todos.path).toEqual("todos");
    await todos.list();
    expect(lastRequest().url).toEqual("https://api.test/todos");
  });
});
