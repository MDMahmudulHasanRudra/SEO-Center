import { createFileRoute } from "@tanstack/react-router";
import { LeadsPage } from "@/client/features/leads/LeadsPage";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/customers/")({
  head: () => pageHead("Customers"),
  remountDeps: ({ params }) => params.projectId,
  component: PageRoute,
});

function PageRoute() {
  const { projectId } = Route.useParams();
  return <LeadsPage projectId={projectId} />;
}
