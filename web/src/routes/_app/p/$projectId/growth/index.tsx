import { createFileRoute } from "@tanstack/react-router";
import { ChangesPage } from "@/client/features/growth/ChangesPage";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/growth/")({
  head: () => pageHead("Website changes"),
  remountDeps: ({ params }) => params.projectId,
  component: PageRoute,
});

function PageRoute() {
  const { projectId } = Route.useParams();
  return <ChangesPage projectId={projectId} />;
}
