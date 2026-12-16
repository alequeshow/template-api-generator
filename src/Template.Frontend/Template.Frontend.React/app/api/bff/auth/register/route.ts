import { NextRequest, NextResponse } from "next/server";

import { callBackend } from "@/shared/bff/server/backendClient";
import { assertCsrfToken } from "@/shared/bff/server/cookies";
import type { UserRegistrationRequest } from "@/shared/auth/contracts";

const fallbackMessage = "Registration could not be completed. Please try again later.";

function readableBackendMessage(body: string) {
  if (!body) return null;

  try {
    const parsed = JSON.parse(body) as {
      message?: string;
      errors?: Array<{ message?: string }>;
    };
    const messages = [
      parsed.message,
      ...(parsed.errors?.map((error) => error.message).filter((message): message is string => Boolean(message)) ?? []),
    ].filter((message): message is string => Boolean(message?.trim()));
    return messages.join(" ") || null;
  } catch {
    const text = body.trim();
    return text.length > 0 && text.length <= 500 ? text : null;
  }
}

export async function POST(request: NextRequest) {
  const csrfError = assertCsrfToken(request);
  if (csrfError) {
    return NextResponse.json({ message: csrfError }, { status: 403 });
  }

  let payload: UserRegistrationRequest;
  try {
    payload = (await request.json()) as UserRegistrationRequest;
  } catch {
    return NextResponse.json({ message: "Invalid registration request" }, { status: 400 });
  }

  try {
    const registrationResponse = await callBackend("/auth/register", {
      method: "POST",
      body: JSON.stringify(payload),
    });

    const body = await registrationResponse.text();
    if (!registrationResponse.ok) {
      const message = readableBackendMessage(body) ?? fallbackMessage;
      return NextResponse.json({ message }, { status: registrationResponse.status });
    }

    if (registrationResponse.status === 201) {
      return new NextResponse(body || null, {
        status: 201,
        headers: body ? { "content-type": "application/json" } : undefined,
      });
    }

    return new NextResponse(body || null, { status: registrationResponse.status });
  } catch {
    return NextResponse.json({ message: fallbackMessage }, { status: 502 });
  }
}
