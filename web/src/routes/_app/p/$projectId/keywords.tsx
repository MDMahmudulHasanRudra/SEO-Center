import { createFileRoute, redirect } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { PageFrame, Panel, SkeletonRows } from "@/client/components/optic";
import {
  integrationsQuery,
  useConnection,
} from "@/client/features/connect/ConnectCard";
import { KeywordIdeasPage } from "@/client/features/keyword-ideas/KeywordIdeasPage";
import { KeywordResearchPage } from "@/client/features/keywords/page/KeywordResearchPage";
import {
  isResultLimit,
  normalizeKeywordMode,
  normalizeLegacyKeywordSearch,
  normalizeSortDir,
  normalizeSortField,
} from "@/client/features/keywords/keywordSearchParams";
import { keywordsSearchSchema } from "@/types/schemas/keywords";
import { pageHead } from "@/client/lib/pageHead";
import { currencyQueryOptions } from "@/client/features/settings/currencyQueries";
import { queryClient } from "@/client/tanstack-db/queryClient";

export const Route = createFileRoute("/_app/p/$projectId/keywords")({
  head: () => pageHead("Keyword Research"),
  validateSearch: keywordsSearchSchema,
  // The project switcher keeps this page; filter drafts must not follow.
  remountDeps: ({ params }) => params.projectId,
  beforeLoad: ({ params, search }) => {
    const { normalized, changed } = normalizeLegacyKeywordSearch(search);
    if (!changed) return;

    throw redirect({
      to: "/p/$projectId/keywords",
      params: { projectId: params.projectId },
      search: normalized,
      replace: true,
    });
  },
  // CPC shows in the user's currency (see useMoney).
  loader: () => queryClient.ensureQueryData(currencyQueryOptions()),
  component: KeywordResearchPageRoute,
});

function KeywordResearchPageRoute() {
  const { projectId } = Route.useParams();
  const search = Route.useSearch();
  const {
    q: keywordInput = "",
    loc: locationCode,
    kLimit: resultLimit = 150,
    mode: keywordMode = "auto",
    sort: sortField = "searchVolume",
    order: sortDir = "desc",
  } = search;
  const connected = useConnection("dataforseo").on;
  // If the check itself fails, the usual page is better than waiting for ever.
  const unknown = useQuery(integrationsQuery).isError;
  if (connected === false)
    return (
      <KeywordIdeasPage projectId={projectId} initialSeed={keywordInput} />
    );
  if (connected === null && !unknown)
    return (
      <PageFrame>
        <Panel>
          <SkeletonRows label="Loading keywords" />
        </Panel>
      </PageFrame>
    );
  return (
    <KeywordResearchPage
      projectId={projectId}
      keywordInput={keywordInput}
      locationCode={locationCode}
      locationName={search.locName}
      resultLimit={isResultLimit(resultLimit) ? resultLimit : 150}
      keywordMode={normalizeKeywordMode(keywordMode)}
      clickstream={search.cs ?? false}
      groupKeywords={search.grp ?? false}
      sortField={normalizeSortField(sortField)}
      sortDir={normalizeSortDir(sortDir)}
    />
  );
}
