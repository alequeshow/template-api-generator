import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

const push = vi.fn();
const refresh = vi.fn();
const createAsync = vi.fn();
const updateAsync = vi.fn();
let byIdState: { isLoading: boolean; isError: boolean; data?: unknown } = { isLoading: false, isError: false };
let sessionState: { isLoading: boolean; data?: unknown } = { isLoading: false };

vi.mock("next/navigation", () => ({ useRouter: () => ({ push, refresh }) }));
vi.mock("@/features/status/hooks/useStatus", () => ({
  useCreateStatusMutation: () => ({ mutateAsync: createAsync }),
  useUpdateStatusMutation: () => ({ mutateAsync: updateAsync }),
  useStatusByIdQuery: () => byIdState,
}));
vi.mock("@/features/auth/hooks/useSession", () => ({ useSessionQuery: () => sessionState }));

import { AuthStatusCard } from "@/features/auth/components/AuthStatusCard";
import { StatusCreateCard } from "@/features/status/components/StatusCreateCard";
import { StatusEditCard } from "@/features/status/components/StatusEditCard";
import { StatusForm } from "@/features/status/components/StatusForm";

beforeEach(() => {
  vi.clearAllMocks();
  byIdState = { isLoading: false, isError: false };
  sessionState = { isLoading: false };
});

describe("StatusForm", () => {
  it("validates required value", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    render(<StatusForm submitLabel="Save" onSubmit={onSubmit} />);
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(screen.getByRole("alert")).toHaveTextContent("Value is required");
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it("submits payload and calls onSuccess", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn().mockResolvedValue(undefined);
    const onSuccess = vi.fn();
    render(<StatusForm submitLabel="Save" onSubmit={onSubmit} onSuccess={onSuccess} />);
    await user.type(screen.getByLabelText("Value"), " Active ");
    await user.type(screen.getByLabelText("Description"), "desc");
    await user.click(screen.getByRole("button", { name: "Save" }));
    await waitFor(() => expect(onSuccess).toHaveBeenCalled());
    expect(onSubmit.mock.calls[0][0]).toMatchObject({ value: "Active", description: "desc", id: undefined });
    expect(onSubmit.mock.calls[0][0].timeStamp).toMatch(/Z$/);
  });

  it("calls onError when submit fails and supports initial/read-only values", async () => {
    const user = userEvent.setup();
    const onError = vi.fn();
    const onSubmit = vi.fn().mockRejectedValue(new Error("x"));
    render(
      <StatusForm
        submitLabel="Save"
        initialValue={{ id: "1", value: "V", timeStamp: "2026-01-01T10:00:00.000Z" }}
        onSubmit={onSubmit}
        onError={onError}
      />,
    );
    expect(screen.getByLabelText("Value")).toHaveValue("V");
    await user.click(screen.getByRole("button", { name: "Save" }));
    await waitFor(() => expect(onError).toHaveBeenCalled());
    expect(onSubmit.mock.calls[0][0].id).toBe("1");
  });

  it("disables fields in read-only mode", () => {
    render(<StatusForm submitLabel="Save" readOnly onSubmit={vi.fn()} />);
    expect(screen.getByLabelText("Value")).toBeDisabled();
  });
});

describe("StatusCreateCard", () => {
  it("shows success modal on create", async () => {
    const user = userEvent.setup();
    createAsync.mockResolvedValue("id");
    render(<StatusCreateCard />);
    await user.type(screen.getByLabelText("Value"), "Active");
    await user.click(screen.getByRole("button", { name: "Create" }));
    expect(await screen.findByText("Status created")).toBeInTheDocument();
  });

  it("shows error modal on failure", async () => {
    const user = userEvent.setup();
    createAsync.mockRejectedValue(new Error("x"));
    render(<StatusCreateCard />);
    await user.type(screen.getByLabelText("Value"), "Active");
    await user.click(screen.getByRole("button", { name: "Create" }));
    expect(await screen.findByText("Could not create status")).toBeInTheDocument();
  });
});

describe("StatusEditCard", () => {
  it("handles loading, missing and error states", () => {
    byIdState = { isLoading: true, isError: false };
    const { rerender } = render(<StatusEditCard id="1" />);
    expect(screen.getByText("Loading...")).toBeInTheDocument();
    byIdState = { isLoading: false, isError: true };
    rerender(<StatusEditCard id="1" />);
    expect(screen.getByText("Status not found.")).toBeInTheDocument();
    byIdState = { isLoading: false, isError: false, data: undefined };
    rerender(<StatusEditCard id="1" />);
    expect(screen.getByText("Status not found.")).toBeInTheDocument();
  });

  it("updates and shows success or error modal", async () => {
    const user = userEvent.setup();
    byIdState = { isLoading: false, isError: false, data: { id: "1", value: "V", timeStamp: "2026-01-01T00:00:00.000Z" } };
    updateAsync.mockResolvedValueOnce(undefined);
    const { unmount } = render(<StatusEditCard id="1" />);
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(await screen.findByText("Status updated")).toBeInTheDocument();
    expect(updateAsync).toHaveBeenCalledWith({ id: "1", payload: expect.objectContaining({ value: "V" }) });
    unmount();

    updateAsync.mockRejectedValueOnce(new Error("x"));
    render(<StatusEditCard id="1" />);
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(await screen.findByText("Could not update status")).toBeInTheDocument();
  });
});

describe("AuthStatusCard", () => {
  it("renders loading, anonymous and authenticated states", () => {
    sessionState = { isLoading: true };
    const { rerender } = render(<AuthStatusCard />);
    expect(screen.getByText("Loading session...")).toBeInTheDocument();

    sessionState = { isLoading: false, data: { state: "anonymous" } };
    rerender(<AuthStatusCard />);
    expect(screen.getByText("You are not authenticated.")).toBeInTheDocument();

    sessionState = {
      isLoading: false,
      data: { state: "authenticated", user: { firstName: "Ann", lastName: "Lee", email: "a@l.c" } },
    };
    rerender(<AuthStatusCard />);
    expect(screen.getByText("Ann Lee")).toBeInTheDocument();
    expect(screen.getByText("a@l.c")).toBeInTheDocument();
  });
});
