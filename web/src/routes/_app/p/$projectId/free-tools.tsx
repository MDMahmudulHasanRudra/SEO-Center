import { createFileRoute } from "@tanstack/react-router";
import { z } from "zod";
import { FreeToolsPage } from "@/client/features/tools/FreeToolsPage";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/free-tools")({
  validateSearch: z.object({ tool: z.string().optional() }),
  head: () => pageHead("Free tools"),
  remountDeps: ({ params }) => params.projectId,
  component: PageRoute,
});

function PageRoute() {
  const { projectId } = Route.useParams();
  return <FreeToolsPage projectId={projectId} />;
}
