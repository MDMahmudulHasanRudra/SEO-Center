import { createFileRoute } from "@tanstack/react-router";
import { ArticlesPage } from "@/client/features/articles/ArticlesPage";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/growth/articles")({
  head: () => pageHead("Articles"),
  remountDeps: ({ params }) => params.projectId,
  component: PageRoute,
});

function PageRoute() {
  const { projectId } = Route.useParams();
  return <ArticlesPage projectId={projectId} />;
}
