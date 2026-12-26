import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import type { Integration } from "@/api/integrations";
import { Btn, Panel } from "@/client/components/optic";
import { Badge } from "@/client/components/ui/badge";
import { AnalyticsSettings } from "@/client/features/analytics/AnalyticsSettings";
import { EmbedSettings } from "@/client/features/embeds/EmbedSettings";
import { GoogleConnectionCard } from "@/client/features/integrations/GoogleConnectionCard";
import { CrawlerAccessSettings } from "@/client/features/settings/CrawlerAccessSettings";
import { IndexNowSettings } from "@/client/features/settings/IndexNowSettings";
import {
  GhostRows,
  LoadError,
  WorkspacePage,
} from "@/client/features/settings/optic/layout";
import { isEveryAppClientAuthMode } from "@/lib/auth-mode";
import { SignUpSwitch } from "@/client/features/system-health/SignUpSwitch";
import { SystemHealth } from "@/client/features/system-health/SystemHealth";
import { ConnectCard, useConnection } from "./ConnectCard";
import { ConnectDialog } from "./ConnectDialog";
import { FreeSetup } from "./FreeSetup";
import { useOpenRouterReturn } from "./OneClick";
import { QuickConnect } from "./QuickConnect";
import { integrationsQuery, isConnected, summaryLine } from "./connect";
import { CostBadge, StatusLine } from "./parts";

// In page order. A group with nothing in it is not shown.
const GROUPS: [Integration["group"], string][] = [
  ["start", "Start here, free"],
  ["google", "Google"],
  ["ai", "AI helper"],
  ["customers", "Customers and messages"],
  ["data", "Search data"],
  ["alerts", "Alerts"],
  ["advanced", "Advanced"],
];

export function IntegrationsPage({ projectId }: { projectId: string }) {
  const query = useQuery(integrationsQuery);
  const [openId, setOpenId] = useState<string | null>(null);
  const loaded = !!query.data;
  // What the whole server shares is set up by the team that runs it. Others only see whether it works, where they use it.
  const items = query.data?.items.filter(
    (item) => !item.shared || query.data.runsServer,
  );
  useOpenRouterReturn();

  // Old deep links (#analytics) land below cards that arrive later.
  useEffect(() => {
    const anchor = loaded && window.location.hash.slice(1);
    if (anchor) document.getElementById(anchor)?.scrollIntoView();
  }, [loaded]);

  return (
    <WorkspacePage
      title="Integrations"
      description={
        <>
          {query.data ? `${summaryLine(items ?? [])}. ` : ""}
          Everything here is optional.{" "}
          <a className="underline underline-offset-4" href="#this-website">
            This website&apos;s connections
          </a>
        </>
      }
    >
      {query.data?.canManage ? (
        <>
          <QuickConnect googleFile={query.data.runsServer} />
          <FreeSetup items={items ?? []} onOpen={setOpenId} />
        </>
      ) : null}
      {query.data ? (
        GROUPS.map(([group, heading]) => {
          const cards = (items ?? []).filter((item) => item.group === group);
          if (cards.length === 0) return null;
          return (
            <section
              key={group}
              aria-labelledby={`group-${group}`}
              className="grid gap-3 pt-3 first:pt-0"
            >
              <h2 id={`group-${group}`} className="text-base font-semibold">
                {heading}
              </h2>
              <div className="grid gap-3 sm:grid-cols-2">
                {cards.map((item) => (
                  <ServiceCard
                    key={item.id}
                    item={item}
                    onOpen={() => setOpenId(item.id)}
                  />
                ))}
              </div>
            </section>
          );
        })
      ) : query.isError ? (
        <Panel>
          <LoadError
            error={query.error}
            fallback="Couldn't load the integrations."
            onRetry={() => void query.refetch()}
            retrying={query.isFetching}
          />
        </Panel>
      ) : (
        <Panel>
          <GhostRows />
        </Panel>
      )}
      <ThisWebsite projectId={projectId} />
      {query.data?.canManage && query.data.runsServer ? <SignUpSwitch /> : null}
      {query.data?.canManage ? <SystemHealth /> : null}
      {openId ? (
        <ConnectDialog id={openId} onClose={() => setOpenId(null)} />
      ) : null}
    </WorkspacePage>
  );
}

function ServiceCard({
  item,
  onOpen,
}: {
  item: Integration;
  onOpen: () => void;
}) {
  const action =
    item.status === "problem"
      ? "Fix"
      : isConnected(item)
        ? "Manage"
        : "Connect";
  return (
    <Panel as="article" className="flex min-w-0 flex-col gap-2 p-4">
      <div className="flex items-start justify-between gap-2">
        <h3 className="font-semibold">{item.name}</h3>
        <div className="flex shrink-0 items-center gap-1.5">
          {item.recommended ? <Badge variant="outline">Recommended</Badge> : null}
          <CostBadge cost={item.cost} />
        </div>
      </div>
      <p className="text-muted-foreground">{item.summary}</p>
      <details>
        <summary className="cursor-pointer">What this unlocks</summary>
        <ul className="mt-1 list-disc pl-5 text-muted-foreground">
          {item.unlocks.map((unlock) => (
            <li key={unlock}>{unlock}</li>
          ))}
        </ul>
      </details>
      <div className="mt-auto space-y-2 pt-1">
        {item.status === "problem" && item.message ? (
          <p className="text-destructive">{item.message}</p>
        ) : null}
        <div className="flex flex-wrap items-center justify-between gap-2">
          <StatusLine item={item} />
          {item.canManage ? (
            <Btn
              variant={item.status === "problem" ? "primary" : "secondary"}
              aria-label={`${action} ${item.name}`}
              onClick={onOpen}
            >
              {action}
            </Btn>
          ) : item.status === "on" ? null : (
            <span className="text-muted-foreground">Ask an administrator.</span>
          )}
        </div>
      </div>
    </Panel>
  );
}

/** The connections that belong to one project, not to the whole server. */
function ThisWebsite({ projectId }: { projectId: string }) {
  const google = useConnection("google-signin");
  // Behind an Every App gateway the Google client is the gateway's, not ours.
  const needsClient = google.on === false && !isEveryAppClientAuthMode();
  return (
    <>
      <h2 id="this-website" className="o-ws-anchor pt-3 text-base font-semibold">
        This website
      </h2>
      <section id="search-console" className="o-ws-anchor">
        {needsClient ? (
          <ConnectCard id="google-signin" />
        ) : (
          <GoogleConnectionCard provider="gsc" projectId={projectId} />
        )}
      </section>
      <AnalyticsSettings projectId={projectId} />
      <IndexNowSettings projectId={projectId} />
      <CrawlerAccessSettings projectId={projectId} />
      <EmbedSettings projectId={projectId} />
    </>
  );
}
