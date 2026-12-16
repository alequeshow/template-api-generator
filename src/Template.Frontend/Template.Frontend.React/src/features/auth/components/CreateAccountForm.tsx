"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { useForm, useWatch } from "react-hook-form";

import { useRegistrationMutation } from "@/features/auth/hooks/useRegistration";
import {
  registrationFormSchema,
  splitRegistrationName,
  type RegistrationFormValues,
} from "@/features/auth/registrationFormSchema";
import { RegistrationError } from "@/shared/auth/client";
import { Modal } from "@/shared/ui/Modal";
import { useToast } from "@/shared/ui/Toast";

export function CreateAccountForm() {
  const router = useRouter();
  const registrationMutation = useRegistrationMutation();
  const { addToast } = useToast();
  const [errorMessage, setErrorMessage] = useState<string>();
  const [errorOpen, setErrorOpen] = useState(false);

  const form = useForm<RegistrationFormValues>({
    resolver: zodResolver(registrationFormSchema),
    mode: "onBlur",
    reValidateMode: "onChange",
    defaultValues: {
      name: "",
      email: "",
      password: "",
      confirmPassword: "",
    },
  });

  const password = useWatch({ control: form.control, name: "password" });
  const confirmPassword = useWatch({ control: form.control, name: "confirmPassword" });

  useEffect(() => {
    if (form.getFieldState("confirmPassword").isDirty) {
      void form.trigger("confirmPassword");
    }
  }, [password, confirmPassword, form]);

  const onSubmit = form.handleSubmit(async (values) => {
    setErrorMessage(undefined);
    setErrorOpen(false);
    const { firstName, lastName } = splitRegistrationName(values.name);

    try {
      await registrationMutation.mutateAsync({
        userIdentifier: values.email,
        firstName,
        lastName,
        email: values.email,
        password: values.password,
      });
      addToast({
        severity: "success",
        title: "Account created",
        message: "Registration successful. Sign in with your new account.",
        position: "top-right",
      });
      router.push("/login");
      router.refresh();
    } catch (error) {
      setErrorMessage(
        error instanceof RegistrationError
          ? error.message
          : "Registration could not be completed. Please try again later.",
      );
      setErrorOpen(true);
    }
  });

  const fieldError = (name: keyof RegistrationFormValues) => form.formState.errors[name]?.message;

  return (
    <>
      <form onSubmit={onSubmit} className="sa-form" noValidate>
        <div className="sa-field">
          <label htmlFor="registration-name">Name</label>
          <input
            id="registration-name"
            type="text"
            aria-invalid={Boolean(fieldError("name"))}
            aria-describedby={fieldError("name") ? "registration-name-error" : undefined}
            {...form.register("name")}
          />
          {fieldError("name") ? (
            <small id="registration-name-error" className="sa-field-error">{fieldError("name")}</small>
          ) : null}
        </div>

        <div className="sa-field">
          <label htmlFor="registration-email">E-mail</label>
          <input
            id="registration-email"
            type="email"
            autoComplete="email"
            aria-invalid={Boolean(fieldError("email"))}
            aria-describedby={fieldError("email") ? "registration-email-error" : undefined}
            {...form.register("email")}
          />
          {fieldError("email") ? (
            <small id="registration-email-error" className="sa-field-error">{fieldError("email")}</small>
          ) : null}
        </div>

        <div className="sa-field">
          <label htmlFor="registration-password">Password</label>
          <input
            id="registration-password"
            type="password"
            autoComplete="new-password"
            aria-invalid={Boolean(fieldError("password"))}
            aria-describedby={fieldError("password") ? "registration-password-error" : undefined}
            {...form.register("password")}
          />
          {fieldError("password") ? (
            <small id="registration-password-error" className="sa-field-error">{fieldError("password")}</small>
          ) : null}
        </div>

        <div className="sa-field">
          <label htmlFor="registration-confirm-password">Confirm Password</label>
          <input
            id="registration-confirm-password"
            type="password"
            autoComplete="new-password"
            aria-invalid={Boolean(fieldError("confirmPassword"))}
            aria-describedby={fieldError("confirmPassword") ? "registration-confirm-password-error" : undefined}
            {...form.register("confirmPassword")}
          />
          {fieldError("confirmPassword") ? (
            <small id="registration-confirm-password-error" className="sa-field-error">{fieldError("confirmPassword")}</small>
          ) : null}
        </div>

        <button type="submit" className="sa-button" disabled={registrationMutation.isPending}>
          {registrationMutation.isPending ? "Creating account..." : "Create account"}
        </button>
      </form>

      <p className="sa-auth-secondary-link">
        Already have an account?{" "}
        <Link
          href="/login"
          aria-disabled={registrationMutation.isPending}
          onClick={(event) => {
            if (registrationMutation.isPending) {
              event.preventDefault();
              return;
            }

            form.reset();
          }}
        >
          Back to login
        </Link>
      </p>

      <Modal
        open={errorOpen}
        variant="error"
        title="Registration failed"
        description={errorMessage}
        confirmLabel="OK"
        closePolicy={{ allowBackdropDismiss: true, allowEscapeDismiss: true, showCloseButton: true }}
        onDismiss={() => setErrorOpen(false)}
        onClose={() => setErrorOpen(false)}
      />
    </>
  );
}
