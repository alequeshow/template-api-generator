import type { ReactNode } from "react";

type AuthLayoutProps = {
  title: string;
  subtitle: string;
  children: ReactNode;
};

export function AuthLayout({ title, subtitle, children }: AuthLayoutProps) {
  return (
    <main className="sa-auth-page">
      <section className="sa-auth-card" aria-label={title}>
        <aside className="sa-auth-reference-panel" aria-hidden="true">
          <div className="sa-auth-reference-glow" />
        </aside>
        <div className="sa-auth-panel">
          <h1>{title}</h1>
          <p>{subtitle}</p>
          {children}
        </div>
      </section>
    </main>
  );
}
