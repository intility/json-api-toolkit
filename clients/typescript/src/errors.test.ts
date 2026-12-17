import { describe, it, expect } from "vite-plus/test";

import { isJsonApiErrorResponse, JsonApiRequestError } from "./errors.ts";
import { JsonApiErrorCodes } from "./types/errors.ts";

describe("isJsonApiErrorResponse", () => {
  it("returns true for single error", () => {
    expect(
      isJsonApiErrorResponse({
        errors: [{ status: "404", title: "Not Found" }],
      }),
    ).toEqual(true);
  });

  it("returns true for multiple errors", () => {
    expect(
      isJsonApiErrorResponse({
        errors: [
          { status: "400", detail: "Invalid field" },
          { status: "400", detail: "Missing value" },
        ],
      }),
    ).toEqual(true);
  });

  it("returns true for error with all fields", () => {
    expect(
      isJsonApiErrorResponse({
        errors: [
          {
            id: "err-1",
            status: "400",
            code: JsonApiErrorCodes.INVALID_FILTER_VALUE,
            title: "Bad Request",
            detail: "Cannot convert 'abc' to Int32",
            source: { parameter: "filter[age]" },
            meta: { field: "age", expectedType: "Int32" },
          },
        ],
      }),
    ).toEqual(true);
  });

  it("returns true for empty errors array", () => {
    expect(isJsonApiErrorResponse({ errors: [] })).toEqual(true);
  });

  it("returns false for null", () => {
    expect(isJsonApiErrorResponse(null)).toEqual(false);
  });

  it("returns false for undefined", () => {
    expect(isJsonApiErrorResponse(undefined)).toEqual(false);
  });

  it("returns false for a string", () => {
    expect(isJsonApiErrorResponse("error")).toEqual(false);
  });

  it("returns false for a number", () => {
    expect(isJsonApiErrorResponse(0)).toEqual(false);
  });

  it("returns false for a normal JSON:API data response", () => {
    expect(
      isJsonApiErrorResponse({
        data: [{ id: "1", type: "todos", attributes: { title: "test" } }],
      }),
    ).toEqual(false);
  });

  it("returns false when errors is not an array", () => {
    expect(isJsonApiErrorResponse({ errors: "not-an-array" })).toEqual(false);
  });

  it("returns false for empty object", () => {
    expect(isJsonApiErrorResponse({})).toEqual(false);
  });
});

describe("JsonApiErrorCodes", () => {
  it("contains all expected error codes", () => {
    expect(JsonApiErrorCodes.RESOURCE_NOT_FOUND).toEqual("RESOURCE_NOT_FOUND");
    expect(JsonApiErrorCodes.RESOURCE_ALREADY_EXISTS).toEqual("RESOURCE_ALREADY_EXISTS");
    expect(JsonApiErrorCodes.INVALID_FILTER_FIELD).toEqual("INVALID_FILTER_FIELD");
    expect(JsonApiErrorCodes.INVALID_FILTER_VALUE).toEqual("INVALID_FILTER_VALUE");
    expect(JsonApiErrorCodes.INCLUDE_NOT_ALLOWED).toEqual("INCLUDE_NOT_ALLOWED");
    expect(JsonApiErrorCodes.QUERY_TOO_COMPLEX).toEqual("QUERY_TOO_COMPLEX");
    expect(JsonApiErrorCodes.VALIDATION_FAILED).toEqual("VALIDATION_FAILED");
    expect(JsonApiErrorCodes.AUTHENTICATION_REQUIRED).toEqual("AUTHENTICATION_REQUIRED");
  });

  it("has 19 error codes", () => {
    expect(Object.keys(JsonApiErrorCodes).length).toEqual(19);
  });
});

describe("JsonApiRequestError", () => {
  it("message falls back to the status when no errors", () => {
    const error = new JsonApiRequestError(500, []);
    expect(error.message).toEqual("Request failed with status 500");
    expect(error.status).toEqual(500);
    expect(error.errors).toEqual([]);
  });

  it("message uses the first error title", () => {
    const error = new JsonApiRequestError(404, [{ status: "404", title: "Not Found" }]);
    expect(error.message).toEqual("Not Found");
  });

  it("message prefers detail over title when both exist", () => {
    const error = new JsonApiRequestError(404, [
      { status: "404", title: "Not Found", detail: "Todo 7 does not exist" },
    ]);
    expect(error.message).toEqual("Todo 7 does not exist");
  });

  it("hasCode matches any error with that code", () => {
    const error = new JsonApiRequestError(400, [
      { code: JsonApiErrorCodes.VALIDATION_FAILED },
      { code: JsonApiErrorCodes.REQUIRED_FIELD_MISSING },
    ]);
    expect(error.hasCode(JsonApiErrorCodes.VALIDATION_FAILED)).toEqual(true);
    expect(error.hasCode(JsonApiErrorCodes.RESOURCE_NOT_FOUND)).toEqual(false);
  });

  it("fieldErrors groups by the pointer's last segment", () => {
    const error = new JsonApiRequestError(400, [
      {
        code: JsonApiErrorCodes.VALIDATION_FAILED,
        source: { pointer: "/data/attributes/email" },
      },
      {
        code: JsonApiErrorCodes.REQUIRED_FIELD_MISSING,
        source: { pointer: "/data/attributes/email" },
      },
      {
        code: JsonApiErrorCodes.REQUIRED_FIELD_MISSING,
        source: { pointer: "/data/attributes/title" },
      },
      { code: JsonApiErrorCodes.AUTHENTICATION_REQUIRED }, // no pointer
    ]);
    const fields = error.fieldErrors();
    expect(Object.keys(fields).sort()).toEqual(["email", "title"]);
    expect(fields.email.length).toEqual(2);
    expect(fields.title.length).toEqual(1);
  });
});
