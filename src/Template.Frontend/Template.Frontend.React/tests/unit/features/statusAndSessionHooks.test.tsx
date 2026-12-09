import { act, renderHook, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import type { ReactNode } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { createStatus, deleteStatus, getStatusById, getStatusList, updateStatus } from "@/features/status/api";
import {
  useCreateStatusMutation,
  useDeleteStatusMutation,
  useStatusByIdQuery,
  useStatusListQuery,
  useUpdateStatusMutation,
} from "@/features/status/hooks/useStatus";
import {
  useLoginMutation,
  useLogoutMutation,
  useRefreshMutation,
  useSessionQuery,
} from "@/features/auth/hooks/useSession";

const item = { id: "1", value: "v", timeStamp: "t" };

function res(status: number, body?: unknown, text?: string) {
  return { ok: status >= 200 && status < 300, status, json: async () => body, text: async () => text ?? "" };
}

afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe("status api", () => {
  it("gets list and by id with GET (no csrf header)", async () => {
    const fetchMock = vi.fn().mockResolvedValue(res(200, [item]));
    vi.stubGlobal("fetch", fetchMock);
    expect(await getStatusList()).toEqual([item]);
    await getStatusById("1");
    expect(fetchMock.mock.calls[1][0]).toBe("/api/bff/status/1");
    expect(fetchMock.mock.calls[0][1].headers["x-csrf-token"]).toBeUndefined();
  });

  it("throws on failed or empty JSON responses", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(res(500)));
    await expect(getStatusList()).rejects.toThrow("Request failed with status 500");
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(res(204)));
    await expect(getStatusList()).rejects.toThrow(/no content/);
  });

  it("creates, updates and deletes", async () => {
    const fetchMock = vi.fn().mockResolvedValueOnce(res(201, null, "new-id")).mockResolvedValueOnce(res(204)).mockResolvedValue(res(204));
    vi.stubGlobal("fetch", fetchMock);
    expect(await createStatus(item)).toBe("new-id");
    await updateStatus("7", item);
    expect(JSON.parse(fetchMock.mock.calls[1][1].body).id).toBe("7");
    await deleteStatus("7");
    expect(fetchMock.mock.calls[2][1].method).toBe("DELETE");
    expect(fetchMock.mock.calls[2][1].headers).toHaveProperty("x-csrf-token");
  });

  it("createStatus returns empty text for 204", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(res(204)));
    expect(await createStatus(item)).toBe("");
  });
});

describe("hooks", () => {
  let client: QueryClient;
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={client}>{children}</QueryClientProvider>
  );

  beforeEach(() => {
    client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  });

  it("status queries", async () => {
    const fetchMock = vi.fn().mockResolvedValue(res(200, [item]));
    vi.stubGlobal("fetch", fetchMock);

    const list = renderHook(() => useStatusListQuery(), { wrapper });
    await waitFor(() => expect(list.result.current.isSuccess).toBe(true));

    const disabled = renderHook(() => useStatusByIdQuery(), { wrapper });
    expect(disabled.result.current.fetchStatus).toBe("idle");

    const byId = renderHook(() => useStatusByIdQuery("1"), { wrapper });
    await waitFor(() => expect(byId.result.current.isSuccess).toBe(true));
  });

  it("status mutations invalidate queries", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(res(204, null, "")));
    const spy = vi.spyOn(client, "invalidateQueries");

    const create = renderHook(() => useCreateStatusMutation(), { wrapper });
    await act(() => create.result.current.mutateAsync(item));
    const update = renderHook(() => useUpdateStatusMutation(), { wrapper });
    await act(() => update.result.current.mutateAsync({ id: "1", payload: item }));
    const del = renderHook(() => useDeleteStatusMutation(), { wrapper });
    await act(() => del.result.current.mutateAsync("1"));

    expect(spy).toHaveBeenCalledTimes(4);
  });

  it("session query and mutations", async () => {
    const user = { userId: "1", firstName: "A", lastName: "B", email: "e" };
    const fetchMock = vi.fn().mockResolvedValue(res(200, { user, ...user }));
    vi.stubGlobal("fetch", fetchMock);

    const session = renderHook(() => useSessionQuery(), { wrapper });
    await waitFor(() => expect(session.result.current.isSuccess).toBe(true));

    const login = renderHook(() => useLoginMutation(), { wrapper });
    await act(() => login.result.current.mutateAsync({ email: "e", password: "p" } as never));
    expect(client.getQueryData(["session"])).toMatchObject({ state: "authenticated" });

    fetchMock.mockResolvedValue(res(204));
    const refreshM = renderHook(() => useRefreshMutation(), { wrapper });
    await act(() => refreshM.result.current.mutateAsync());

    const logoutM = renderHook(() => useLogoutMutation(), { wrapper });
    await act(() => logoutM.result.current.mutateAsync());
    await waitFor(() => expect(client.getQueryData(["session"])).toBeDefined());
  });
});
