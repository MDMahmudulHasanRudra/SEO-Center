import { createFileRoute } from "@tanstack/react-router";
import { MessagesPage } from "@/client/features/outreach/MessagesPage";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/customers/messages")({
  head: () => pageHead("Messages"),
  remountDeps: ({ params }) => params.projectId,
  component: PageRoute,
});

function PageRoute() {
  const { projectId } = Route.useParams();
  return <MessagesPage projectId={projectId} />;
}
