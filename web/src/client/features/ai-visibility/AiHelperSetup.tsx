import { ConnectCard } from "@/client/features/connect/ConnectCard";
import { GateFrame } from "@/client/features/projects/GateFrame";

/** Connecting refreshes every page, so the setup carries on by itself. */
export function AiHelperSetup() {
  return (
    <GateFrame>
      <ConnectCard id="ai" title="Connect an AI helper">
        AI visibility uses it to research your website and suggest the prompts
        worth tracking. Google Gemini has a free plan.
      </ConnectCard>
    </GateFrame>
  );
}
