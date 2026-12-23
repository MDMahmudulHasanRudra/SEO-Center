import { useQuery } from "@tanstack/react-query";
import { createFileRoute, useNavigate } from "@tanstack/react-router";
import { FreeLinksPage } from "@/client/features/bing/FreeLinksPage";
import {
  integrationsQuery,
  useConnection,
} from "@/client/features/connect/ConnectCard";
import { PageFrame, PageHead } from "@/client/components/optic";
import { BacklinksPage } from "@/client/features/backlinks/BacklinksPage";
import {
  DEFAULT_BACKLINKS_PAGE_SIZE,
  backlinksSearchSchema,
} from "@/types/schemas/backlinks";
import { defaultScopeForInput } from "@/shared/researchScope";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/p/$projectId/backlinks")({
  head: () => pageHead("Backlinks"),
  validateSearch: backlinksSearchSchema,
  component: BacklinksRoute,
});

function BacklinksRoute() {
  const { projectId } = Route.useParams();
  const navigate = useNavigate({ from: Route.fullPath });
  const {
    target = "",
    scope: rawScope,
    tab = "backlinks",
    page = 1,
    size = DEFAULT_BACKLINKS_PAGE_SIZE,
    sort,
    order,
    view,
    includeSpam,
  } = Route.useSearch();
  const scope = rawScope ?? defaultScopeForInput(target);
  const paid = useConnection("dataforseo").on;
  const unknown = useQuery(integrationsQuery).isError;

  if (paid === false) return <FreeLinksPage projectId={projectId} />;
  // If the connections can't be read, the original page is better than none.
  if (paid === null && !unknown)
    return <PageFrame head={<PageHead title="Backlinks" />}>{null}</PageFrame>;

  return (
    <BacklinksPage
      projectId={projectId}
      navigate={navigate}
      searchState={{
        target,
        scope,
        // Referring domains can't be filtered to a subfolder.
        tab: scope === "subfolder" && tab === "domains" ? "backlinks" : tab,
        page,
        pageSize: size,
        sort,
        order,
        view,
        includeSpam,
      }}
    />
  );
}
