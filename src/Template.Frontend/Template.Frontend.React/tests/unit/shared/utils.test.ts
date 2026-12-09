import { afterEach, describe, expect, it } from "vitest";

import { createQueryClient } from "@/shared/api/queryClient";
import { readCsrfTokenFromDocument } from "@/shared/utils/csrf";

afterEach(() => {
  document.cookie = "tg_csrf_token=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/";
});

describe("csrf util", () => {
  it("returns empty when cookie is absent", () => {
    expect(readCsrfTokenFromDocument()).toBe("");
  });

  it("reads the csrf cookie", () => {
    document.cookie = "other=1; path=/";
    document.cookie = "tg_csrf_token=abc; path=/";
    expect(readCsrfTokenFromDocument()).toBe("abc");
  });
});

describe("createQueryClient", () => {
  it("applies default query options", () => {
    const options = createQueryClient().getDefaultOptions().queries;
    expect(options?.staleTime).toBe(60_000);
    expect(options?.refetchOnWindowFocus).toBe(false);
  });
});
