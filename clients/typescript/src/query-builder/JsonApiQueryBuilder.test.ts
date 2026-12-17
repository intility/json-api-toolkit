import { describe, it, expect } from "vite-plus/test";

import type { JsonApiResourceDescriptor } from "../types/jsonapi.ts";
import { JsonApiQueryBuilder } from "./JsonApiQueryBuilder.ts";

interface User {
  id: string;
  type: string;
  name: string;
  email: string;
}

interface Tag {
  id: string;
  type: string;
  label: string;
}

interface Todo {
  id: string;
  type: string;
  title: string;
  completed: boolean;
  dueDate: string;
  owner: User;
  tags: Tag[];
}

/** Helper: parse build() output into a URLSearchParams for flexible assertions. */
function parse(query: string): URLSearchParams {
  return new URLSearchParams(query);
}

/** Fixture as `dotnet jsonapi-typegen` would emit it next to `Todo`. */
const TodoDescriptor: JsonApiResourceDescriptor<Todo> = {
  type: "todos",
  attributes: ["title", "completed", "dueDate"],
  toOne: ["owner"],
  toMany: ["tags"],
};

describe("JsonApiQueryBuilder", () => {
  // --- Filters ---

  it("simple filter defaults to eq operator", () => {
    const qs = new JsonApiQueryBuilder<Todo>().filter("title", "hello").build();

    expect(parse(qs).get("filter[title]")).toEqual("hello");
  });

  it("filter with explicit operator", () => {
    const qs = new JsonApiQueryBuilder<Todo>().filter("title", "like", "%hello%").build();

    expect(parse(qs).get("filter[title][like]")).toEqual("%hello%");
  });

  it("multiple filters", () => {
    const qs = new JsonApiQueryBuilder<Todo>()
      .filter("title", "hello")
      .filter("completed", true)
      .build();

    const params = parse(qs);
    expect(params.get("filter[title]")).toEqual("hello");
    expect(params.get("filter[completed]")).toEqual("true");
  });

  it("filter with in operator and array value", () => {
    const qs = new JsonApiQueryBuilder<Todo>().filter("title", "in", ["a", "b", "c"]).build();

    expect(parse(qs).get("filter[title][in]")).toEqual("a,b,c");
  });

  it("Date value serializes to ISO 8601, not a locale string", () => {
    const qs = new JsonApiQueryBuilder<Todo>()
      .filter("dueDate", "gt", new Date("2025-01-20T00:00:00.000Z"))
      .build();

    expect(parse(qs).get("filter[dueDate][gt]")).toEqual("2025-01-20T00:00:00.000Z");
  });

  it('array of Date values in an "in" filter also serializes to ISO', () => {
    const qs = new JsonApiQueryBuilder<Todo>()
      .filter("dueDate", "in", [
        new Date("2025-01-01T00:00:00.000Z"),
        new Date("2025-02-01T00:00:00.000Z"),
      ])
      .build();

    expect(parse(qs).get("filter[dueDate][in]")).toEqual(
      "2025-01-01T00:00:00.000Z,2025-02-01T00:00:00.000Z",
    );
  });

  it("nested attribute filter (dot notation)", () => {
    const qs = new JsonApiQueryBuilder<Todo>().filter("owner.name", "Alice").build();

    expect(parse(qs).get("filter[owner.name]")).toEqual("Alice");
  });

  it("one-dot filter through a to-many relationship restricts the primary resource", () => {
    const qs = new JsonApiQueryBuilder<Todo>().filter("tags.label", "like", "urgent").build();

    // Same key shape as a to-one dot-path filter; distinct from
    // filterIncluded()'s filter[tags][label][op] bracket form, which
    // trims `included` instead of restricting which todos come back.
    expect(parse(qs).get("filter[tags.label][like]")).toEqual("urgent");
  });

  it("deep dot-path filter (escape hatch, 2+ levels)", () => {
    const qs = new JsonApiQueryBuilder<Todo>().filter("owner.company.name", "eq", "Acme").build();

    expect(parse(qs).get("filter[owner.company.name]")).toEqual("Acme");
  });

  it("filterNull() emits filter[field][isnull]", () => {
    const qs = new JsonApiQueryBuilder<Todo>().filterNull("dueDate").build();

    expect(parse(qs).get("filter[dueDate][isnull]")).toEqual("true");
  });

  it("filterNotNull() emits filter[field][isnotnull]", () => {
    const qs = new JsonApiQueryBuilder<Todo>().filterNotNull("dueDate").build();

    expect(parse(qs).get("filter[dueDate][isnotnull]")).toEqual("true");
  });

  it("filterIncluded() on a to-one relationship emits filter[rel][field][op]", () => {
    const qs = new JsonApiQueryBuilder<Todo>()
      .filterIncluded("owner", "name", "like", "Ali")
      .build();

    expect(parse(qs).get("filter[owner][name][like]")).toEqual("Ali");
  });

  it("filterIncluded() on a to-many relationship emits filter[rel][field][op]", () => {
    const qs = new JsonApiQueryBuilder<Todo>()
      .filterIncluded("tags", "label", "eq", "urgent")
      .build();

    expect(parse(qs).get("filter[tags][label][eq]")).toEqual("urgent");
  });

  // --- Logical groups ---

  it("or() group", () => {
    const qs = new JsonApiQueryBuilder<Todo>()
      .or((b) => {
        b.filter("title", "eq", "A");
        b.filter("title", "eq", "B");
      })
      .build();

    const params = parse(qs);
    expect(params.get("filter[or][0][title]")).toEqual("A");
    expect(params.get("filter[or][1][title]")).toEqual("B");
  });

  it("not() group", () => {
    const qs = new JsonApiQueryBuilder<Todo>()
      .not((b) => {
        b.filter("completed", "eq", "true");
      })
      .build();

    expect(parse(qs).get("filter[not][0][completed]")).toEqual("true");
  });

  it("or() group mixing filter and filterIncluded", () => {
    const qs = new JsonApiQueryBuilder<Todo>()
      .or((b) => {
        b.filter("title", "like", "x");
        b.filterIncluded("tags", "label", "like", "x");
      })
      .build();

    const params = parse(qs);
    expect(params.get("filter[or][0][title][like]")).toEqual("x");
    expect(params.get("filter[or][1][tags][label][like]")).toEqual("x");
  });

  // --- Sorting ---

  it("sort ascending", () => {
    const qs = new JsonApiQueryBuilder<Todo>().sort("title").build();

    expect(parse(qs).get("sort")).toEqual("title");
  });

  it("sort descending", () => {
    const qs = new JsonApiQueryBuilder<Todo>().sort("-dueDate").build();

    expect(parse(qs).get("sort")).toEqual("-dueDate");
  });

  it("sort multiple fields", () => {
    const qs = new JsonApiQueryBuilder<Todo>().sort("title", "-dueDate").build();

    expect(parse(qs).get("sort")).toEqual("title,-dueDate");
  });

  it("repeat sort() calls append, same as filter()", () => {
    const qs = new JsonApiQueryBuilder<Todo>().sort("title").sort("-dueDate").build();

    expect(parse(qs).get("sort")).toEqual("title,-dueDate");
  });

  // --- Includes ---

  it("include relationships", () => {
    const qs = new JsonApiQueryBuilder<Todo>().include("owner", "tags").build();

    expect(parse(qs).get("include")).toEqual("owner,tags");
  });

  it("repeat include() calls append, same as filter()", () => {
    const qs = new JsonApiQueryBuilder<Todo>().include("owner").include("tags").build();

    expect(parse(qs).get("include")).toEqual("owner,tags");
  });

  it("include with dot notation", () => {
    const qs = new JsonApiQueryBuilder<Todo>().include("owner.department").build();

    expect(parse(qs).get("include")).toEqual("owner.department");
  });

  // --- Sparse fieldsets ---

  it("fields for a resource type", () => {
    const qs = new JsonApiQueryBuilder<Todo>().fields("todos", ["title", "completed"]).build();

    expect(parse(qs).get("fields[todos]")).toEqual("title,completed");
  });

  it("fields from a generated resource descriptor", () => {
    const qs = new JsonApiQueryBuilder<Todo>()
      .fields(TodoDescriptor, ["title", "completed"])
      .build();

    expect(parse(qs).get("fields[todos]")).toEqual("title,completed");
  });

  it("fields for multiple resource types", () => {
    const qs = new JsonApiQueryBuilder<Todo>()
      .fields("todos", ["title"])
      .fields("users", ["name", "email"])
      .build();

    const params = parse(qs);
    expect(params.get("fields[todos]")).toEqual("title");
    expect(params.get("fields[users]")).toEqual("name,email");
  });

  // --- Pagination ---

  it("page number and size", () => {
    const qs = new JsonApiQueryBuilder<Todo>().page(2, 25).build();

    const params = parse(qs);
    expect(params.get("page[number]")).toEqual("2");
    expect(params.get("page[size]")).toEqual("25");
  });

  // --- Combined ---

  it("combined filter + sort + include + fields + page", () => {
    const qs = new JsonApiQueryBuilder<Todo>()
      .filter("completed", false)
      .sort("-dueDate")
      .include("owner", "tags")
      .fields("todos", ["title", "dueDate"])
      .page(1, 10)
      .build();

    const params = parse(qs);
    expect(params.get("filter[completed]")).toEqual("false");
    expect(params.get("sort")).toEqual("-dueDate");
    expect(params.get("include")).toEqual("owner,tags");
    expect(params.get("fields[todos]")).toEqual("title,dueDate");
    expect(params.get("page[number]")).toEqual("1");
    expect(params.get("page[size]")).toEqual("10");
  });

  // --- Edge cases ---

  it("empty builder produces empty string", () => {
    const qs = new JsonApiQueryBuilder<Todo>().build();
    expect(qs).toEqual("");
  });

  it("fields with empty array produces no output", () => {
    const qs = new JsonApiQueryBuilder<Todo>().fields("todos", []).build();

    expect(qs).toEqual("");
  });
});
