/**
 * Error contract: status codes, error document shapes, and which error responses carry
 * machine-readable codes (not all of them do).
 */
import { describe, it, expect } from "vite-plus/test";

import { isJsonApiErrorResponse } from "../src/index.ts";
import { type Errors, getDoc, type List, request } from "./helpers.ts";

describe("not found", () => {
  it("plain GET 404 carries RESOURCE_NOT_FOUND", async () => {
    const { doc, status } = await getDoc<Errors>("articles/999");
    expect(status).toEqual(404);
    expect(doc.errors).toEqual([
      {
        status: "404",
        code: "RESOURCE_NOT_FOUND",
        title: "Not Found",
        detail: "Resource not found",
      },
    ]);
    expect(isJsonApiErrorResponse(doc)).toBeTruthy();
  });

  it("explicit JsonApiErrors.NotFound carries RESOURCE_NOT_FOUND and meta", async () => {
    const { doc, status } = await request<Errors>("DELETE", "articles/999");
    expect(status).toEqual(404);
    expect(doc.errors[0].code).toEqual("RESOURCE_NOT_FOUND");
    expect(doc.errors[0].meta).toEqual({ resourceType: "articles", id: 999 });
  });
});

describe("include allowlisting", () => {
  it("unlisted include is 403 INCLUDE_NOT_ALLOWED with meta", async () => {
    const { doc, status } = await getDoc<Errors>("articles/3?include=bogus");
    expect(status).toEqual(403);
    expect(doc.errors[0].code).toEqual("INCLUDE_NOT_ALLOWED");
    expect(doc.errors[0].meta).toEqual({
      requestedIncludes: ["bogus"],
      forbiddenIncludes: ["bogus"],
      allowedIncludes: ["author", "comments", "comments.author"],
    });
  });

  it("empty [AllowedIncludes] forbids every include", async () => {
    const { doc, status } = await getDoc<Errors>("authors?include=articles");
    expect(status).toEqual(403);
    expect(doc.errors[0].code).toEqual("INCLUDE_NOT_ALLOWED");
    expect(doc.errors[0].meta?.allowedIncludes).toEqual([]);
  });

  it("WART: un-indexed group syntax on an allowlisted action is 403", async () => {
    // filter[or][field][op] parses as an include-filter on a relationship
    // named "or", which a non-empty allowlist then rejects
    const { doc, status } = await getDoc<Errors>(
      "articles/3?filter%5Bor%5D%5BviewCount%5D%5Bgt%5D=230",
    );
    expect(status).toEqual(403);
    expect(doc.errors[0].code).toEqual("FILTER_NOT_ALLOWED");
    expect(doc.errors[0].meta?.forbiddenFilterPaths).toEqual(["or"]);
  });

  it("indexed (builder-emitted) groups pass the allowlist and apply", async () => {
    const { doc, status } = await getDoc<List>("authors?filter%5Bor%5D%5B0%5D%5Bname%5D=x");
    expect(status).toEqual(200);
    expect(doc.data).toEqual([]);
  });
});

describe("content negotiation", () => {
  it("wrong request content type is 415 with an empty body", async () => {
    const { doc, status } = await request("POST", "articles", {
      body: { title: "x" },
      contentType: "application/json",
    });
    expect(status).toEqual(415);
    expect(doc).toEqual(null); // NOT a JSON:API error document
  });

  it("responses are served as application/vnd.api+json", async () => {
    const { headers } = await getDoc("articles/1");
    expect(headers.get("content-type")).toEqual("application/vnd.api+json; charset=utf-8");
    // error responses too
    const { headers: errHeaders, status } = await getDoc("articles/999");
    expect(status).toEqual(404);
    expect(errHeaders.get("content-type")).toEqual("application/vnd.api+json; charset=utf-8");
  });
});

describe("server errors", () => {
  it("WART: unconvertible filter values are 500, not 400", async () => {
    const { doc, status } = await getDoc<Errors>("articles?filter%5BpublishedAt%5D=isnull");
    expect(status).toEqual(500);
    expect(doc.errors[0].status).toEqual("500");
    expect(doc.errors[0].title).toEqual("Internal Server Error");
    expect("code" in doc.errors[0]).toBe(false);
  });
});
