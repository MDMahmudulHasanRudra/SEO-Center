import { createFileRoute } from "@tanstack/react-router";
import { AiGuide } from "@/client/features/help/HelpGuide";
import { WorkspacePage } from "@/client/features/settings/optic/layout";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/help/openrouter-api-key")({
  head: () => pageHead("Connect an AI helper"),
  component: AiHelpPage,
});

function AiHelpPage() {
  return (
    <WorkspacePage title="Connect an AI helper">
      <AiGuide />
    </WorkspacePage>
  );
}
