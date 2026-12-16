// @vitest-environment node
import { NextRequest, NextResponse } from "next/server";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("@/shared/bff/server/backendClient", () => ({
  callBackend: vi.fn(),
  readJsonSafe: vi.fn(),
}));
vi.mock("@/shared/bff/server/proxyAuth", () => ({
  callBackendAuthorized: vi.fn(),
  toProxyResponse: vi.fn(),
}));

import { POST as login } from "../../../../app/api/bff/auth/login/route";
import { POST as register } from "../../../../app/api/bff/auth/register/route";
import { POST as logout } from "../../../../app/api/bff/auth/logout/route";
import { POST as refresh } from "../../../../app/api/bff/auth/refresh/route";
import { GET as userinfo } from "../../../../app/api/bff/auth/userinfo/route";
import { GET as statusGet, POST as statusPost } from "../../../../app/api/bff/status/route";
import { DELETE, GET as byIdGet, PUT } from "../../../../app/api/bff/status/[id]/route";
import { callBackend, readJsonSafe } from "@/shared/bff/server/backendClient";
import { callBackendAuthorized, toProxyResponse } from "@/shared/bff/server/proxyAuth";

const callBackendMock = vi.mocked(callBackend);
const readJsonMock = vi.mocked(readJsonSafe);
const authorizedMock = vi.mocked(callBackendAuthorized);
const proxyMock = vi.mocked(toProxyResponse);

function req(method: string, opts: { cookies?: string; csrf?: boolean; body?: unknown } = {}) {
  const headers: Record<string, string> = {};
  const cookies = [opts.cookies, opts.csrf ? "tg_csrf_token=c" : ""].filter(Boolean).join("; ");
  if (cookies) headers.cookie = cookies;
  if (opts.csrf) headers["x-csrf-token"] = "c";
  return new NextRequest("http://localhost/api/bff/x", {
    method,
    headers,
    body: opts.body === undefined ? undefined : JSON.stringify(opts.body),
  });
}

const ok = (status = 200, text = "") => new Response(text || null, { status });

beforeEach(() => {
  vi.clearAllMocks();
  proxyMock.mockImplementation(async () => new NextResponse("proxied", { status: 200 }));
});
afterEach(() => vi.restoreAllMocks());

describe("auth/register", () => {
  it("rejects missing csrf", async () => {
    expect((await register(req("POST", { body: {} })))).toBeDefined();
    expect((await register(req("POST", { body: {} }))).status).toBe(403);
  });

  it("forwards registration payload and readable backend responses", async () => {
    callBackendMock.mockResolvedValueOnce(new Response("{}", { status: 201, headers: { "content-type": "application/json" } }));
    const res = await register(req("POST", { csrf: true, body: {
      userIdentifier: "ada@example.com",
      firstName: "Ada",
      lastName: "Lovelace",
      email: "ada@example.com",
      password: "synthetic",
    } }));
    expect(res.status).toBe(201);
    expect(callBackendMock.mock.calls[0][0]).toBe("/auth/register");
    expect(res.cookies.get("tg_access_token")).toBeUndefined();
    expect(res.cookies.get("tg_refresh_token")).toBeUndefined();
  });

  it("forwards backend conflict and returns safe fallback for unreadable responses", async () => {
    callBackendMock.mockResolvedValueOnce(new Response(
      JSON.stringify({ isSuccessful: false, errors: [{ key: "email", message: "Email is already registered" }] }),
      { status: 409, headers: { "content-type": "application/json" } },
    ));
    expect((await register(req("POST", { csrf: true, body: {} }))).status).toBe(409);

    callBackendMock.mockRejectedValueOnce(new Error("network"));
    const unavailable = await register(req("POST", { csrf: true, body: {} }));
    expect(unavailable.status).toBe(502);
    expect(await unavailable.json()).toEqual({
      message: "Registration could not be completed. Please try again later.",
    });
  });
});

describe("auth/login", () => {
  it("forwards backend failure", async () => {
    callBackendMock.mockResolvedValueOnce(new Response("bad", { status: 400 }));
    const res = await login(req("POST", { body: {} }));
    expect(res.status).toBe(400);
    expect(await res.text()).toBe("bad");
  });

  it("returns 502 for invalid token payload", async () => {
    callBackendMock.mockResolvedValueOnce(ok());
    readJsonMock.mockResolvedValueOnce(null);
    expect((await login(req("POST", { body: {} }))).status).toBe(502);
  });

  it("forwards userinfo failure and invalid userinfo", async () => {
    callBackendMock.mockResolvedValueOnce(ok()).mockResolvedValueOnce(new Response("nope", { status: 403 }));
    readJsonMock.mockResolvedValueOnce({ token: "t", refreshToken: "r" });
    expect((await login(req("POST", { body: {} }))).status).toBe(403);

    callBackendMock.mockResolvedValueOnce(ok()).mockResolvedValueOnce(ok());
    readJsonMock.mockResolvedValueOnce({ token: "t", refreshToken: "r" }).mockResolvedValueOnce(null);
    expect((await login(req("POST", { body: {} }))).status).toBe(502);
  });

  it("sets cookies on success", async () => {
    callBackendMock.mockResolvedValueOnce(ok()).mockResolvedValueOnce(ok());
    readJsonMock.mockResolvedValueOnce({ token: "t", refreshToken: "r" }).mockResolvedValueOnce({ userId: "1" } as never);
    const res = await login(req("POST", { body: {} }));
    expect(res.status).toBe(200);
    expect(await res.json()).toEqual({ user: { userId: "1" } });
    expect(res.cookies.get("tg_access_token")?.value).toBe("t");
    expect(res.cookies.get("tg_csrf_token")).toBeDefined();
  });
});

describe("auth/logout", () => {
  it("rejects missing csrf", async () => {
    expect((await logout(req("POST"))).status).toBe(403);
  });

  it("returns 204 on success and backend status on failure", async () => {
    authorizedMock.mockResolvedValueOnce({ response: ok() });
    expect((await logout(req("POST", { csrf: true }))).status).toBe(204);
    authorizedMock.mockResolvedValueOnce({ response: ok(500) });
    expect((await logout(req("POST", { csrf: true }))).status).toBe(500);
  });
});

describe("auth/refresh", () => {
  it("rejects csrf, missing session, backend failure and invalid payload", async () => {
    expect((await refresh(req("POST"))).status).toBe(403);
    expect((await refresh(req("POST", { csrf: true }))).status).toBe(401);

    const cookies = "tg_access_token=a; tg_refresh_token=b";
    callBackendMock.mockResolvedValueOnce(new Response("x", { status: 400 }));
    expect((await refresh(req("POST", { csrf: true, cookies }))).status).toBe(400);

    callBackendMock.mockResolvedValueOnce(ok());
    readJsonMock.mockResolvedValueOnce(null);
    expect((await refresh(req("POST", { csrf: true, cookies }))).status).toBe(502);
  });

  it("applies new cookies on success", async () => {
    callBackendMock.mockResolvedValueOnce(ok());
    readJsonMock.mockResolvedValueOnce({ token: "n", refreshToken: "nr" });
    const res = await refresh(req("POST", { csrf: true, cookies: "tg_access_token=a; tg_refresh_token=b" }));
    expect(res.status).toBe(200);
    expect(res.cookies.get("tg_access_token")?.value).toBe("n");
  });
});

describe("auth/userinfo", () => {
  it("returns 401 with csrf cookie when unauthorized", async () => {
    authorizedMock.mockResolvedValueOnce({ response: ok(401) });
    const res = await userinfo(req("GET"));
    expect(res.status).toBe(401);
    expect(res.cookies.get("tg_csrf_token")).toBeDefined();
  });

  it("proxies authorized responses", async () => {
    authorizedMock.mockResolvedValueOnce({ response: ok(200, "{}") });
    const res = await userinfo(req("GET"));
    expect(res.status).toBe(200);
    expect(proxyMock).toHaveBeenCalled();
  });
});

describe("status routes", () => {
  beforeEach(() => {
    authorizedMock.mockResolvedValue({ response: ok() });
  });

  it("GET proxies to /status", async () => {
    await statusGet(req("GET"));
    expect(authorizedMock.mock.calls[0][1]).toBe("/status");
  });

  it("POST validates csrf and forwards body", async () => {
    expect((await statusPost(req("POST", { body: {} }))).status).toBe(403);
    await statusPost(req("POST", { csrf: true, body: { a: 1 } }));
    expect(authorizedMock.mock.calls[0][2]).toMatchObject({ method: "POST", body: '{"a":1}' });
  });

  it("by-id handlers proxy, and mutating ones validate csrf", async () => {
    const ctx = { params: Promise.resolve({ id: "9" }) };
    await byIdGet(req("GET"), ctx);
    expect(authorizedMock.mock.calls[0][1]).toBe("/status/9");

    expect((await PUT(req("PUT", { body: {} }), ctx)).status).toBe(403);
    await PUT(req("PUT", { csrf: true, body: { a: 1 } }), ctx);
    expect(authorizedMock.mock.calls[1][2]).toMatchObject({ method: "PUT" });

    expect((await DELETE(req("DELETE"), ctx)).status).toBe(403);
    await DELETE(req("DELETE", { csrf: true }), ctx);
    expect(authorizedMock.mock.calls[2][2]).toMatchObject({ method: "DELETE" });
  });
});
