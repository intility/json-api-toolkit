/**
 * Strict query validation contract (JsonApiOptions.StrictQueryValidation). Every silently-dropped
 * query shape from query_contract_test.ts becomes a 400 with a descriptive code on the strict
 * instance.
 */
import { describe, it, expect } from "vite-plus/test";

import { JsonApiQueryBuilder } from "../src/index.ts";
import {
  type ContractArticle,
  type Errors,
  getDoc,
  type List,
  STRICT_BASE_URL,
  total,
} from "./helpers.ts";

function strictGet<T = unknown>(qs: string) {
  return getDoc<T>(`articles?${qs}`, STRICT_BASE_URL);
}

describe("strict query validation: rejected shapes", () => {
  it("and group is 400 UNSUPPORTED_FILTER_GROUP", async () => {
    // The builder can no longer construct filter[and] at all (removed, see
    // DESIGN.md); hand-build the wire shape to prove the backend still
    // rejects it if some other caller sends it.
    const qs = new URLSearchParams({
      "filter[and][0][published]": "false",
    }).toString();
    const { doc, status } = await strictGet<Errors>(qs);
    expect(status).toEqual(400);
    expect(doc.errors[0].code).toEqual("UNSUPPORTED_FILTER_GROUP");
  });

  it("nested group is 400 UNSUPPORTED_FILTER_GROUP", async () => {
    // The builder can no longer construct nesting at all (compile error,
    // see DESIGN.md); hand-build the wire shape to prove the backend still
    // rejects it if some other caller sends it.
    const qs = new URLSearchParams({
      "filter[or][0][title]": "Article 01",
      "filter[or][1][and][0][published]": "true",
    }).toString();
    const { doc, status } = await strictGet<Errors>(qs);
    expect(status).toEqual(400);
    expect(doc.errors[0].code).toEqual("UNSUPPORTED_FILTER_GROUP");
  });

  it("unknown filter field is 400 INVALID_FILTER_FIELD", async () => {
    const { doc, status } = await strictGet<Errors>("filter%5Bbogus%5D=x");
    expect(status).toEqual(400);
    expect(doc.errors[0].code).toEqual("INVALID_FILTER_FIELD");
  });

  it("2-arg isnull wart is 400 INVALID_FILTER_VALUE, not 500", async () => {
    const qs = new JsonApiQueryBuilder<ContractArticle>().filter("publishedAt", "isnull").build();
    const { doc, status } = await strictGet<Errors>(qs);
    expect(status).toEqual(400);
    expect(doc.errors[0].code).toEqual("INVALID_FILTER_VALUE");
  });

  it("unknown operator is 400 INVALID_FILTER_OPERATOR", async () => {
    const { doc, status } = await strictGet<Errors>("filter%5Btitle%5D%5Bcontains%5D=x");
    expect(status).toEqual(400);
    expect(doc.errors[0].code).toEqual("INVALID_FILTER_OPERATOR");
  });

  it("unknown sort field is 400 INVALID_SORT_FIELD", async () => {
    const { doc, status } = await strictGet<Errors>("sort=bogus");
    expect(status).toEqual(400);
    expect(doc.errors[0].code).toEqual("INVALID_SORT_FIELD");
  });

  it("dot-path sort is 400 INVALID_SORT_FIELD", async () => {
    // The builder can no longer construct this at all (sort() is
    // restricted to DirectAttributeKeys<T>, see DESIGN.md); hand-build the
    // wire shape to prove the backend still rejects it if some other
    // caller sends it.
    const qs = new URLSearchParams({ sort: "author.name" }).toString();
    const { doc, status } = await strictGet<Errors>(qs);
    expect(status).toEqual(400);
    expect(doc.errors[0].code).toEqual("INVALID_SORT_FIELD");
  });

  it("bracket include-filter without include is 400 FILTER_NOT_ALLOWED", async () => {
    const { doc, status } = await strictGet<Errors>(
      "filter%5Bauthor%5D%5Bname%5D%5Blike%5D=Astrid",
    );
    expect(status).toEqual(400);
    expect(doc.errors[0].code).toEqual("FILTER_NOT_ALLOWED");
  });
});

describe("strict query validation: valid queries unaffected", () => {
  it("or group, isnull, sort and include still work", async () => {
    const qs = new JsonApiQueryBuilder<ContractArticle>()
      .or((b) => b.filter("viewCount", "gt", 230).filter("title", "like", "Article 01"))
      .sort("-viewCount")
      .include("author")
      .page(1, 10)
      .build();
    const { doc, status } = await strictGet<List>(qs);
    expect(status).toEqual(200);
    expect(total(doc)).toEqual(3);
    expect(doc.data[0].id).toEqual("25");

    const isnull = new JsonApiQueryBuilder<ContractArticle>()
      .filterNull("publishedAt")
      .page(1, 1)
      .build();
    const { doc: nulls } = await strictGet<List>(isnull);
    expect(total(nulls)).toEqual(12);
  });

  it("a Date filter value (ISO 8601) still works", async () => {
    const qs = new JsonApiQueryBuilder<ContractArticle>()
      .filter("publishedAt", "gt", new Date("2025-01-20T00:00:00Z"))
      .page(1, 1)
      .build();
    const { doc, status } = await strictGet<List>(qs);
    expect(status).toEqual(200);
    expect(total(doc)).toEqual(3); // articles 21, 23, 25
  });
});
