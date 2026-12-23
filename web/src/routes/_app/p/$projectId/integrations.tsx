import { createFileRoute } from "@tanstack/react-router";
import { IntegrationsPage } from "@/client/features/connect/IntegrationsPage";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/integrations")({
  head: () => pageHead("Integrations"),
  remountDeps: ({ params }) => params.projectId,
  component: PageRoute,
});

function PageRoute() {
  const { projectId } = Route.useParams();
  return <IntegrationsPage projectId={projectId} />;
}
