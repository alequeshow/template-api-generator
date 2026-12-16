import { expect, test } from "@playwright/test";

for (const viewport of [
  { name: "desktop", width: 1440, height: 900 },
  { name: "tablet", width: 1024, height: 768 },
  { name: "mobile", width: 390, height: 844 },
]) {
  test(`login and registration remain usable at ${viewport.name}`, async ({ page }) => {
    await page.setViewportSize({ width: viewport.width, height: viewport.height });

    await page.goto("/login");
    await expect(page.getByRole("heading", { name: "Template.Frontend.React" })).toBeVisible();
    const registerLink = page.getByRole("link", { name: "Register here" });
    await registerLink.focus();
    await page.keyboard.press("Enter");

    await expect(page).toHaveURL(/\/register$/);
    await expect(page.getByLabel("Name")).toBeVisible();
    await expect(page.getByLabel("E-mail")).toBeVisible();
    await expect(page.getByLabel("Password", { exact: true })).toBeVisible();
    await expect(page.getByLabel("Confirm Password")).toBeVisible();
    await expect(page.getByRole("link", { name: "Back to login" })).toBeVisible();
  });
}

test("returning to login discards an unfinished registration", async ({ page }) => {
  await page.goto("/register");
  await page.getByLabel("Name").fill("Ada Lovelace");
  const returnLink = page.getByRole("link", { name: "Back to login" });
  await returnLink.focus();
  await page.keyboard.press("Enter");

  await expect(page).toHaveURL(/\/login$/);
  await page.goBack();
  await expect(page).toHaveURL(/\/register$/);
  await expect(page.getByLabel("Name")).toHaveValue("");
});
