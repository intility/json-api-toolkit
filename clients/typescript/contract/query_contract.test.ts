/**
 * Filter and sort contract: what the current query builder emits and what the backend actually does
 * with it, including the silent drops the v1 redesign exists to eliminate.
 */
import { describe, it, expect } from "vite-plus/test";

import { JsonApiQueryBuilder } from "../src/index.ts";
import {
  type ContractArticle,
  getDoc,
  type List,
  PUBLISHED_ARTICLES,
  total,
  TOTAL_ARTICLES,
  UNPUBLISHED_ARTICLES,
} from "./helpers.ts";

function list(qb: JsonApiQueryBuilder<ContractArticle>) {
  return getDoc<List>(`articles?${qb.page(1, 1).fields("articles", ["title"]).build()}`);
}

describe("simple filters", () => {
  it("2-arg filter is implicit eq", async () => {
    const { doc } = await list(
      new JsonApiQueryBuilder<ContractArticle>().filter("published", true),
    );
    expect(total(doc)).toEqual(PUBLISHED_ARTICLES);
  });

  it("like means contains, no wildcards needed", async () => {
    // matches "Article 10".."Article 19" but not "Article 01"
    const { doc } = await list(
      new JsonApiQueryBuilder<ContractArticle>().filter("title", "like", "Article 1"),
    );
    expect(total(doc)).toEqual(10);
  });

  it("in joins array values with commas", async () => {
    const { doc } = await list(
      new JsonApiQueryBuilder<ContractArticle>().filter("viewCount", "in", [10, 30, 50]),
    );
    expect(total(doc)).toEqual(3);
  });

  it("gt on an ISO date string works", async () => {
    const { doc } = await list(
      new JsonApiQueryBuilder<ContractArticle>().filter(
        "publishedAt",
        "gt",
        "2025-01-20T00:00:00Z",
      ),
    );
    expect(total(doc)).toEqual(3); // articles 21, 23, 25
  });

  it("filterNull() emits filter[field][isnull]", async () => {
    const { doc } = await list(
      new JsonApiQueryBuilder<ContractArticle>().filterNull("publishedAt"),
    );
    expect(total(doc)).toEqual(UNPUBLISHED_ARTICLES);
  });

  it("WART: 2-arg isnull serializes the operator as the value and blows up", async () => {
    // filter[publishedAt]=isnull -> unconvertible DateTime -> 500.
    // TypeScript cannot reject "isnull" here without also rejecting every
    // other free-form string value passed to the 2-arg form; use
    // filterNull() instead.
    const qb = new JsonApiQueryBuilder<ContractArticle>().filter("publishedAt", "isnull");
    expect(qb.build()).toEqual("filter%5BpublishedAt%5D=isnull");
    const { status } = await getDoc(`articles?${qb.build()}`);
    expect(status).toEqual(500);
  });

  it("a Date value serializes to ISO 8601 and works, same as an ISO string", async () => {
    const { doc } = await list(
      new JsonApiQueryBuilder<ContractArticle>().filter(
        "publishedAt",
        "gt",
        new Date("2025-01-20T00:00:00Z"),
      ),
    );
    expect(total(doc)).toEqual(3); // articles 21, 23, 25, same as the ISO-string test above
  });

  it("WART: unknown filter fields are silently ignored", async () => {
    const { doc, status } = await getDoc<List>("articles?filter%5Bbogus%5D=x&page%5Bsize%5D=1");
    expect(status).toEqual(200);
    expect(total(doc)).toEqual(TOTAL_ARTICLES);
  });
});

describe("filter groups", () => {
  it("or group applies one level of OR", async () => {
    const { doc } = await list(
      new JsonApiQueryBuilder<ContractArticle>().or((b) =>
        b.filter("viewCount", "gt", 230).filter("title", "like", "Article 01"),
      ),
    );
    expect(total(doc)).toEqual(3); // 24, 25 by viewCount + 01 by title
  });

  it("not group means NOT(a AND b)", async () => {
    const { doc } = await list(
      new JsonApiQueryBuilder<ContractArticle>().not((b) =>
        b.filter("published", "eq", true).filter("viewCount", "gt", 100),
      ),
    );
    // excludes published articles with viewCount > 100: 11,13,...,25 -> 8 articles
    expect(total(doc)).toEqual(TOTAL_ARTICLES - 8);
  });

  it("WART: and group serializes to filter[and] and is silently dropped", async () => {
    // The builder can no longer construct filter[and] at all (removed,
    // see DESIGN.md); hand-build the wire shape to prove the backend
    // still silently drops it if some other caller sends it.
    const params = new URLSearchParams({
      "filter[and][0][published]": "false",
      "page[size]": "1",
      "fields[articles]": "title",
    });
    const { doc, status } = await getDoc<List>(`articles?${params}`);
    expect(status).toEqual(200);
    expect(total(doc)).toEqual(TOTAL_ARTICLES); // filter had no effect
  });

  it("WART: nested groups are silently dropped, siblings still apply", async () => {
    // The builder can no longer construct nesting at all (compile error,
    // see DESIGN.md); hand-build the wire shape to prove the backend
    // still silently drops it if some other caller sends it.
    const params = new URLSearchParams({
      "filter[or][0][title]": "Article 01",
      "filter[or][1][and][0][published]": "true",
      "page[size]": "1",
      "fields[articles]": "title",
    });
    const { doc } = await getDoc<List>(`articles?${params}`);
    // nested and-branch vanishes; only title=Article 01 remains in the OR
    expect(total(doc)).toEqual(1);
  });
});

describe("dot-path filters", () => {
  it("filter through a to-one relationship works with include", async () => {
    const qs = new JsonApiQueryBuilder<ContractArticle>()
      .filter("author.name", "like", "Astrid")
      .include("author")
      .page(1, 1)
      .build();
    const { doc } = await getDoc<List>(`articles?${qs}`);
    expect(total(doc)).toEqual(9); // seed: authors round-robin, Astrid owns 9
    expect(doc.included?.[0].attributes.name).toEqual("Astrid Berg");
  });

  it("dot-path filter also applies WITHOUT include", async () => {
    const { doc } = await list(
      new JsonApiQueryBuilder<ContractArticle>().filter("author.name", "like", "Astrid"),
    );
    expect(total(doc)).toEqual(9);
  });

  it("deep dot-path filter through a to-many relationship (Any())", async () => {
    // "comments.author.name": articles.comments (to-many) .author (to-one)
    // .name. Two dots, only reachable through the type's escape hatch
    // (DeepAttributeKeys) since it goes through a to-many relationship.
    const { doc } = await list(
      new JsonApiQueryBuilder<ContractArticle>().filter("comments.author.name", "like", "Astrid"),
    );
    expect(total(doc)).toEqual(7); // seed: 7 articles have a comment by Astrid
  });
});

describe("included-relationship filters (filterIncluded)", () => {
  it("trims a to-many relationship's included entries, primary resources unaffected", async () => {
    const qs = new JsonApiQueryBuilder<ContractArticle>()
      .filterIncluded("comments", "text", "like", "Comment 1")
      .include("comments")
      .page(1, 3)
      .build();
    const { doc } = await getDoc<List>(`articles?${qs}`);
    expect(total(doc)).toEqual(TOTAL_ARTICLES); // filter never touches `data`
    const texts = doc.included?.map((r) => r.attributes.text);
    expect(texts?.length).toEqual(3); // one matching comment per article
    expect(texts?.every((t) => String(t).includes("Comment 1"))).toEqual(true);
  });

  it("WART: filterIncluded() on a to-one relationship has no effect", async () => {
    const qs = new JsonApiQueryBuilder<ContractArticle>()
      .filterIncluded("author", "name", "like", "Astrid")
      .include("author")
      .page(1, 3)
      .build();
    const { doc } = await getDoc<List>(`articles?${qs}`);
    const names = new Set(doc.included?.map((r) => r.attributes.name));
    // every author still comes back, not just Astrid's; EF's filtered
    // include only applies to collection navigations, not to-one refs.
    expect(names.size > 1).toEqual(true);
  });
});

describe("sorting", () => {
  it("descending sort with - prefix", async () => {
    const { doc } = await list(new JsonApiQueryBuilder<ContractArticle>().sort("-viewCount"));
    expect(doc.data[0].id).toEqual("25");
  });

  it("multi-field sort", async () => {
    const { doc } = await list(
      new JsonApiQueryBuilder<ContractArticle>().sort("published", "-viewCount"),
    );
    // unpublished (false) first, highest viewCount among them: article 24
    expect(doc.data[0].id).toEqual("24");
  });

  it("WART: dot-path sort is silently ignored", async () => {
    // The builder can no longer construct this at all (sort() is
    // restricted to DirectAttributeKeys<T>, see DESIGN.md); hand-build
    // the wire shape to prove the backend still silently ignores it if
    // some other caller sends it.
    const params = new URLSearchParams({
      sort: "author.name",
      "page[size]": "1",
      "fields[articles]": "title",
    });
    const { doc, status } = await getDoc<List>(`articles?${params}`);
    expect(status).toEqual(200);
    expect(doc.data[0].id).toEqual("1"); // insertion order, sort had no effect
  });
});
