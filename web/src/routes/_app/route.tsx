import {
  Outlet,
  createFileRoute,
  useLocation,
  useParams,
} from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { useEffect } from "react";
import { NoTeamPage } from "@/client/features/auth/NoTeamPage";
import { organizationContextQueryOptions } from "@/client/features/team/organizationQueries";
import { getErrorCode } from "@/client/lib/error-messages";
import { useHostedAuthRouteGuard } from "@/client/features/auth/useHostedAuthRouteGuard";
import { prefetchBillingAccount } from "@/client/features/billing/billingAccountQuery";
import {
  FreePlanBanner,
  usePlanBannerHold,
} from "@/client/features/billing/FreePlanBanner";
import { TermsUpdateBanner } from "@/client/features/auth/TermsUpdateBanner";
import { PageLoading } from "@/client/components/Spinner";
import { getLastProjectId } from "@/client/lib/active-project";
import { AuthenticatedAppLayout } from "@/client/layout/AppShell";
import { useOnboardingRedirect } from "@/client/features/onboarding/useOnboardingRedirect";

export const Route = createFileRoute("/_app")({
  component: AppRouteLayout,
});

// One layout for app pages and project pages (/p/$projectId/...), so the
// drawer, setup modal and GSC nudge keep their state when the user moves
// between the two.
function AppRouteLayout() {
  const authGate = useHostedAuthRouteGuard();
  const isOnboarded = useOnboardingRedirect();
  const { projectId } = useParams({ strict: false });
  // "/" shows the dashboard's skeleton while it picks the project to open, so
  // it gets a project page's banner too: otherwise the banner lands with the
  // redirect and pushes the page down.
  const { pathname } = useLocation();
  // The path, not just the params: mid-redirect the location is already
  // /p/... while the params are still empty, and the banner must not blink.
  const showPlanBanner =
    Boolean(projectId) ||
    pathname === "/" ||
    pathname === "/agent" ||
    pathname.startsWith("/p/");
  // The page and banners render while the session check runs, so a page shows
  // its own skeleton from the first frame and loads its data alongside the
  // check. The check only redirects (signed out, unverified email): every
  // data call enforces auth on the server.
  const ready = authGate.canRenderAuthenticatedContent;

  // Billing, fix-payment, and the upgrade page all read this one cached
  // account, so loading it once here lets them open without waiting. The free
  // plan banner reads it too; starting it with the page's own data keeps the
  // banner from landing after the page and pushing it down.
  useEffect(() => {
    prefetchBillingAccount();
  }, []);
  const holdPage = usePlanBannerHold(authGate.isHostedMode && showPlanBanner);

  // Signed in, but removed from the team or not yet accepted into it.
  const team = useQuery({ ...organizationContextQueryOptions(), enabled: ready });
  // The first refusal is the answer: do not wait for the query's retries.
  if (getErrorCode(team.failureReason) === "NO_TEAM") return <NoTeamPage />;

  // Until onboarding is known to be done, show a plain spinner, so a user on
  // their way to /onboarding never sees the dashboard flash first. A browser
  // that has opened a project is past onboarding, so the shell paints at once.
  if (!isOnboarded && !getLastProjectId()) {
    return <PageLoading />;
  }

  return (
    <AuthenticatedAppLayout
      projectId={projectId}
      ready={ready}
      holdContent={holdPage}
      banner={
        authGate.isHostedMode ? (
          <>
            <TermsUpdateBanner />
            {showPlanBanner ? <FreePlanBanner /> : null}
          </>
        ) : undefined
      }
    >
      <Outlet />
    </AuthenticatedAppLayout>
  );
}
