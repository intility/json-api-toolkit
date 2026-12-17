/**
 * Document shape and hydration contract: resource objects, includes, sparse fieldsets,
 * null-stripping.
 */
import { describe, it, expect } from "vite-plus/test";

import { Article } from "../../../samples/ContractApi/api-types.gen.ts";
import { hydrateResponse, JsonApiQueryBuilder } from "../src/index.ts";
import { type ContractArticle, getDoc, type List, type Single } from "./helpers.ts";

describe("document shape", () => {
  it("primary resources use the controller type string", async () => {
    const { status, doc } = await getDoc<Single>("articles/3");
    expect(status).toEqual(200);
    expect(doc.data.type).toEqual("articles");
    expect(doc.data.id).toEqual("3"); // ids are strings on the wire
    expect(doc.data.links?.self?.endsWith("/articles/3")).toEqual(true);
  });

  it("attributes: camelCase, ISO dates, FK ids leak as attributes", async () => {
    const { doc } = await getDoc<Single>("articles/3");
    expect(doc.data.attributes.title).toEqual("Article 03");
    expect(doc.data.attributes.publishedAt).toEqual("2025-01-03T12:00:00Z");
    expect(doc.data.attributes.viewCount).toEqual(30);
    // The CLR foreign key property is serialized as a plain attribute
    expect(doc.data.attributes.authorId).toEqual(3);
  });

  it("primitive collections are attributes (JSON column detection)", async () => {
    const { doc } = await getDoc<Single>("articles/3");
    expect(doc.data.attributes.tags).toEqual(["tech", "news"]);
    // empty collections serialize as [], not stripped
    const { doc: doc23 } = await getDoc<Single>("articles/23");
    expect(doc23.data.attributes.tags).toEqual([]);
  });

  it("null attributes are stripped from responses", async () => {
    // article 25: body is null; publishedAt is set (odd id)
    const { doc } = await getDoc<Single>("articles/25");
    expect("body" in doc.data.attributes).toBe(false);
    // article 2: publishedAt is null (even id)
    const { doc: doc2 } = await getDoc<Single>("articles/2");
    expect("publishedAt" in doc2.data.attributes).toBe(false);
    expect(doc2.data.attributes.published).toEqual(false);
    // authors/2 has null email
    const { doc: author } = await getDoc<Single>("authors/2");
    expect(author.data.attributes).toEqual({ name: "Bjarne Moen" });
  });

  it("included resources use the camelCased CLR class name, not the controller type", async () => {
    const { doc } = await getDoc<Single>("articles/3?include=author");
    expect(doc.data.type).toEqual("articles");
    expect(doc.data.relationships?.author.data).toEqual({
      id: "3",
      type: "author",
    });
    expect(doc.included?.length).toEqual(1);
    expect(doc.included?.[0].type).toEqual("author"); // singular CLR name
    expect(doc.included?.[0].attributes.name).toEqual("Carmen Diaz");
  });

  it("nested include drops ALL relationship linkage from primary data", async () => {
    // include=comments.author: included is populated, but data has no
    // relationships object at all, so the linkage is unrecoverable.
    const { doc } = await getDoc<Single>("articles/3?include=comments.author");
    expect("relationships" in doc.data).toBe(false);
    const includedTypes = doc.included?.map((r) => r.type).sort();
    expect(includedTypes).toEqual(["author", "author", "comment", "comment"]);
    // included comments DO carry their own relationships
    const comment = doc.included?.find((r) => r.type === "comment");
    const authorRef = comment?.relationships?.author.data;
    expect(authorRef && !Array.isArray(authorRef) && authorRef.type === "author").toBeTruthy();
    // same on collections
    const { doc: list } = await getDoc<List>("articles?include=comments.author&page%5Bsize%5D=2");
    expect("relationships" in list.data[0]).toBe(false);
  });
});

describe("sparse fieldsets", () => {
  it("fields[type] works for the primary resource via the builder", async () => {
    const qs = new JsonApiQueryBuilder<ContractArticle>()
      .fields(Article, ["title", "publishedAt"])
      .page(1, 2)
      .build();
    const { doc } = await getDoc<List>(`articles?${qs}`);
    expect(Object.keys(doc.data[0].attributes)).toEqual(["title", "publishedAt"]);
  });

  it("included resources need the CLR-derived type name, not the wire type", async () => {
    // fields[author] (CLR name) trims the included author...
    const { doc } = await getDoc<Single>("articles/3?include=author&fields%5Bauthor%5D=name");
    expect(Object.keys(doc.included?.[0].attributes ?? {})).toEqual(["name"]);
    // ...fields[authors] (what a JSON:API client would guess) does nothing
    const { doc: doc2 } = await getDoc<Single>(
      "articles/3?include=author&fields%5Bauthors%5D=name",
    );
    expect(Object.keys(doc2.included?.[0].attributes ?? {}).length > 1).toBeTruthy();
  });

  it("id and type are always present regardless of fieldset", async () => {
    const { doc } = await getDoc<List>("articles?fields%5Barticles%5D=title&page%5Bsize%5D=1");
    expect(doc.data[0].id).toEqual("1");
    expect(doc.data[0].type).toEqual("articles");
  });
});

describe("hydration", () => {
  it("single-level include hydrates to a flat nested object", async () => {
    const { doc } = await getDoc<Single>("articles/3?include=author");
    const { data } = hydrateResponse<ContractArticle>(doc);
    expect(data.title).toEqual("Article 03");
    expect(data.author.name).toEqual("Carmen Diaz");
    expect("type" in data).toBe(false);
    // WART: un-included relationships are absent from the wire entirely,
    // so the hydrator cannot emit [] or null for them without a resource
    // descriptor (arity is not on the wire)
    expect(data.comments).toEqual(undefined);
  });

  it("nested include hydrates to NOTHING because linkage is missing", async () => {
    const { doc } = await getDoc<Single>("articles/3?include=comments.author");
    const { data } = hydrateResponse<ContractArticle>(doc);
    // included has 4 resources, but without data.relationships the
    // hydrator cannot attach any of them
    expect(data.comments).toEqual(undefined);
    expect(data.author).toEqual(undefined);
  });

  it("collection hydration returns data and pagination", async () => {
    const { doc } = await getDoc<List>("articles?include=author&page%5Bsize%5D=2");
    const { data, pagination } = hydrateResponse<ContractArticle>(doc);
    expect(data.length).toEqual(2);
    expect(data[0].author.name).toEqual("Astrid Berg");
    expect(pagination?.totalResources).toEqual(25);
  });
});
