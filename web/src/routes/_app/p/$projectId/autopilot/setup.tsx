import { createFileRoute } from "@tanstack/react-router";
import { SetupPage } from "@/client/features/autopilot/SetupPage";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/autopilot/setup")({
  head: () => pageHead("Set up the autopilot"),
  remountDeps: ({ params }) => params.projectId,
  component: PageRoute,
});

function PageRoute() {
  const { projectId } = Route.useParams();
  return <SetupPage projectId={projectId} />;
}
