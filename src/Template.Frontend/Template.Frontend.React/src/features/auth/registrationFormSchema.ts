import { z } from "zod";

const nameWordPattern = /^[A-Za-z\s'-]+$/;

function getNameParts(name: string) {
  const words = name.trim().split(/\s+/).filter(Boolean);
  return {
    words,
    firstName: words[0] ?? "",
    lastName: words.slice(1).join(" "),
  };
}

export const registrationFormSchema = z
  .object({
    name: z
      .string()
      .superRefine((value, context) => {
        const { words, firstName, lastName } = getNameParts(value);
        if (words.length === 0) {
          context.addIssue({ code: "custom", message: "Name is required" });
          return;
        }
        if (words.length < 2) {
          context.addIssue({ code: "custom", message: "Enter your first and last name" });
          return;
        }
        for (const part of [firstName, lastName]) {
          if (!part || part.length > 100 || !nameWordPattern.test(part)) {
            context.addIssue({
              code: "custom",
              message: "Enter a valid name with letters, spaces, apostrophes or hyphens",
            });
            return;
          }
        }
      }),
    email: z
      .email("Enter a valid email address")
      .max(254, "Email must be no more than 254 characters"),
    password: z.string().min(8, "Password must be at least 8 characters"),
    confirmPassword: z.string().min(1, "Confirm your password"),
  })
  .superRefine((values, context) => {
    if (values.confirmPassword && values.confirmPassword !== values.password) {
      context.addIssue({
        code: "custom",
        path: ["confirmPassword"],
        message: "Passwords must match",
      });
    }
  });

export type RegistrationFormValues = z.infer<typeof registrationFormSchema>;

export function splitRegistrationName(name: string) {
  const { firstName, lastName } = getNameParts(name);
  return { firstName, lastName };
}
