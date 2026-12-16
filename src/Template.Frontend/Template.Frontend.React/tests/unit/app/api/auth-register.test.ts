// @vitest-environment node
import { NextRequest } from "next/server";
import { beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("@/shared/bff/server/backendClient", () => ({
  callBackend: vi.fn(),
}));

import { POST } from "../../../../app/api/bff/auth/register/route";
import { callBackend } from "@/shared/bff/server/backendClient";

const callBackendMock = vi.mocked(callBackend);

function request(options: { csrf?: boolean; body?: unknown } = {}) {
  const headers: Record<string, string> = {};
  if (options.csrf) {
    headers.cookie = "tg_csrf_token=csrf";
    headers["x-csrf-token"] = "csrf";
  }
  return new NextRequest("http://localhost/api/bff/auth/register", {
    method: "POST",
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
  });
}

describe("POST /api/bff/auth/register", () => {
  beforeEach(() => vi.clearAllMocks());

  it("rejects missing CSRF", async () => {
    const response = await POST(request({ body: {} }));
    expect(response.status).toBe(403);
  });

  it("forwards the existing DTO and 201 status without auth cookies", async () => {
    callBackendMock.mockResolvedValueOnce(new Response("{}", {
      status: 201,
      headers: { "content-type": "application/json" },
    }));
    const payload = {
      userIdentifier: "ada@example.com",
      firstName: "Ada",
      lastName: "Lovelace",
      email: "ada@example.com",
      password: "synthetic",
    };

    const response = await POST(request({ csrf: true, body: payload }));

    expect(response.status).toBe(201);
    expect(callBackendMock.mock.calls[0][0]).toBe("/auth/register");
    expect(callBackendMock.mock.calls[0][1]?.body).toBe(JSON.stringify(payload));
    expect(response.cookies.get("tg_access_token")).toBeUndefined();
    expect(response.cookies.get("tg_refresh_token")).toBeUndefined();
  });

  it("preserves readable backend errors and provides a safe 502 fallback", async () => {
    callBackendMock.mockResolvedValueOnce(new Response(
      JSON.stringify({ errors: [{ key: "email", message: "Email is already registered" }] }),
      { status: 409, headers: { "content-type": "application/json" } },
    ));
    const conflict = await POST(request({ csrf: true, body: {} }));
    expect(conflict.status).toBe(409);
    expect(await conflict.json()).toEqual({ message: "Email is already registered" });

    callBackendMock.mockRejectedValueOnce(new Error("unavailable"));
    const unavailable = await POST(request({ csrf: true, body: {} }));
    expect(unavailable.status).toBe(502);
    expect(await unavailable.json()).toEqual({
      message: "Registration could not be completed. Please try again later.",
    });
  });

  it("uses the safe fallback for non-JSON backend errors", async () => {
    callBackendMock.mockResolvedValueOnce(new Response(
      "<html><body>Internal infrastructure details</body></html>",
      { status: 500, headers: { "content-type": "text/html" } },
    ));

    const response = await POST(request({ csrf: true, body: {} }));

    expect(response.status).toBe(500);
    expect(await response.json()).toEqual({
      message: "Registration could not be completed. Please try again later.",
    });
  });
});
