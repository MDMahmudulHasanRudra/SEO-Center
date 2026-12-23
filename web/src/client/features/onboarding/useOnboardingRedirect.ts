import { useQuery } from "@tanstack/react-query";
import { useLocation, useNavigate } from "@tanstack/react-router";
import { useEffect } from "react";
import { onboardingAnswersQueryOptions } from "@/client/features/onboarding/onboardingModel";
import { projectsQueryOptions } from "@/client/features/projects/projectQueries";
import { isWrappedPath } from "@/client/features/wrapped/wrappedLinks";
import { useSession } from "@/lib/auth-client";
import { getCurrentAuthRedirectFromHref } from "@/lib/auth-redirect";
import {
  isEmailVerificationBypassed,
  isHostedClientAuthMode,
  usesBetterAuthClient,
} from "@/lib/auth-mode";

// Returns whether the app can render: true once onboarding is known to be
// finished, or its check failed (the app is the safer fallback). SEO Wrapped
// opens without it, so a visitor from a shared slide sees their own deck
// first; onboarding starts when they move on to another page.
export function useOnboardingRedirect() {
  const navigate = useNavigate();
  const pathname = useLocation({ select: (l) => l.pathname });
  const onWrapped = isWrappedPath(pathname);
  const { data: session } = useSession();
  const isHostedMode = isHostedClientAuthMode();
  const hasAccounts = usesBetterAuthClient();
  const isEmailVerified =
    session?.user?.emailVerified === true || isEmailVerificationBypassed();
  const onboardingQuery = useQuery({
    ...onboardingAnswersQueryOptions(),
    enabled: hasAccounts && Boolean(session?.user?.id) && isEmailVerified,
  });
  // On your own computer, only a new installation gets the first run: someone
  // whose project already has a website is past it.
  const projectsQuery = useQuery({
    ...projectsQueryOptions(),
    enabled: hasAccounts && !isHostedMode && Boolean(session?.user?.id),
  });
  const firstProject = projectsQuery.data?.[0];
  const needsFirstRun =
    isHostedMode || (firstProject !== undefined && !firstProject.domain);

  useEffect(() => {
    if (
      !needsFirstRun ||
      !session?.user?.id ||
      !isEmailVerified ||
      onboardingQuery.isLoading ||
      onboardingQuery.isError ||
      onboardingQuery.data?.completedAt ||
      window.location.pathname === "/onboarding" ||
      onWrapped
    ) {
      return;
    }

    // Remember the page the user asked for, so a deep link (a project page,
    // say) still lands there after onboarding.
    const redirect = getCurrentAuthRedirectFromHref(window.location.href);
    void navigate({
      to: "/onboarding",
      search: { step: 0, redirect: redirect === "/" ? undefined : redirect },
      replace: true,
    });
    // `pathname`: leaving a project that no longer exists can cancel this
    // redirect, so it runs again wherever that lands.
  }, [
    pathname,
    needsFirstRun,
    navigate,
    onWrapped,
    onboardingQuery.data?.completedAt,
    onboardingQuery.isError,
    onboardingQuery.isLoading,
    isEmailVerified,
    session?.user?.id,
  ]);

  return (
    !hasAccounts ||
    onWrapped ||
    onboardingQuery.isError ||
    projectsQuery.isError ||
    Boolean(onboardingQuery.data?.completedAt) ||
    (!isHostedMode && projectsQuery.isSuccess && !needsFirstRun)
  );
}
