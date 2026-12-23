import type { ReactNode } from "react";
import { OnboardingCard } from "./OnboardingCard";
import { ONBOARDING_STEPS } from "./onboardingModel";
import { WebsiteOnboardingStep } from "./WebsiteOnboardingStep";
import { FirstCheckStep } from "./FirstCheckStep";
import { GoogleStep } from "./GoogleStep";

type PostSignupOnboardingProps = {
  step: number;
  onStepChange: (step: number) => void;
  onFinish: () => void;
  isSaving: boolean;
  accountMenu: ReactNode;
  /** Prefill for the website step, from the marketing site's free check. */
  suggestedDomain?: string;
};

export function PostSignupOnboarding({
  step,
  onStepChange,
  onFinish,
  isSaving,
  accountMenu,
  suggestedDomain,
}: PostSignupOnboardingProps) {
  return (
    <>
      {accountMenu}
      <OnboardingCard
        step={step + 1}
        steps={["Website", "First check", "Google"]}
        onStepChange={onStepChange}
        disabled={isSaving}
      >
        <fieldset disabled={isSaving} className="min-w-0">
          {ONBOARDING_STEPS[step] === "website" ? (
            <WebsiteOnboardingStep
              onNext={() => onStepChange(1)}
              onSkip={() => onStepChange(2)}
              suggestedDomain={suggestedDomain}
            />
          ) : ONBOARDING_STEPS[step] === "check" ? (
            <FirstCheckStep
              onBack={() => onStepChange(0)}
              onNext={() => onStepChange(2)}
            />
          ) : (
            <GoogleStep onBack={() => onStepChange(1)} onFinish={onFinish} />
          )}
        </fieldset>
      </OnboardingCard>
    </>
  );
}
