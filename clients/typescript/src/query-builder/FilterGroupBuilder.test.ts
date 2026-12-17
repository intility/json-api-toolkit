import { describe, it, expect } from "vite-plus/test";

import { FilterGroupBuilder } from "./FilterGroupBuilder.ts";

interface Owner {
  id: string;
  name: string;
}

interface Todo {
  id: string;
  type: string;
  title: string;
  completed: boolean;
  dueDate: string;
  owner: Owner;
}

describe("FilterGroupBuilder", () => {
  it("simple filter produces correct structure", () => {
    const builder = new FilterGroupBuilder<Todo>();
    builder.filter("title", "eq", "hello");

    expect(builder.build()).toEqual([{ field: "title", op: "eq", value: "hello" }]);
  });

  it("multiple filters", () => {
    const builder = new FilterGroupBuilder<Todo>();
    builder.filter("title", "eq", "hello");
    builder.filter("completed", "eq", true);

    const result = builder.build();
    expect(result.length).toEqual(2);
    expect(result[0]).toEqual({ field: "title", op: "eq", value: "hello" });
    expect(result[1]).toEqual({ field: "completed", op: "eq", value: true });
  });

  it("empty builder returns empty array", () => {
    const builder = new FilterGroupBuilder<Todo>();
    expect(builder.build()).toEqual([]);
  });

  it("chaining returns this", () => {
    const builder = new FilterGroupBuilder<Todo>();
    const returned = builder.filter("title", "eq", "hello").filter("completed", "eq", true);

    expect(returned).toEqual(builder);
  });

  it("filterIncluded adds a relationship-field filter", () => {
    const builder = new FilterGroupBuilder<Todo>();
    builder.filterIncluded("owner", "name", "like", "a");

    expect(builder.build()).toEqual([
      { relationship: "owner", field: "name", op: "like", value: "a" },
    ]);
  });

  it("filter and filterIncluded can mix in one group", () => {
    const builder = new FilterGroupBuilder<Todo>();
    builder.filter("title", "eq", "hello").filterIncluded("owner", "name", "like", "a");

    expect(builder.build()).toEqual([
      { field: "title", op: "eq", value: "hello" },
      { relationship: "owner", field: "name", op: "like", value: "a" },
    ]);
  });
});
