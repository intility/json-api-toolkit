/**
 * Core client contract: a resource handle's reads and writes against a real toolkit-backed API, end
 * to end (query building -> fetch -> hydration -> error parsing).
 */
import { describe, it, expect } from "vite-plus/test";

import { Article, Author } from "../../../samples/ContractApi/api-types.gen.ts";
import { createJsonApiClient, JsonApiRequestError } from "../src/index.ts";
import {
  BASE_URL,
  type ContractArticle,
  PUBLISHED_ARTICLES,
  STRICT_BASE_URL,
  TOTAL_ARTICLES,
} from "./helpers.ts";

const articles = createJsonApiClient({ baseUrl: BASE_URL }).resource<ContractArticle>("articles");

describe("list", () => {
  it("hydrates data and returns pagination", async () => {
    const { data, pagination } = await articles.list((q) => q.filter("published", true).page(1, 5));
    expect(data.length).toEqual(5);
    expect(pagination?.totalResources).toEqual(PUBLISHED_ARTICLES);
    expect(data[0].title).toEqual("Article 01");
  });

  it("accepts a pre-built query string for interop", async () => {
    const { data, pagination } = await articles.list({
      params: "page%5Bsize%5D=1",
    });
    expect(data.length).toEqual(1);
    expect(pagination?.totalResources).toEqual(TOTAL_ARTICLES);
  });

  it("unpaginated request has no pagination", async () => {
    const { data, pagination } = await articles.list();
    expect(data.length).toEqual(TOTAL_ARTICLES);
    expect(pagination).toEqual(undefined);
  });
});

describe("get", () => {
  it("hydrates an included relationship", async () => {
    const article = await articles.get(1, (q) => q.include("author"));
    expect(article.id).toEqual("1");
    expect(article.author.name).toEqual("Astrid Berg");
  });

  it("throws JsonApiRequestError with the status", async () => {
    const error = (await (() => articles.get(999999))().catch(
      (e: unknown) => e,
    )) as JsonApiRequestError;
    expect(error).toBeInstanceOf(JsonApiRequestError);
    expect(error.status).toEqual(404);
  });
});

describe("generated descriptors (strict instance)", () => {
  // UseResourceAttributeTypeNames is on here, so included resources carry
  // the [JsonApiResource] type name and match their descriptor.
  const generated = createJsonApiClient({
    baseUrl: STRICT_BASE_URL,
    resources: [Author],
  }).resource(Article);

  it("null-stripped attributes come back as null", async () => {
    const article = await generated.get(2); // even id: publishedAt is null
    expect(article.publishedAt).toEqual(null);
    expect(article.body).toEqual("Body of article 2");
  });

  it("un-included relationships are null / []", async () => {
    const article = await generated.get(2);
    expect(article.author).toEqual(null);
    expect(article.comments).toEqual([]);
  });

  it("included resources are filled from their descriptor", async () => {
    const article = await generated.get(2, (q) => q.include("author"));
    expect(article.author?.name).toEqual("Bjarne Moen");
    expect(article.author?.email).toEqual(null); // stripped on the wire
  });
});

describe("writes", () => {
  it("post, patch, delete round trip", async () => {
    const created = await articles.post({
      title: "Client contract test article",
      published: false,
      authorId: 2,
      tags: ["contract-client"],
    });
    expect(created.title).toEqual("Client contract test article");
    expect(created.id).toBeTruthy();

    const updated = await articles.patch(created.id, { viewCount: 7 });
    expect(updated.viewCount).toEqual(7);
    expect(updated.title).toEqual("Client contract test article");

    await articles.delete(created.id);
    await expect((() => articles.get(created.id))()).rejects.toThrow(JsonApiRequestError);
  });

  it("validation failure surfaces via hasCode and fieldErrors", async () => {
    const error = (await (() => articles.post({ body: "no title" }))().catch(
      (e: unknown) => e,
    )) as JsonApiRequestError;
    expect(error).toBeInstanceOf(JsonApiRequestError);
    expect(error.hasCode("REQUIRED_FIELD_MISSING")).toEqual(true);
    expect(Object.keys(error.fieldErrors())).toEqual(["title"]);
  });
});
