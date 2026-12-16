import { render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

vi.mock("next/link", () => ({
  default: ({ href, children }: { href: string; children: React.ReactNode }) => <a href={href}>{children}</a>,
}));
vi.mock("@/modules/smartadmin/components/AppShell", () => ({
  AppShell: ({ children }: { children: React.ReactNode }) => <div data-testid="shell">{children}</div>,
}));
vi.mock("@/features/home/components/HomeOverview", () => ({ HomeOverview: () => <div>home-overview</div> }));
vi.mock("@/features/auth/components/LoginForm", () => ({
  LoginForm: ({ returnTo }: { returnTo?: string }) => <div>login-form:{returnTo ?? "none"}</div>,
}));
vi.mock("@/features/auth/components/CreateAccountForm", () => ({
  CreateAccountForm: () => <div>create-account-form</div>,
}));
vi.mock("@/features/auth/components/AuthStatusCard", () => ({ AuthStatusCard: () => <div>auth-card</div> }));
vi.mock("@/features/dashboard/components/DashboardOverview", () => ({
  DashboardOverview: () => <div>dashboard-overview</div>,
}));
vi.mock("@/features/status/components/StatusListTable", () => ({ StatusListTable: () => <div>status-list</div> }));
vi.mock("@/features/status/components/StatusCreateCard", () => ({ StatusCreateCard: () => <div>status-create</div> }));
vi.mock("@/features/status/components/StatusEditCard", () => ({
  StatusEditCard: ({ id }: { id: string }) => <div>status-edit:{id}</div>,
}));

import RootLayout, { metadata } from "../../../app/layout";
import HomePage from "../../../app/page";
import AuthPage from "../../../app/auth/page";
import DashboardPage from "../../../app/dashboard/page";
import LoginPage from "../../../app/login/page";
import RegisterPage from "../../../app/register/page";
import StatusPage from "../../../app/status/page";
import StatusCreatePage from "../../../app/status/create/page";
import StatusEditPage from "../../../app/status/edit/[id]/page";
import { Providers } from "../../../app/providers";

describe("app pages", () => {
  afterEach(() => vi.unstubAllGlobals());

  it("renders simple pages", () => {
    for (const [Page, text] of [
      [HomePage, "home-overview"],
      [AuthPage, "auth-card"],
      [DashboardPage, "dashboard-overview"],
      [RegisterPage, "create-account-form"],
      [StatusPage, "status-list"],
      [StatusCreatePage, "status-create"],
    ] as const) {
      const { unmount } = render(<Page />);
      expect(screen.getByText(text)).toBeInTheDocument();
      unmount();
    }
  });

  it("does not render a placeholder brand mark on either authentication page", async () => {
    const register = render(<RegisterPage />);
    expect(register.container.querySelector(".sa-auth-brand-mark")).toBeNull();
    register.unmount();

    const login = render(await LoginPage({ searchParams: Promise.resolve({}) }));
    expect(login.container.querySelector(".sa-auth-brand-mark")).toBeNull();
  });

  it("renders async pages with params", async () => {
    render(await LoginPage({ searchParams: Promise.resolve({ returnTo: "/x" }) }));
    expect(screen.getByText("login-form:/x")).toBeInTheDocument();

    render(await StatusEditPage({ params: Promise.resolve({ id: "42" }) }));
    expect(screen.getByText("status-edit:42")).toBeInTheDocument();
  });

  it("layout exposes metadata and root html", () => {
    expect(metadata.title).toBeTruthy();
    const html = RootLayout({ children: <span>kid</span> });
    expect(html.props.lang).toBe("en");
  });

  it("Providers render children", () => {
    vi.stubGlobal("localStorage", { getItem: () => null, setItem: vi.fn() });
    render(
      <Providers>
        <span>inside</span>
      </Providers>,
    );
    expect(screen.getByText("inside")).toBeInTheDocument();
  });
});
