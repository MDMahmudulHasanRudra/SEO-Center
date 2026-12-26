import { createFileRoute } from "@tanstack/react-router";
import { FormsPage } from "@/client/features/inbound/FormsPage";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/customers/forms")({
  head: () => pageHead("Website forms"),
  remountDeps: ({ params }) => params.projectId,
  component: PageRoute,
});

function PageRoute() {
  const { projectId } = Route.useParams();
  return <FormsPage projectId={projectId} />;
}
