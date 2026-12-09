import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("next/link", () => ({
  default: ({ href, children }: { href: string; children: React.ReactNode }) => <a href={href}>{children}</a>,
}));

import { PageContainer } from "@/modules/smartadmin/components/PageContainer";

describe("PageContainer", () => {
  it("renders title, subtitle, breadcrumbs and actions", () => {
    render(
      <PageContainer
        title="Title"
        subtitle="Sub"
        breadcrumbs={[{ label: "Home", href: "/" }, { label: "Current" }]}
        headerActions={<button>Act</button>}
      >
        child
      </PageContainer>,
    );
    expect(screen.getByRole("heading", { name: "Title" })).toBeInTheDocument();
    expect(screen.getByText("Sub")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Home" })).toHaveAttribute("href", "/");
    expect(screen.getByText("Current")).toBeInTheDocument();
    expect(screen.getByText("Act")).toBeInTheDocument();
    expect(screen.getByText("child")).toBeInTheDocument();
  });

  it("omits optional sections", () => {
    const { container } = render(<PageContainer title="T" breadcrumbs={[]}>c</PageContainer>);
    expect(container.querySelector(".sa-breadcrumb")).toBeNull();
    expect(container.querySelector(".sa-page-subtitle")).toBeNull();
    expect(container.querySelector(".sa-page-header-actions")).toBeNull();
  });
});
