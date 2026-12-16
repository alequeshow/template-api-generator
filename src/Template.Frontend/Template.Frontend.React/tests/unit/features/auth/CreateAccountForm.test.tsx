import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

const mutateAsync = vi.fn();
const push = vi.fn();
const addToast = vi.fn();
let isPending = false;

vi.mock("next/link", () => ({
  default: ({
    href,
    children,
    onClick,
    ...props
  }: React.ComponentProps<"a"> & { href: string }) => (
    <a
      href={href}
      {...props}
      onClick={(event) => {
        onClick?.(event);
        event.preventDefault();
      }}
    >
      {children}
    </a>
  ),
}));
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push, refresh: vi.fn() }),
}));
vi.mock("@/features/auth/hooks/useRegistration", () => ({
  useRegistrationMutation: () => ({ mutateAsync, isPending }),
}));
vi.mock("@/shared/ui/Toast", () => ({
  useToast: () => ({ addToast }),
}));

import { CreateAccountForm } from "@/features/auth/components/CreateAccountForm";

describe("CreateAccountForm", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    isPending = false;
  });

  it("clears entered values when returning to login", async () => {
    const user = userEvent.setup();
    render(<CreateAccountForm />);

    await user.type(screen.getByLabelText("Name"), "Ada Lovelace");
    const returnLink = screen.getByRole("link", { name: "Back to login" });
    expect(returnLink).toHaveAttribute("href", "/login");
    await user.click(returnLink);

    expect(screen.getByLabelText("Name")).toHaveValue("");
  });

  it("keeps the return link visible but disabled while registration is pending", () => {
    isPending = true;
    render(<CreateAccountForm />);

    const returnLink = screen.getByRole("link", { name: "Back to login" });
    expect(returnLink).toBeVisible();
    expect(returnLink).toHaveAttribute("aria-disabled", "true");
  });

  it("shows blur validation, clears corrected errors, and submits once", async () => {
    mutateAsync.mockResolvedValue({ ok: true });
    const user = userEvent.setup();
    render(<CreateAccountForm />);

    await user.click(screen.getByRole("button", { name: "Create account" }));
    expect(await screen.findByText("Name is required")).toBeInTheDocument();

    await user.type(screen.getByLabelText("Name"), " Ada Lovelace ");
    await waitFor(() => expect(screen.queryByText("Name is required")).not.toBeInTheDocument());
    await user.type(screen.getByLabelText("E-mail"), "ada@example.com");
    await user.type(screen.getByLabelText("Password"), "password");
    await user.type(screen.getByLabelText("Confirm Password"), "password");
    await user.click(screen.getByRole("button", { name: "Create account" }));

    expect(mutateAsync).toHaveBeenCalledTimes(1);
    expect(mutateAsync).toHaveBeenCalledWith({
      userIdentifier: "ada@example.com",
      firstName: "Ada",
      lastName: "Lovelace",
      email: "ada@example.com",
      password: "password",
    });
  });

  it("revalidates confirmation when either password changes", async () => {
    const user = userEvent.setup();
    render(<CreateAccountForm />);

    await user.type(screen.getByLabelText("Password"), "password");
    await user.type(screen.getByLabelText("Confirm Password"), "different");
    await user.click(screen.getByRole("button", { name: "Create account" }));
    expect(await screen.findByText("Passwords must match")).toBeInTheDocument();

    await user.clear(screen.getByLabelText("Confirm Password"));
    await user.type(screen.getByLabelText("Confirm Password"), "password");
    await waitFor(() => expect(screen.queryByText("Passwords must match")).not.toBeInTheDocument());
  });

  it("distinguishes a missing name from a one-word name", async () => {
    const user = userEvent.setup();
    render(<CreateAccountForm />);

    await user.click(screen.getByRole("button", { name: "Create account" }));
    expect(await screen.findByText("Name is required")).toBeInTheDocument();

    await user.type(screen.getByLabelText("Name"), "Ada");
    await user.click(screen.getByRole("button", { name: "Create account" }));
    expect(await screen.findByText("Enter your first and last name")).toBeInTheDocument();
    expect(screen.queryByText("Name is required")).not.toBeInTheDocument();
  });
});
