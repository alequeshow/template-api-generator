import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

const mutateAsync = vi.fn();
const addToast = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn(), refresh: vi.fn() }),
}));
vi.mock("@/features/auth/hooks/useRegistration", () => ({
  useRegistrationMutation: () => ({ mutateAsync, isPending: false }),
}));
vi.mock("@/shared/ui/Toast", () => ({
  useToast: () => ({ addToast }),
}));

import { CreateAccountForm } from "@/features/auth/components/CreateAccountForm";
import { RegistrationError } from "@/shared/auth/client";

describe("CreateAccountForm failures", () => {
  beforeEach(() => vi.clearAllMocks());

  it("shows backend rejection and retains entered values after modal dismissal", async () => {
    mutateAsync.mockRejectedValue(new RegistrationError("Email is already registered", 409));
    const user = userEvent.setup();
    render(<CreateAccountForm />);

    await user.type(screen.getByLabelText("Name"), "Ada Lovelace");
    await user.type(screen.getByLabelText("E-mail"), "ada@example.com");
    await user.type(screen.getByLabelText("Password"), "synthetic");
    await user.type(screen.getByLabelText("Confirm Password"), "synthetic");
    await user.click(screen.getByRole("button", { name: "Create account" }));

    expect(await screen.findByRole("dialog")).toBeInTheDocument();
    expect(screen.getByText("Email is already registered")).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: "OK" }));
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(screen.getByLabelText("Name")).toHaveValue("Ada Lovelace");
    expect(screen.getByLabelText("Password")).toHaveValue("synthetic");
    expect(addToast).not.toHaveBeenCalled();
  });

  it("uses safe fallback guidance for unreadable or unavailable failures", async () => {
    mutateAsync.mockRejectedValue(new RegistrationError(
      "Registration could not be completed. Please try again later.",
      502,
    ));
    const user = userEvent.setup();
    render(<CreateAccountForm />);

    await user.type(screen.getByLabelText("Name"), "Ada Lovelace");
    await user.type(screen.getByLabelText("E-mail"), "ada@example.com");
    await user.type(screen.getByLabelText("Password"), "synthetic");
    await user.type(screen.getByLabelText("Confirm Password"), "synthetic");
    await user.click(screen.getByRole("button", { name: "Create account" }));

    expect(await screen.findByText(/try again later/i)).toBeInTheDocument();
  });
});
