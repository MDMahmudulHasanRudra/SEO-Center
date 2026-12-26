import { createFileRoute } from "@tanstack/react-router";
import { WebsitePage } from "@/client/features/site-connect/WebsitePage";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/growth/website")({
  head: () => pageHead("Website connection"),
  remountDeps: ({ params }) => params.projectId,
  component: PageRoute,
});

function PageRoute() {
  const { projectId } = Route.useParams();
  return <WebsitePage projectId={projectId} />;
}
