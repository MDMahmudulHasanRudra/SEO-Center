import { useEffect, useRef } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { projectsQueryOptions } from "@/client/features/projects/projectQueries";
import type { ProjectSummary } from "@/client/features/projects/types";
import { OnboardingWait } from "@/client/features/onboarding/OnboardingWait";
import { WizardFooter } from "@/client/features/onboarding/WizardFooter";
import { FIRST_CHECK_PAGES } from "@/client/features/onboarding/onboardingModel";
import { topFixes } from "@/client/features/onboarding/plainIssues";
import { LoadError, Note } from "@/client/features/settings/optic/layout";
import { getStandardErrorMessage } from "@/client/lib/error-messages";
import {
  getAuditHistory,
  getAuditIssues,
  getAuditStatus,
  startAudit,
} from "@/serverFunctions/audit";
import { AuditStatus } from "@/shared/audit-status";

type Props = { onBack: () => void; onNext: () => void };

/** Checks the website by itself, shows how far it is, then what to fix first. */
export function FirstCheckStep(props: Props) {
  const projects = useQuery(projectsQueryOptions());
  const project = projects.data?.[0];
  if (project?.domain) return <Check project={project} {...props} />;
  return (
    <div className="space-y-4">
      <h1 className="o-ob-title">Your website check</h1>
      {projects.isPending ? (
        <OnboardingWait />
      ) : (
        <Note>You can add your website later from Home.</Note>
      )}
      <WizardFooter onBack={props.onBack} onContinue={props.onNext} />
    </div>
  );
}

function Check({
  project,
  onBack,
  onNext,
}: Props & { project: ProjectSummary }) {
  const projectId = project.id;
  const queryClient = useQueryClient();
  const historyKey = ["firstCheck", projectId];
  const history = useQuery({
    queryKey: historyKey,
    queryFn: () => getAuditHistory({ data: { projectId } }),
    refetchOnMount: "always",
  });
  const start = useMutation({
    mutationFn: () =>
      startAudit({
        data: {
          projectId,
          startUrl: `https://${project.domain}`,
          maxPages: FIRST_CHECK_PAGES,
          lighthouseStrategy: "none",
        },
      }),
    meta: { errorToast: false },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: historyKey }),
  });
  const auditId = history.data?.[0]?.id;

  // Once, and only for a website that has never been checked.
  const started = useRef(false);
  const unchecked = history.isFetchedAfterMount && history.data?.length === 0;
  useEffect(() => {
    if (!unchecked || started.current) return;
    started.current = true;
    start.mutate();
  }, [unchecked, start]);

  const status = useQuery({
    queryKey: ["firstCheckStatus", auditId],
    enabled: Boolean(auditId),
    queryFn: () => getAuditStatus({ data: { projectId, auditId: auditId! } }),
    refetchInterval: (query) =>
      query.state.data?.status === AuditStatus.Running ? 2000 : false,
  });
  const done = status.data?.status === AuditStatus.Completed;
  const issues = useQuery({
    queryKey: ["firstCheckIssues", auditId],
    enabled: done,
    queryFn: () =>
      getAuditIssues({
        data: { projectId, auditId: auditId!, page: 1, pageSize: 2000 },
      }),
  });

  const error = history.error ?? start.error ?? status.error ?? issues.error;
  const stopped =
    status.data && !done && status.data.status !== AuditStatus.Running;
  const fixes = issues.data ? topFixes(issues.data) : null;
  const checked = status.data?.pagesCrawled ?? 0;

  return (
    <div className="space-y-4">
      <div>
        <h1 className="o-ob-title">
          {fixes ? "What to fix first" : "Checking your website"}
        </h1>
        <p className="o-ob-lede">
          {fixes
            ? `We looked at ${checked} ${checked === 1 ? "page" : "pages"} of ${project.domain}.`
            : `We are reading up to ${FIRST_CHECK_PAGES} pages of ${project.domain}. This usually takes a minute or two.`}
        </p>
      </div>
      {error ? (
        <LoadError
          error={error}
          fallback={getStandardErrorMessage(
            error,
            "We couldn't check your website.",
          )}
          onRetry={() => {
            if (start.isError) start.mutate();
            else void queryClient.refetchQueries({ queryKey: historyKey });
          }}
          retrying={start.isPending || history.isFetching}
        />
      ) : stopped ? (
        <Note tone="warn">
          We couldn't read your website. Make sure the address is right and the
          site opens in your browser, then try again from Website check.
        </Note>
      ) : fixes ? (
        fixes.length === 0 ? (
          <Note tone="ok">No problems found on the pages we checked.</Note>
        ) : (
          <ol className="space-y-3">
            {fixes.map((fix, index) => (
              <li key={fix.type} className="rounded-lg border border-border p-3">
                <p className="font-semibold">
                  {index + 1}. {fix.title}
                </p>
                <p className="text-sm text-muted-foreground">
                  {fix.why} Found on {fix.pages}{" "}
                  {fix.pages === 1 ? "page" : "pages"}.
                </p>
              </li>
            ))}
          </ol>
        )
      ) : (
        <div role="status" className="space-y-2">
          <div
            role="progressbar"
            aria-label="Website check progress"
            aria-valuemin={0}
            aria-valuemax={FIRST_CHECK_PAGES}
            aria-valuenow={checked}
            className="h-2 overflow-hidden rounded-full bg-muted"
          >
            <div
              className="h-full rounded-full bg-primary transition-[width] duration-500"
              style={{
                width: `${Math.min(100, Math.max(4, (checked / FIRST_CHECK_PAGES) * 100))}%`,
              }}
            />
          </div>
          <p className="text-sm text-muted-foreground">
            {checked} {checked === 1 ? "page" : "pages"} checked so far. You can
            continue; the check keeps running.
          </p>
        </div>
      )}
      <WizardFooter
        onBack={onBack}
        onSkip={fixes ? undefined : onNext}
        skipLabel="Continue without waiting"
        onContinue={onNext}
        continueAction={fixes ? undefined : null}
      />
    </div>
  );
}
