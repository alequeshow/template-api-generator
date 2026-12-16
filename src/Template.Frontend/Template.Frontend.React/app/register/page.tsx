import { AuthLayout } from "@/features/auth/components/AuthLayout";
import { CreateAccountForm } from "@/features/auth/components/CreateAccountForm";

export default function RegisterPage() {
  return (
    <AuthLayout
      title="Create account"
      subtitle="Create a new account with your name and email."
    >
      <CreateAccountForm />
    </AuthLayout>
  );
}
