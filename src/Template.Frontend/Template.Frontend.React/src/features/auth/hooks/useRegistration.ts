"use client";

import { useMutation } from "@tanstack/react-query";

import { register } from "@/shared/auth/client";
import type { UserRegistrationRequest } from "@/shared/auth/contracts";

export function useRegistrationMutation() {
  return useMutation({
    mutationFn: (registration: UserRegistrationRequest) => register(registration),
  });
}
