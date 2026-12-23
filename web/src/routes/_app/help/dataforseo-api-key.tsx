import { createFileRoute } from "@tanstack/react-router";
import { DataForSeoGuide } from "@/client/features/help/HelpGuide";
import { WorkspacePage } from "@/client/features/settings/optic/layout";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/help/dataforseo-api-key")({
  head: () => pageHead("Connect search data"),
  component: DataforseoHelpPage,
});

function DataforseoHelpPage() {
  return (
    <WorkspacePage title="Connect search data">
      <DataForSeoGuide />
    </WorkspacePage>
  );
}
