import { afterEach, describe, expect, it, vi } from "vitest";

import { getSession, login, logout, refreshSession, register } from "@/shared/auth/client";

const user = { userId: "1", firstName: "A", lastName: "B", email: "a@b.c" };

function jsonResponse(body: unknown, status = 200) {
  return { ok: status >= 200 && status < 300, status, json: async () => body };
}

afterEach(() => {
  vi.unstubAllGlobals();
  document.cookie = "tg_csrf_token=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/";
});

describe("auth client extras", () => {
  it("login posts credentials with csrf header and maps session", async () => {
    document.cookie = "tg_csrf_token=csrf1; path=/";
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse({ user }));
    vi.stubGlobal("fetch", fetchMock);

    const session = await login({ email: "a@b.c", password: "x" } as never);

    expect(session).toEqual({ state: "authenticated", user });
    expect(fetchMock.mock.calls[0][1].headers["x-csrf-token"]).toBe("csrf1");
  });

  it("login throws when response has no user or request fails", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(jsonResponse({})));
    await expect(login({} as never)).rejects.toThrow("Invalid login response");

    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(jsonResponse({}, 500)));
    await expect(login({} as never)).rejects.toThrow(/status 500/);
  });

  it("register posts once with csrf and maps backend failures", async () => {
    document.cookie = "tg_csrf_token=csrf1; path=/";
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse({}, 201));
    vi.stubGlobal("fetch", fetchMock);

    await register({
      userIdentifier: "ada@example.com",
      firstName: "Ada",
      lastName: "Lovelace",
      email: "ada@example.com",
      password: "synthetic",
    });

    expect(fetchMock.mock.calls[0][1].headers["x-csrf-token"]).toBe("csrf1");

    fetchMock.mockResolvedValueOnce({
      ok: false,
      status: 409,
      json: async () => ({ message: "Email is already registered" }),
    });
    await expect(register({} as never)).rejects.toThrow("Email is already registered");
  });

  it("refreshSession and logout accept 204 responses", async () => {
    const fetchMock = vi.fn().mockResolvedValue({ ok: true, status: 204 });
    vi.stubGlobal("fetch", fetchMock);

    await expect(refreshSession()).resolves.toBeUndefined();
    await expect(logout()).resolves.toBeUndefined();
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });

  it("getSession maps user, handles empty user and errors", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(jsonResponse(user)));
    expect(await getSession()).toEqual({ state: "authenticated", user });

    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(jsonResponse(null)));
    expect((await getSession()).state).toBe("anonymous");

    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(jsonResponse({}, 500)));
    await expect(getSession()).rejects.toThrow("Failed to load session: 500");
  });
});
