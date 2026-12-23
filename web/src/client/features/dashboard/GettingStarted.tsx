import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { CheckCircleIcon, CircleIcon } from "@phosphor-icons/react";
import { integrationsQuery } from "@/client/features/connect/ConnectCard";
import { setDashboardStepDismissed } from "@/serverFunctions/dashboard";
import type { DashboardActivation } from "@/server/features/dashboard/services/DashboardService";

const ALERT_SERVICES = ["email", "telegram", "discord", "slack", "ntfy"];

/**
 * The few things that make SEO Center useful, ticked off from what is really
 * set up. It leaves once all are done, or when dismissed.
 */
export function GettingStarted({
  projectId,
  activation,
  checkDone,
}: {
  projectId: string;
  activation: DashboardActivation;
  checkDone: boolean;
}) {
  const queryClient = useQueryClient();
  const integrations = useQuery(integrationsQuery);
  const dismiss = useMutation({
    mutationFn: () =>
      setDashboardStepDismissed({
        data: { projectId, step: "getting_started", dismissed: true },
      }),
    onSuccess: () =>
      queryClient.invalidateQueries({
        queryKey: ["dashboardActivation", projectId],
      }),
  });
  if (
    activation.dismissedSteps.includes("getting_started") ||
    // Nothing is ticked until it's known, so a finished list never flashes.
    integrations.isPending
  )
    return null;

  const on = (...ids: string[]) =>
    Boolean(
      integrations.data?.items.some(
        (item) => ids.includes(item.id) && item.status === "on",
      ),
    );
  const steps = [
    {
      label: "Add your website",
      detail: "So we know what to check.",
      done: Boolean(activation.domain),
      to: "/p/$projectId/settings",
      action: "Add it",
    },
    {
      label: "Run your first website check",
      detail: "Finds broken links, missing titles and pages Google can't list.",
      done: checkDone,
      to: "/p/$projectId/audit",
      action: "Check it",
    },
    {
      label: "Connect Google",
      detail: "Free. See what people searched before they visited you.",
      done: activation.gsc.connected,
      to: "/p/$projectId/integrations",
      action: "Connect",
    },
    {
      label: "Connect an AI helper",
      detail: "Ask questions about your website in plain words.",
      done: on("ai") || activation.mcp.authorizedAt !== null,
      to: "/p/$projectId/integrations",
      action: "Connect",
    },
    {
      label: "Turn on alerts",
      detail: "Get told when something on your website goes wrong.",
      done: on(...ALERT_SERVICES),
      to: "/p/$projectId/integrations",
      action: "Turn on",
    },
  ] as const;
  const done = steps.filter((step) => step.done).length;
  if (done === steps.length) return null;

  return (
    <section
      aria-labelledby="getting-started"
      className="o-panel o-thick o-cast o-dash-steps"
    >
      <header className="o-dash-steps-head">
        <div>
          <h2 id="getting-started" className="o-panel-title">
            Getting started
          </h2>
          <p>
            {done} of {steps.length} done
          </p>
        </div>
        <button
          type="button"
          className="o-btn o-btn-quiet o-sm"
          disabled={dismiss.isPending}
          onClick={() => dismiss.mutate()}
        >
          Dismiss
        </button>
      </header>
      <ul className="divide-y divide-border px-4 pb-2">
        {steps.map((step) => (
          <li key={step.label} className="flex items-center gap-3 py-2.5">
            {step.done ? (
              <CheckCircleIcon
                weight="fill"
                className="size-5 shrink-0 text-success"
                aria-label="Done"
              />
            ) : (
              <CircleIcon
                className="size-5 shrink-0 text-muted-foreground"
                aria-label="Not done"
              />
            )}
            <span className="min-w-0 flex-1">
              <b className="block">{step.label}</b>
              <small className="text-muted-foreground">{step.detail}</small>
            </span>
            {step.done ? null : (
              <Link
                to={step.to}
                params={{ projectId }}
                className="o-btn o-btn-secondary o-sm"
              >
                {step.action}
              </Link>
            )}
          </li>
        ))}
      </ul>
    </section>
  );
}
