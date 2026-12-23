import { queryOptions } from "@tanstack/react-query";
import { getOnboardingAnswers } from "@/serverFunctions/onboarding";

// Google's OAuth return lands on the step named by the index in the URL.
export const ONBOARDING_STEPS = ["website", "check", "google"] as const;
export const ONBOARDING_LAST_STEP = ONBOARDING_STEPS.length - 1;
/** Enough to find the common problems, small enough to finish while someone waits. */
export const FIRST_CHECK_PAGES = 25;

export const onboardingAnswersQueryOptions = () =>
  queryOptions({
    queryKey: ["onboardingAnswers"],
    queryFn: () => getOnboardingAnswers(),
  });
