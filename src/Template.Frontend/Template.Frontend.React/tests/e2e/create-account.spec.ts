import { expect, test } from "@playwright/test";

test("completes the mocked create-account journey and requires manual sign-in", async ({ context, page }) => {
  await context.addCookies([
    {
      name: "tg_csrf_token",
      value: "csrf-token",
      domain: "127.0.0.1",
      path: "/",
      httpOnly: false,
      secure: false,
      sameSite: "Lax",
    },
  ]);

  let registrationRequests = 0;
  await context.route(/\/api\/bff\/auth\/register$/, async (route) => {
    registrationRequests += 1;
    await route.fulfill({
      status: 201,
      contentType: "application/json",
      body: JSON.stringify({ data: "synthetic-user-id" }),
    });
  });

  await page.goto("/login");
  await expect(page.getByRole("heading", { name: "Template.Frontend.React" })).toBeVisible();
  await page.getByRole("link", { name: "Register here" }).click();
  await expect(page).toHaveURL(/\/register$/);

  await page.getByLabel("Name").fill("Ada Lovelace");
  await page.getByLabel("E-mail").fill("ada@example.com");
  await page.getByLabel("Password", { exact: true }).fill("synthetic");
  await page.getByLabel("Confirm Password").fill("synthetic");
  await page.getByRole("button", { name: "Create account" }).dblclick();

  await expect(page).toHaveURL(/\/login$/);
  await expect(page.locator(".sa-toast[data-severity='success']")).toBeVisible();
  expect(registrationRequests).toBeLessThanOrEqual(1);
  await expect(page.getByRole("heading", { name: "Template.Frontend.React" })).toBeVisible();
});

test("return link stays disabled while registration is pending and works after failure", async ({ context, page }) => {
  await context.addCookies([
    {
      name: "tg_csrf_token",
      value: "csrf-token",
      domain: "127.0.0.1",
      path: "/",
      httpOnly: false,
      secure: false,
      sameSite: "Lax",
    },
  ]);

  let releaseRequest: () => void = () => {};
  const requestGate = new Promise<void>((resolve) => {
    releaseRequest = resolve;
  });
  await context.route(/\/api\/bff\/auth\/register$/, async (route) => {
    await requestGate;
    await route.fulfill({
      status: 409,
      contentType: "application/json",
      body: JSON.stringify({ errors: [{ key: "email", message: "Email is already registered" }] }),
    });
  });

  await page.goto("/register");
  await page.getByLabel("Name").fill("Ada Lovelace");
  await page.getByLabel("E-mail").fill("ada@example.com");
  await page.getByLabel("Password", { exact: true }).fill("synthetic");
  await page.getByLabel("Confirm Password").fill("synthetic");
  await page.getByRole("button", { name: "Create account" }).click();

  const returnLink = page.getByRole("link", { name: "Back to login" });
  await expect(returnLink).toHaveAttribute("aria-disabled", "true");
  await returnLink.focus();
  await page.keyboard.press("Enter");
  await expect(page).toHaveURL(/\/register$/);

  releaseRequest();
  await expect(page.getByRole("dialog")).toBeVisible();
  await page.getByRole("button", { name: "OK" }).click();
  await expect(returnLink).toHaveAttribute("aria-disabled", "false");
  await returnLink.click();
  await expect(page).toHaveURL(/\/login$/);
});
