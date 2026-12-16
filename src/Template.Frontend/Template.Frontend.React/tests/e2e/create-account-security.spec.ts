import { expect, test } from "@playwright/test";

test("registration success and failure do not persist or log synthetic credentials", async ({ context, page }) => {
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

  const consoleMessages: string[] = [];
  page.on("console", (message) => consoleMessages.push(message.text()));

  await context.route(/\/api\/bff\/auth\/register$/, async (route) => {
    await route.fulfill({
      status: 201,
      contentType: "application/json",
      body: JSON.stringify({ data: "synthetic-user-id" }),
    });
  });

  await page.goto("/register");
  await expect(page.getByRole("heading", { name: "Create account" })).toBeVisible();
  await expect(page.getByRole("heading", { name: "Create account" })).toBeVisible();
  await page.getByLabel("Name").fill("Security Synthetic");
  await page.getByLabel("E-mail").fill("security-synthetic@example.com");
  await page.getByLabel("Password", { exact: true }).fill("synthetic-password");
  await page.getByLabel("Confirm Password").fill("synthetic-password");
  await page.getByRole("button", { name: "Create account" }).click();

  await expect(page).toHaveURL(/\/login$/);
  const persistedValues = await page.evaluate(() => ({
    localStorage: JSON.stringify(localStorage),
    sessionStorage: JSON.stringify(sessionStorage),
  }));
  expect(persistedValues.localStorage).not.toContain("synthetic-password");
  expect(persistedValues.sessionStorage).not.toContain("synthetic-password");
  expect(consoleMessages.join("\n")).not.toContain("synthetic-password");

  await context.unroute(/\/api\/bff\/auth\/register$/);
  await context.route(/\/api\/bff\/auth\/register$/, async (route) => {
    await route.fulfill({
      status: 409,
      contentType: "application/json",
      body: JSON.stringify({ errors: [{ key: "email", message: "Email is already registered" }] }),
    });
  });
  await page.goto("/register");
  await page.getByLabel("Name").fill("Security Synthetic");
  await page.getByLabel("E-mail").fill("security-synthetic@example.com");
  await page.getByLabel("Password", { exact: true }).fill("synthetic-password");
  await page.getByLabel("Confirm Password").fill("synthetic-password");
  await page.getByRole("button", { name: "Create account" }).click();
  await expect(page.getByRole("dialog")).toBeVisible();
  expect(consoleMessages.join("\n")).not.toContain("synthetic-password");
});
