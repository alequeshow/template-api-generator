import { describe, expect, it } from "vitest";

import { registrationFormSchema } from "@/features/auth/registrationFormSchema";

function parseName(name: string) {
  return registrationFormSchema.safeParse({
    name,
    email: "ada@example.com",
    password: "synthetic-password",
    confirmPassword: "synthetic-password",
  });
}

describe("registrationFormSchema name validation", () => {
  it("accepts ASCII apostrophes and rejects curly apostrophes", () => {
    expect(parseName("Ada O'Lovelace").success).toBe(true);

    const result = parseName("Ada O’Lovelace");
    expect(result.success).toBe(false);
    if (!result.success) {
      expect(result.error.issues[0]?.message).toBe(
        "Enter a valid name with letters, spaces, apostrophes or hyphens"
      );
    }
  });
});
