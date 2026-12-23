import { createFileRoute } from "@tanstack/react-router";
import { SpeedPage } from "@/client/features/speed/SpeedPage";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/speed")({
  head: () => pageHead("Speed"),
  remountDeps: ({ params }) => params.projectId,
  component: PageRoute,
});

function PageRoute() {
  const { projectId } = Route.useParams();
  return <SpeedPage projectId={projectId} />;
}
