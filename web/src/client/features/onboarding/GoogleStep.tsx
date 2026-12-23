import { ConnectCard, useConnection } from "@/client/features/connect/ConnectCard";
import { SearchConsoleOnboardingStep } from "./SearchConsoleOnboardingStep";
import { OnboardingWait } from "./OnboardingWait";
import { WizardFooter } from "./WizardFooter";

/** Optional: connect Google. The app needs its one-time Google setup first. */
export function GoogleStep({
  onBack,
  onFinish,
}: {
  onBack: () => void;
  onFinish: () => void;
}) {
  const { on } = useConnection("google-signin");
  if (on)
    return (
      <SearchConsoleOnboardingStep
        onBack={onBack}
        onNext={onFinish}
        onSkip={onFinish}
      />
    );
  return (
    <div className="space-y-4">
      <div>
        <h1 className="o-ob-title">Connect Google (optional)</h1>
        <p className="o-ob-lede">
          Free. It shows what people searched on Google before they visited you.
          You can do this later.
        </p>
      </div>
      {on === null ? (
        <OnboardingWait />
      ) : (
        <ConnectCard id="google-signin" title="Set up Google" />
      )}
      <WizardFooter
        onBack={onBack}
        onSkip={onFinish}
        skipLabel="Skip and open SEO Center"
        continueAction={null}
      />
    </div>
  );
}
