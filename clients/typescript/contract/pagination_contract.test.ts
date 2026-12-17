/**
 * Pagination contract: clamping in default mode, hard errors in strict mode, and the broken
 * pagination links that must never be followed.
 */
import { describe, it, expect } from "vite-plus/test";

import {
  BASE_URL,
  type Errors,
  getDoc,
  type List,
  PUBLISHED_ARTICLES,
  STRICT_BASE_URL,
  total,
  TOTAL_ARTICLES,
} from "./helpers.ts";

describe("default pagination", () => {
  it("WART: no page params returns the entire collection, unpaginated", async () => {
    const { doc } = await getDoc<List>("articles");
    expect(doc.data.length).toEqual(TOTAL_ARTICLES);
    expect(doc.meta).toEqual(undefined); // no pagination meta at all
    expect(Object.keys(doc.links ?? {})).toEqual(["self"]); // no first/last/next
  });

  it("any page param triggers pagination with DefaultPageSize 10", async () => {
    const { doc } = await getDoc<List>("articles?page%5Bnumber%5D=1");
    expect(doc.data.length).toEqual(10);
    expect(doc.meta?.pagination).toEqual({
      totalResources: TOTAL_ARTICLES,
      totalPages: 3,
      currentPage: 1,
      pageSize: 10,
    });
  });

  it("WART: page 0 and negative pages clamp to page 1", async () => {
    const { doc } = await getDoc<List>("articles?page%5Bnumber%5D=0");
    expect(doc.meta?.pagination?.currentPage).toEqual(1);
    const { doc: neg } = await getDoc<List>("articles?page%5Bnumber%5D=-5");
    expect(neg.meta?.pagination?.currentPage).toEqual(1);
  });

  it("WART: overflowing page numbers clamp to the last page", async () => {
    const { doc, status } = await getDoc<List>("articles?page%5Bnumber%5D=999");
    expect(status).toEqual(200);
    expect(doc.meta?.pagination?.currentPage).toEqual(3);
    expect(doc.data[0].id).toEqual("21");
  });

  it("WART: oversized page size clamps to MaxPageSize (100)", async () => {
    const { doc } = await getDoc<List>("articles?page%5Bsize%5D=1000");
    expect(doc.meta?.pagination?.pageSize).toEqual(100);
  });
});

describe("pagination links", () => {
  it("self link preserves the full query string", async () => {
    const path = "articles?filter%5Bpublished%5D=true&page%5Bsize%5D=2";
    const { doc } = await getDoc<List>(path);
    expect(doc.links?.self).toEqual(`${BASE_URL}/${path}`);
  });

  it("WART: first/last/prev/next drop filter, sort, include and fields", async () => {
    const { doc } = await getDoc<List>(
      "articles?filter%5Bpublished%5D=true&sort=-viewCount&page%5Bsize%5D=2",
    );
    // links are rebuilt from the bare path with unencoded brackets
    expect(doc.links?.next).toEqual(`${BASE_URL}/articles?page[number]=2&page[size]=2`);
    expect(doc.links?.last).toEqual(`${BASE_URL}/articles?page[number]=7&page[size]=2`);
    expect(doc.links?.next?.includes("filter")).toBe(false);

    // following next therefore returns UNFILTERED, UNSORTED data
    const next = new URL(doc.links?.next ?? "");
    const { doc: page2 } = await getDoc<List>(`articles${next.search}`);
    expect(total(page2)).toEqual(TOTAL_ARTICLES);
  });
});

describe("strict pagination (StrictPagination = true)", () => {
  it("valid pages behave like default mode", async () => {
    const { doc, status } = await getDoc<List>("articles?page%5Bnumber%5D=2", STRICT_BASE_URL);
    expect(status).toEqual(200);
    expect(doc.meta?.pagination?.currentPage).toEqual(2);
  });

  it("overflowing page number is 404 INVALID_PAGE_NUMBER", async () => {
    const { doc, status } = await getDoc<Errors>("articles?page%5Bnumber%5D=999", STRICT_BASE_URL);
    expect(status).toEqual(404);
    expect(doc.errors[0].code).toEqual("INVALID_PAGE_NUMBER");
    expect(doc.errors[0].source).toEqual({ parameter: "page[number]" });
    expect(doc.errors[0].meta).toEqual({
      value: 999,
      totalPages: 3,
      totalResources: TOTAL_ARTICLES,
    });
  });

  it("page 0 is 400 INVALID_PAGE_NUMBER (not clamped)", async () => {
    const { doc, status } = await getDoc<Errors>("articles?page%5Bnumber%5D=0", STRICT_BASE_URL);
    expect(status).toEqual(400);
    expect(doc.errors[0].code).toEqual("INVALID_PAGE_NUMBER");
  });

  it("oversized page size is 400 PAGE_SIZE_EXCEEDED (not clamped)", async () => {
    const { doc, status } = await getDoc<Errors>("articles?page%5Bsize%5D=1000", STRICT_BASE_URL);
    expect(status).toEqual(400);
    expect(doc.errors[0].code).toEqual("PAGE_SIZE_EXCEEDED");
    expect(doc.errors[0].meta?.max === 100).toBeTruthy();
  });
});

describe("pagination links with PreserveQueryInPaginationLinks (opt-in, strict instance)", () => {
  it("links keep the query, only page params change", async () => {
    const { doc } = await getDoc<List>(
      "articles?filter%5Bpublished%5D=true&sort=-viewCount&page%5Bsize%5D=2",
      STRICT_BASE_URL,
    );
    // keys are re-encoded by the link builder (%5B/%5D)
    expect(doc.links?.next).toEqual(
      `${STRICT_BASE_URL}/articles` +
        "?filter%5Bpublished%5D=true&sort=-viewCount&page%5Bnumber%5D=2&page%5Bsize%5D=2",
    );

    // following next keeps the filtered, sorted result set
    const next = new URL(doc.links?.next ?? "");
    const { doc: page2 } = await getDoc<List>(`articles${next.search}`, STRICT_BASE_URL);
    expect(total(page2)).toEqual(PUBLISHED_ARTICLES);
    expect(page2.data[0].id).toEqual("21"); // -viewCount page 2: 21, 19
  });
});
