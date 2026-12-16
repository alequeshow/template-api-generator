import { expect, test } from "@playwright/test";

test("completes the mocked create-account journey and requires manual sign-in", async ({ context, page }) => {
  let registrationRequests = 0;
  let csrfHeader: string | undefined;
  await context.route(/\/api\/bff\/auth\/register$/, async (route) => {
    registrationRequests += 1;
    csrfHeader = route.request().headers()["x-csrf-token"];
    await route.fulfill({
      status: 201,
      contentType: "application/json",
      body: JSON.stringify({ data: "synthetic-user-id" }),
    });
  });

  await page.goto("/login");
  const csrfToken = await page.evaluate(() => {
    const cookie = document.cookie.split("; ").find((value) => value.startsWith("tg_csrf_token="));
    return cookie?.slice("tg_csrf_token=".length);
  });
  expect(csrfToken).toBeTruthy();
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
  expect(registrationRequests).toBe(1);
  expect(csrfHeader).toBe(csrfToken);
  await expect(page.getByRole("heading", { name: "Template.Frontend.React" })).toBeVisible();
});

test("return link stays disabled while registration is pending and works after failure", async ({ context, page }) => {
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
