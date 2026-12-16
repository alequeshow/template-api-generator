import { LoginForm } from "@/features/auth/components/LoginForm";
import { AuthLayout } from "@/features/auth/components/AuthLayout";
import Link from "next/link";

export default async function LoginPage({
  searchParams,
}: {
  searchParams: Promise<{ returnTo?: string }>;
}) {
  const { returnTo } = await searchParams;

  return (
    <AuthLayout
      title="Template.Frontend.React"
      subtitle="Sign in with your account credentials to continue."
    >
      <LoginForm returnTo={returnTo} />
      <p className="sa-auth-secondary-link">
        Don&apos;t have an account?{" "}
        <Link href="/register">Register here</Link>
      </p>
    </AuthLayout>
  );
}
