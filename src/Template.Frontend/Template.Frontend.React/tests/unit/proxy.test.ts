// @vitest-environment node
import { NextRequest } from "next/server";
import { describe, expect, it } from "vitest";

import { config, proxy } from "../../proxy";

function req(path: string, cookies = "") {
  return new NextRequest(`http://localhost${path}`, { headers: cookies ? { cookie: cookies } : {} });
}

describe("proxy", () => {
  it("passes through ignored and public routes", () => {
    expect(proxy(req("/_next/x")).headers.get("x-middleware-next")).toBe("1");
    expect(proxy(req("/api/bff/auth/login")).headers.get("x-middleware-next")).toBe("1");
  });

  it("redirects unauthenticated protected pages to login and sets csrf cookie", () => {
    const res = proxy(req("/dashboard"));
    expect(res.status).toBe(307);
    expect(res.headers.get("location")).toContain("/login?returnTo=%2Fdashboard");
    expect(res.cookies.get("tg_csrf_token")?.value).toBeTruthy();
  });

  it("does not reset an existing csrf cookie on redirect", () => {
    const res = proxy(req("/status", "tg_csrf_token=abc"));
    expect(res.status).toBe(307);
    expect(res.cookies.get("tg_csrf_token")).toBeUndefined();
  });

  it("does not redirect protected api routes", () => {
    expect(proxy(req("/api/auth/me")).status).toBe(200);
  });

  it("redirects authenticated users away from login", () => {
    const res = proxy(req("/login", "tg_access_token=t"));
    expect(res.headers.get("location")).toContain("/dashboard");
  });

  it("sets csrf cookie on normal pages only when missing", () => {
    expect(proxy(req("/")).cookies.get("tg_csrf_token")?.value).toBeTruthy();
    expect(proxy(req("/", "tg_csrf_token=x")).cookies.get("tg_csrf_token")).toBeUndefined();
  });

  it("exports a matcher", () => {
    expect(config.matcher).toHaveLength(1);
  });
});
