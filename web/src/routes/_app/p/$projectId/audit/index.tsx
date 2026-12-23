import { createFileRoute, useNavigate } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { useCallback } from "react";
import { z } from "zod";
import { auditSearchSchema } from "@/types/schemas/audit";
import { LaunchView } from "@/client/features/audit/launch/LaunchView";
import { AuditDetail } from "@/client/features/audit/AuditDetail";
import { projectsQueryOptions } from "@/client/features/projects/projectQueries";
import { pageHead } from "@/client/lib/pageHead";

// The open issue type (or `page:<url>`) on the report, so a link can share it.
const searchSchema = auditSearchSchema.extend({
  issue: z.string().max(2100).optional().catch(undefined),
});

export const Route = createFileRoute("/_app/p/$projectId/audit/")({
  head: () => pageHead("Website check"),
  validateSearch: searchSchema,
  component: SiteAuditPage,
});

function SiteAuditPage() {
  const { projectId } = Route.useParams();
  const { auditId, tab, url, issue } = Route.useSearch();
  const navigate = useNavigate({ from: Route.fullPath });
  const site =
    useQuery(projectsQueryOptions()).data?.find((p) => p.id === projectId)
      ?.domain ?? "";

  const setSearchParams = useCallback(
    (updates: Record<string, string | undefined>) => {
      void navigate({
        search: (prev) => ({ ...prev, ...updates }),
        replace: true,
      });
    },
    [navigate],
  );

  if (!auditId) {
    return (
      <LaunchView
        // The form reads its first value once, so it starts over when the site loads.
        key={url ?? site}
        projectId={projectId}
        initialUrl={url ?? site}
        onAuditStarted={(id) =>
          setSearchParams({ auditId: id, url: undefined, issue: undefined })
        }
      />
    );
  }

  return (
    <AuditDetail
      projectId={projectId}
      auditId={auditId}
      tab={tab}
      issue={issue}
      onTabChange={(nextTab) => setSearchParams({ tab: nextTab })}
      onIssueChange={(next) => setSearchParams({ issue: next })}
    />
  );
}
