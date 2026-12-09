import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";

import { Accordion } from "@/shared/ui/Accordion";
import { AlertMessage } from "@/shared/ui/AlertMessage";
import { Badge } from "@/shared/ui/Badge";
import { CheckboxField } from "@/shared/ui/CheckboxField";
import { FormField, TextareaField } from "@/shared/ui/FormField";
import { Panel } from "@/shared/ui/Panel";
import { RadioGroup } from "@/shared/ui/RadioGroup";
import { SelectField } from "@/shared/ui/SelectField";
import { StatCard } from "@/shared/ui/StatCard";
import { Tabs } from "@/shared/ui/Tabs";
import { Toggle } from "@/shared/ui/Toggle";

describe("Accordion", () => {
  const items = [
    { id: "a", title: "A", content: "content-a" },
    { id: "b", title: "B", content: "content-b" },
  ];

  it("opens one at a time by default and toggles closed", async () => {
    const user = userEvent.setup();
    render(<Accordion items={items} />);

    await user.click(screen.getByText("A"));
    expect(screen.getByText("content-a")).toBeInTheDocument();
    await user.click(screen.getByText("B"));
    expect(screen.queryByText("content-a")).not.toBeInTheDocument();
    expect(screen.getByText("content-b")).toBeInTheDocument();
    await user.click(screen.getByText("B"));
    expect(screen.queryByText("content-b")).not.toBeInTheDocument();
  });

  it("allows multiple open", async () => {
    const user = userEvent.setup();
    render(<Accordion items={items} allowMultiple />);
    await user.click(screen.getByText("A"));
    await user.click(screen.getByText("B"));
    expect(screen.getByText("content-a")).toBeInTheDocument();
    expect(screen.getByText("content-b")).toBeInTheDocument();
  });
});

describe("simple display components", () => {
  it("AlertMessage renders only with a message", () => {
    const { rerender } = render(<AlertMessage />);
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
    rerender(<AlertMessage message="Oops" type="error" />);
    expect(screen.getByRole("alert")).toHaveAttribute("data-type", "error");
  });

  it("Badge applies variant and class", () => {
    const { rerender } = render(<Badge>x</Badge>);
    expect(screen.getByText("x")).toHaveClass("sa-badge-primary");
    rerender(<Badge variant="solid-danger" className="extra">x</Badge>);
    expect(screen.getByText("x")).toHaveClass("sa-badge-solid-danger", "extra");
  });

  it("StatCard renders label and value", () => {
    render(<StatCard label="Users" value="10" />);
    expect(screen.getByText("Users")).toBeInTheDocument();
    expect(screen.getByText("10")).toBeInTheDocument();
  });

  it("Panel renders header, footer and body variants", () => {
    const { container, rerender } = render(<Panel>body</Panel>);
    expect(container.querySelector(".sa-panel-header")).toBeNull();
    rerender(
      <Panel title="T" headerActions={<button>act</button>} footer="foot" className="c">
        body
      </Panel>,
    );
    expect(screen.getByText("T")).toBeInTheDocument();
    expect(screen.getByText("act")).toBeInTheDocument();
    expect(screen.getByText("foot")).toBeInTheDocument();
    expect(container.firstChild).toHaveClass("c");
    rerender(<Panel headerActions="only">b</Panel>);
    expect(screen.queryByRole("heading")).not.toBeInTheDocument();
  });
});

describe("form components", () => {
  it("CheckboxField shows hint", () => {
    const { rerender } = render(<CheckboxField id="c" label="Check" />);
    expect(screen.getByLabelText("Check")).not.toHaveAttribute("aria-describedby");
    rerender(<CheckboxField id="c" label="Check" hint="help" />);
    expect(screen.getByLabelText("Check")).toHaveAttribute("aria-describedby", "c-hint");
    expect(screen.getByText("help")).toBeInTheDocument();
  });

  it("FormField handles error, hint and required", () => {
    const { rerender } = render(<FormField id="f" label="Name" required hint="h" className="x" />);
    expect(screen.getByLabelText(/Name/)).toHaveAttribute("aria-describedby", "f-hint");
    expect(screen.getByText("*")).toBeInTheDocument();
    rerender(<FormField id="f" label="Name" error="bad" />);
    expect(screen.getByRole("alert")).toHaveTextContent("bad");
    expect(screen.getByLabelText("Name")).toHaveAttribute("aria-invalid", "true");
    rerender(<FormField id="f" label="Name" />);
    expect(screen.getByLabelText("Name")).not.toHaveAttribute("aria-describedby");
  });

  it("TextareaField handles error, hint and required", () => {
    const { rerender } = render(<TextareaField id="t" label="Bio" required hint="h" />);
    expect(screen.getByText("h")).toBeInTheDocument();
    rerender(<TextareaField id="t" label="Bio" error="bad" />);
    expect(screen.getByRole("alert")).toHaveTextContent("bad");
    rerender(<TextareaField id="t" label="Bio" />);
    expect(screen.getByLabelText("Bio")).not.toHaveAttribute("aria-describedby");
  });

  it("SelectField renders options, placeholder, error and hint", () => {
    const options = [{ value: "1", label: "One" }];
    const { rerender } = render(
      <SelectField id="s" label="Pick" options={options} placeholder="Choose" required hint="h" defaultValue="" />,
    );
    expect(screen.getByText("Choose")).toBeInTheDocument();
    expect(screen.getByText("h")).toBeInTheDocument();
    rerender(<SelectField id="s" label="Pick" options={options} error="bad" />);
    expect(screen.getByRole("alert")).toHaveTextContent("bad");
    rerender(<SelectField id="s" label="Pick" options={options} />);
    expect(screen.queryByText("Choose")).not.toBeInTheDocument();
  });

  it("RadioGroup supports uncontrolled and controlled modes", () => {
    const onChange = vi.fn();
    const options = [
      { value: "a", label: "A" },
      { value: "b", label: "B" },
    ];
    const first = render(<RadioGroup name="r" options={options} defaultValue="a" />);
    expect(screen.getByLabelText("A")).toBeChecked();
    expect(screen.queryByText("Group")).not.toBeInTheDocument();
    first.unmount();

    render(<RadioGroup label="Group" name="r2" options={options} value="b" onChange={onChange} />);
    expect(screen.getByText("Group")).toBeInTheDocument();
    expect(screen.getByLabelText("B")).toBeChecked();
    fireEvent.click(screen.getByLabelText("A"));
    expect(onChange).toHaveBeenCalledWith("a");
  });

  it("Toggle calls onChange and shows hint", async () => {
    const onChange = vi.fn();
    const user = userEvent.setup();
    const { rerender } = render(<Toggle label="T" onChange={onChange} />);
    await user.click(screen.getByLabelText("T"));
    expect(onChange).toHaveBeenCalledWith(true);
    rerender(<Toggle label="T" hint="help" defaultChecked disabled />);
    expect(screen.getByText("help")).toBeInTheDocument();
  });
});

describe("Tabs", () => {
  const items = [
    { id: "a", label: "A", content: "pa" },
    { id: "b", label: "B", content: "pb" },
  ];

  it("switches tabs", async () => {
    const user = userEvent.setup();
    render(<Tabs items={items} />);
    expect(screen.getByText("pa")).toBeInTheDocument();
    await user.click(screen.getByRole("tab", { name: "B" }));
    expect(screen.getByText("pb")).toBeInTheDocument();
  });

  it("honors defaultTab and empty items", () => {
    const { rerender } = render(<Tabs items={items} defaultTab="b" />);
    expect(screen.getByText("pb")).toBeInTheDocument();
    rerender(<Tabs items={[]} />);
    expect(screen.queryByRole("tabpanel")).not.toBeInTheDocument();
  });
});
