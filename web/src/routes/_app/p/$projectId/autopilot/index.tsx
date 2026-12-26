import { createFileRoute } from "@tanstack/react-router";
import { AutopilotPage } from "@/client/features/autopilot/AutopilotPage";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/autopilot/")({
  head: () => pageHead("Autopilot"),
  remountDeps: ({ params }) => params.projectId,
  component: PageRoute,
});

function PageRoute() {
  const { projectId } = Route.useParams();
  return <AutopilotPage projectId={projectId} />;
}
