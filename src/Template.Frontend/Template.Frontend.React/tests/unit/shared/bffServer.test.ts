// @vitest-environment node
import { NextRequest, NextResponse } from "next/server";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { callBackend, readJsonSafe } from "@/shared/bff/server/backendClient";
import {
  applyTokenCookies,
  assertCsrfToken,
  clearAuthCookies,
  ensureCsrfCookie,
  getTokenCookies,
} from "@/shared/bff/server/cookies";
import { getBackendApiBaseUrl } from "@/shared/bff/server/env";
import { callBackendAuthorized, toProxyResponse } from "@/shared/bff/server/proxyAuth";
import { authCookieNames } from "@/shared/bff/cookies";
import { getClientEnv } from "@/shared/utils/env";

function makeRequest(cookies: Record<string, string> = {}, headers: Record<string, string> = {}) {
  const cookieHeader = Object.entries(cookies)
    .map(([k, v]) => `${k}=${v}`)
    .join("; ");
  return new NextRequest("http://localhost/api/x", {
    headers: { ...(cookieHeader ? { cookie: cookieHeader } : {}), ...headers },
  });
}

afterEach(() => {
  vi.unstubAllEnvs();
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe("env", () => {
  it("prefers API_BASE_URL, falls back to public url, and throws when missing", () => {
    vi.stubEnv("API_BASE_URL", "http://server");
    expect(getBackendApiBaseUrl()).toBe("http://server");

    vi.stubEnv("API_BASE_URL", " ");
    vi.stubEnv("NEXT_PUBLIC_API_BASE_URL", "http://public");
    expect(getBackendApiBaseUrl()).toBe("http://public");

    vi.stubEnv("NEXT_PUBLIC_API_BASE_URL", "");
    expect(() => getBackendApiBaseUrl()).toThrow(/NEXT_PUBLIC_API_BASE_URL/);
    expect(() => getClientEnv()).toThrow(/NEXT_PUBLIC_API_BASE_URL/);
  });

  it("returns client env", () => {
    vi.stubEnv("NEXT_PUBLIC_API_BASE_URL", "http://api");
    expect(getClientEnv()).toEqual({ apiBaseUrl: "http://api" });
  });
});

describe("backendClient", () => {
  beforeEach(() => {
    vi.stubEnv("API_BASE_URL", "http://backend.test");
  });

  it("calls fetch with json header and no-store", async () => {
    const fetchMock = vi.fn().mockResolvedValue(new Response("ok"));
    vi.stubGlobal("fetch", fetchMock);

    await callBackend("/a", { method: "POST", headers: { x: "1" } });

    const [url, init] = fetchMock.mock.calls[0];
    expect(url).toBe("http://backend.test/a");
    expect(init.cache).toBe("no-store");
    expect(init.headers).toEqual({ "content-type": "application/json", x: "1" });
    expect(init.dispatcher).toBeUndefined();
  });

  it("keeps explicit cache setting", async () => {
    const fetchMock = vi.fn().mockResolvedValue(new Response("ok"));
    vi.stubGlobal("fetch", fetchMock);
    await callBackend("/a", { cache: "force-cache" });
    expect(fetchMock.mock.calls[0][1].cache).toBe("force-cache");
  });

  it("uses an insecure dispatcher for https loopback outside production", async () => {
    vi.stubEnv("API_BASE_URL", "https://localhost:5001");
    vi.stubEnv("NODE_ENV", "development");
    const fetchMock = vi.fn().mockResolvedValue(new Response("ok"));
    vi.stubGlobal("fetch", fetchMock);

    await callBackend("/a");
    await callBackend("/b");

    expect(fetchMock.mock.calls[0][1].dispatcher).toBeDefined();
    expect(fetchMock.mock.calls[1][1].dispatcher).toBe(fetchMock.mock.calls[0][1].dispatcher);
  });

  it("honors ALLOW_SELF_SIGNED_CERTS and production", async () => {
    const fetchMock = vi.fn().mockResolvedValue(new Response("ok"));
    vi.stubGlobal("fetch", fetchMock);
    vi.stubEnv("API_BASE_URL", "https://remote.example");
    vi.stubEnv("NODE_ENV", "development");

    vi.stubEnv("ALLOW_SELF_SIGNED_CERTS", "off");
    await callBackend("/a");
    expect(fetchMock.mock.calls[0][1].dispatcher).toBeUndefined();

    vi.stubEnv("ALLOW_SELF_SIGNED_CERTS", "Yes");
    await callBackend("/a");
    expect(fetchMock.mock.calls[1][1].dispatcher).toBeDefined();

    vi.stubEnv("ALLOW_SELF_SIGNED_CERTS", "");
    await callBackend("/a");
    expect(fetchMock.mock.calls[2][1].dispatcher).toBeUndefined();

    vi.stubEnv("ALLOW_SELF_SIGNED_CERTS", "true");
    vi.stubEnv("NODE_ENV", "production");
    await callBackend("/a");
    expect(fetchMock.mock.calls[3][1].dispatcher).toBeUndefined();
  });

  it("readJsonSafe returns json only for json responses", async () => {
    const json = new Response(JSON.stringify({ a: 1 }), { headers: { "content-type": "application/json" } });
    expect(await readJsonSafe(json)).toEqual({ a: 1 });
    expect(await readJsonSafe(new Response("text"))).toBeNull();
  });
});

describe("cookies", () => {
  it("ensureCsrfCookie sets only when missing", () => {
    const res = NextResponse.next();
    ensureCsrfCookie(res);
    const value = res.cookies.get(authCookieNames.csrfToken)?.value;
    expect(value).toBeTruthy();
    ensureCsrfCookie(res);
    expect(res.cookies.get(authCookieNames.csrfToken)?.value).toBe(value);
  });

  it("applyTokenCookies skips incomplete results and sets cookies otherwise", () => {
    const res = NextResponse.next();
    applyTokenCookies(res, { token: "t" } as never);
    expect(res.cookies.get(authCookieNames.accessToken)).toBeUndefined();

    const future = new Date(Date.now() + 3_600_000).toISOString();
    applyTokenCookies(res, { token: "t", refreshToken: "r", expiresAt: future } as never);
    expect(res.cookies.get(authCookieNames.accessToken)?.value).toBe("t");
    expect(res.cookies.get(authCookieNames.refreshToken)?.value).toBe("r");
  });

  it("computes max age for missing, invalid and past expiry", () => {
    for (const expiresAt of [undefined, "nope", new Date(Date.now() - 1000).toISOString()]) {
      const res = NextResponse.next();
      applyTokenCookies(res, { token: "t", refreshToken: "r", expiresAt } as never);
      expect(res.cookies.get(authCookieNames.accessToken)?.value).toBe("t");
    }
  });

  it("clears cookies and reads tokens", () => {
    const res = NextResponse.next();
    clearAuthCookies(res);
    expect(getTokenCookies(makeRequest({ [authCookieNames.accessToken]: "a", [authCookieNames.refreshToken]: "b" }))).toEqual({
      token: "a",
      refreshToken: "b",
    });
  });

  it("assertCsrfToken validates header against cookie", () => {
    expect(assertCsrfToken(makeRequest())).toBe("Invalid CSRF token");
    expect(
      assertCsrfToken(makeRequest({ [authCookieNames.csrfToken]: "x" }, { "x-csrf-token": "y" })),
    ).toBe("Invalid CSRF token");
    expect(
      assertCsrfToken(makeRequest({ [authCookieNames.csrfToken]: "x" }, { "x-csrf-token": "x" })),
    ).toBeNull();
  });
});

describe("proxyAuth", () => {
  beforeEach(() => {
    vi.stubEnv("API_BASE_URL", "http://backend.test");
  });

  it("returns the initial response when not 401, sending bearer token", async () => {
    const fetchMock = vi.fn().mockResolvedValue(new Response("ok", { status: 200 }));
    vi.stubGlobal("fetch", fetchMock);

    const result = await callBackendAuthorized(makeRequest({ [authCookieNames.accessToken]: "tok" }), "/x", {});
    expect(result.updatedTokens).toBeUndefined();
    expect(fetchMock.mock.calls[0][1].headers.authorization).toBe("Bearer tok");
  });

  it("refreshes on 401 and retries", async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(new Response("", { status: 401 }))
      .mockResolvedValueOnce(
        new Response(JSON.stringify({ token: "new", refreshToken: "nr" }), {
          headers: { "content-type": "application/json" },
        }),
      )
      .mockResolvedValueOnce(new Response("done", { status: 200 }));
    vi.stubGlobal("fetch", fetchMock);

    const result = await callBackendAuthorized(
      makeRequest({ [authCookieNames.accessToken]: "old", [authCookieNames.refreshToken]: "r" }),
      "/x",
      { headers: { a: "b" } },
    );
    expect(result.updatedTokens?.token).toBe("new");
    expect(result.response.status).toBe(200);
    expect(fetchMock.mock.calls[2][1].headers.authorization).toBe("Bearer new");
  });

  it("returns 401 when refresh is impossible or fails", async () => {
    const fetchMock = vi.fn().mockResolvedValue(new Response("", { status: 401 }));
    vi.stubGlobal("fetch", fetchMock);

    const noTokens = await callBackendAuthorized(makeRequest(), "/x", {});
    expect(noTokens.response.status).toBe(401);
    expect(fetchMock).toHaveBeenCalledTimes(1);

    const failed = await callBackendAuthorized(
      makeRequest({ [authCookieNames.accessToken]: "o", [authCookieNames.refreshToken]: "r" }),
      "/x",
      {},
    );
    expect(failed.response.status).toBe(401);
    expect(failed.updatedTokens).toBeUndefined();
  });

  it("returns 401 when refresh payload has no token", async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(new Response("", { status: 401 }))
      .mockResolvedValueOnce(new Response("plain"));
    vi.stubGlobal("fetch", fetchMock);

    const result = await callBackendAuthorized(
      makeRequest({ [authCookieNames.accessToken]: "o", [authCookieNames.refreshToken]: "r" }),
      "/x",
      {},
    );
    expect(result.response.status).toBe(401);
  });

  it("toProxyResponse strips hop-by-hop headers and applies cookies", async () => {
    const backend = new Response("body", {
      status: 200,
      headers: { "content-type": "text/plain", "keep-alive": "timeout=5", "x-custom": "1" },
    });
    const res = await toProxyResponse(backend, { token: "t", refreshToken: "r" } as never);
    expect(await res.text()).toBe("body");
    expect(res.headers.get("x-custom")).toBe("1");
    expect(res.headers.get("keep-alive")).toBeNull();
    expect(res.cookies.get(authCookieNames.accessToken)?.value).toBe("t");
  });

  it("toProxyResponse returns no body for 204", async () => {
    const res = await toProxyResponse(new Response(null, { status: 204, headers: { "x-a": "1" } }));
    expect(res.status).toBe(204);
    expect(res.headers.get("content-type")).toBeNull();
  });
});
