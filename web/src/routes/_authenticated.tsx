import {
  Link,
  Outlet,
  createFileRoute,
  useMatch,
} from "@tanstack/react-router";
import { cn } from "cn";
import { AuthPageCard, AuthPageShell } from "@/client/features/auth/AuthPage";
import { wordmarkPreloadLinks } from "@/client/components/Wordmark";
import { useHostedAuthRouteGuard } from "@/client/features/auth/useHostedAuthRouteGuard";
import { PageLoading } from "@/client/components/Spinner";
import { btnClass } from "@/client/components/optic";
import { usesBetterAuthClient } from "@/lib/auth-mode";

export const Route = createFileRoute("/_authenticated")({
  head: () => ({ links: wordmarkPreloadLinks }),
  component: AuthenticatedShellLayout,
});

function AuthenticatedShellLayout() {
  const authGate = useHostedAuthRouteGuard();
  const isOAuthConsent = Boolean(
    useMatch({ from: "/_authenticated/oauth-consent", shouldThrow: false }),
  );

  const isOnboarding = Boolean(
    useMatch({ from: "/_authenticated/onboarding/", shouldThrow: false }),
  );

  // MCP consent and the first run work wherever the app has its own accounts
  // (hosted and password self-hosts); every other page here is hosted-only.
  const isAvailable = isOAuthConsent || isOnboarding
    ? usesBetterAuthClient()
    : authGate.isHostedMode;
  if (!isAvailable) {
    return (
      <AuthPageShell>
        <AuthPageCard
          title="Not available"
          helperText="This page isn't available right now."
        >
          <Link to="/" className={cn(btnClass("secondary", "lg"), "w-full")}>
            Back to SEO Center
          </Link>
        </AuthPageCard>
      </AuthPageShell>
    );
  }

  if (!authGate.canRenderAuthenticatedContent) {
    return <PageLoading />;
  }

  return (
    <AuthPageShell>
      <Outlet />
    </AuthPageShell>
  );
}
