/**
 * Write contract: the backend has no JSON:API request deserializer. Bodies are plain camelCase
 * DTOs, but the Content-Type must still be application/vnd.api+json. Responses come back as
 * JSON:API documents.
 *
 * Runs last (alphabetically) and cleans up after itself so the read contract keeps seeing the
 * pristine seed.
 */
import { describe, it, expect } from "vite-plus/test";

import { type Errors, getDoc, request, type Single } from "./helpers.ts";

describe("write path", () => {
  let createdId = "";

  it("POST plain DTO returns 201 + Location + JSON:API document", async () => {
    const { doc, status, headers } = await request<Single>("POST", "articles", {
      body: {
        title: "Contract test article",
        body: "Written by the contract suite",
        published: true,
        publishedAt: "2025-03-01T09:00:00Z",
        authorId: 2,
        tags: ["contract"],
      },
    });
    expect(status).toEqual(201);
    createdId = doc.data.id;
    expect(headers.get("location")?.endsWith(`/articles/${createdId}`)).toBeTruthy();
    expect(doc.data.type).toEqual("articles");
    expect(doc.data.attributes.title).toEqual("Contract test article");
    expect(doc.data.attributes.tags).toEqual(["contract"]);
    expect(doc.data.attributes.viewCount).toEqual(0);
    expect(doc.data.attributes.authorId).toEqual(2);
  });

  it("POST without required field is 400 REQUIRED_FIELD_MISSING", async () => {
    const { doc, status } = await request<Errors>("POST", "articles", {
      body: { body: "no title here" },
    });
    expect(status).toEqual(400);
    expect(doc.errors[0].code).toEqual("REQUIRED_FIELD_MISSING");
    expect(doc.errors[0].source).toEqual({ pointer: "/data/attributes/title" });
    expect(doc.errors[0].meta).toEqual({ field: "title" });
  });

  it("PATCH applies partial updates, other fields untouched", async () => {
    const { doc, status } = await request<Single>("PATCH", `articles/${createdId}`, {
      body: { viewCount: 5 },
    });
    expect(status).toEqual(200);
    expect(doc.data.attributes.viewCount).toEqual(5);
    expect(doc.data.attributes.title).toEqual("Contract test article");
    expect(doc.data.attributes.published).toEqual(true);
  });

  it("PATCH on a missing resource is 404 RESOURCE_NOT_FOUND", async () => {
    const { doc, status } = await request<Errors>("PATCH", "articles/999999", {
      body: { title: "nope" },
    });
    expect(status).toEqual(404);
    expect(doc.errors[0].code).toEqual("RESOURCE_NOT_FOUND");
  });

  it("DELETE returns 204 with an empty body", async () => {
    const { doc, status } = await request("DELETE", `articles/${createdId}`);
    expect(status).toEqual(204);
    expect(doc).toEqual(null);
    const { status: after } = await getDoc(`articles/${createdId}`);
    expect(after).toEqual(404);
  });
});
