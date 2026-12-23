import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import {
  getMonitor,
  setDomainExpiry,
  startMonitor,
  stopMonitor,
  type Monitor,
} from "@/api/monitor";
import {
  Btn,
  ConfirmAction,
  PageFrame,
  PageHead,
  Panel,
  PanelHead,
  SectionMessage,
  Seg,
  SkeletonRows,
} from "@/client/components/optic";
import { AlertsPanel } from "@/client/features/alerts/AlertsPanel";

type Watched = Extract<Monitor, { on: true }>;

const date = (iso: string) =>
  new Date(iso).toLocaleDateString(undefined, {
    day: "numeric",
    month: "short",
    year: "numeric",
  });
const daysLeft = (iso: string) =>
  Math.floor((Date.parse(iso) - Date.now()) / 86_400_000);

export function MonitorPage({ projectId }: { projectId: string }) {
  const client = useQueryClient();
  const [hours, setHours] = useState(24);
  const query = useQuery({
    queryKey: ["monitor", projectId, hours],
    queryFn: () => getMonitor({ projectId, hours }),
    placeholderData: (previous) => previous,
    refetchInterval: (q) => {
      const data = q.state.data;
      if (!data?.on) return false;
      return data.checkedAt ? 60_000 : 3000;
    },
  });
  const refresh = () =>
    client.invalidateQueries({ queryKey: ["monitor", projectId] });
  const start = useMutation({
    mutationFn: () => startMonitor({ projectId }),
    onSuccess: refresh,
    onError: () => toast.error("Watching couldn't be switched on."),
  });
  const data = query.data;

  return (
    <PageFrame
      head={
        <PageHead
          title="Site monitor"
          description="Checks your website every 5 minutes and tells you when something breaks."
        />
      }
    >
      {query.isError && !data ? (
        <Panel>
          <SectionMessage
            tone="bad"
            title="The monitor didn't load"
            actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
          />
        </Panel>
      ) : !data ? (
        <Panel>
          <SkeletonRows label="Loading the site monitor" />
        </Panel>
      ) : !data.on ? (
        <Panel>
          <SectionMessage
            size="page"
            title={
              data.domain
                ? `Watch ${data.domain}`
                : "Add this project's website first"
            }
            actions={
              data.domain ? (
                <Btn
                  variant="primary"
                  pending={start.isPending}
                  onClick={() => start.mutate()}
                >
                  Start watching
                </Btn>
              ) : undefined
            }
          >
            You get told when the site goes down or comes back, when the
            certificate or domain name is about to end, and when the site starts
            hiding itself from Google. It only watches while this SEO Center
            server is running.
          </SectionMessage>
        </Panel>
      ) : (
        <Status
          projectId={projectId}
          data={data}
          hours={hours}
          setHours={setHours}
          refresh={refresh}
        />
      )}
      <AlertsPanel projectId={projectId} />
    </PageFrame>
  );
}

function Status({
  projectId,
  data,
  hours,
  setHours,
  refresh,
}: {
  projectId: string;
  data: Watched;
  hours: number;
  setHours: (hours: number) => void;
  refresh: () => Promise<void>;
}) {
  const [confirm, setConfirm] = useState(false);
  const stop = useMutation({
    mutationFn: () => stopMonitor({ projectId }),
    onSuccess: refresh,
    onError: () => toast.error("Watching couldn't be switched off."),
  });
  const down = data.state === "down";
  const title = !data.checkedAt
    ? "Checking now…"
    : down
      ? `${data.domain} is down`
      : data.state === "up"
        ? `${data.domain} is up`
        : "One check failed; trying again";

  return (
    <>
      <Panel>
        <SectionMessage
          tone={down ? "bad" : data.state === "up" ? "ok" : "neutral"}
          title={title}
          actions={
            <Btn onClick={() => setConfirm(true)} pending={stop.isPending}>
              Stop watching
            </Btn>
          }
        >
          {data.checkedAt
            ? `Last checked ${new Date(data.checkedAt).toLocaleTimeString()}${data.ms != null ? `, answered in ${data.ms} ms` : ""}. ${data.message ?? ""} `
            : ""}
          Checks run only while this SEO Center server is running.
        </SectionMessage>
        <dl className="grid gap-4 px-5 pb-5 sm:grid-cols-2">
          <Fact label="Shown to search engines">
            {data.noindex
              ? "No: the home page says noindex"
              : data.robotsBlocked
                ? "No: robots.txt blocks everything"
                : data.checkedAt
                  ? "Yes"
                  : "—"}
          </Fact>
          <Fact label="Up in this period">
            {data.uptime == null ? "—" : `${data.uptime.toFixed(2)}%`}
          </Fact>
          <Fact label="Security certificate">
            {data.sslExpires
              ? `Ends ${date(data.sslExpires)} (${daysLeft(data.sslExpires)} days)`
              : "Not known yet"}
          </Fact>
          <Fact label="Domain name">
            {data.domainExpires
              ? `Ends ${date(data.domainExpires)} (${daysLeft(data.domainExpires)} days)${data.domainManual ? ", as you entered it" : ""}`
              : "No public record. Enter the date from your domain seller."}
            <ExpiryForm
              projectId={projectId}
              value={data.domainExpires?.slice(0, 10) ?? ""}
              refresh={refresh}
            />
          </Fact>
        </dl>
      </Panel>
      <Panel labelledBy="times-title">
        <PanelHead
          id="times-title"
          title="Response time"
          actions={
            <Seg
              size="sm"
              label="Period"
              value={hours}
              onChange={setHours}
              options={[
                { value: 24, label: "24 hours" },
                { value: 168, label: "7 days" },
                { value: 336, label: "14 days" },
              ]}
            />
          }
        />
        <Times points={data.points} />
      </Panel>
      {data.events.length > 0 ? (
        <Panel labelledBy="events-title">
          <PanelHead id="events-title" title="What happened" />
          <ul className="flex flex-col gap-2 px-5 pt-1 pb-5 text-[13px]">
            {data.events.map((event, index) => (
              <li key={index}>
                <b>{new Date(event.at).toLocaleString()}</b> {event.text}
              </li>
            ))}
          </ul>
        </Panel>
      ) : null}
      {confirm ? (
        <ConfirmAction
          title="Stop watching this website?"
          confirmLabel="Stop and delete history"
          onClose={() => setConfirm(false)}
          onConfirm={() => {
            setConfirm(false);
            stop.mutate();
          }}
        >
          The response times and the list of what happened are removed.
        </ConfirmAction>
      ) : null}
    </>
  );
}

function Fact({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div>
      <dt className="text-[12px]" style={{ color: "var(--o-ink-3)" }}>
        {label}
      </dt>
      <dd className="text-[15px]">{children}</dd>
    </div>
  );
}

function ExpiryForm({
  projectId,
  value,
  refresh,
}: {
  projectId: string;
  value: string;
  refresh: () => Promise<void>;
}) {
  const save = useMutation({
    mutationFn: (next: string | null) =>
      setDomainExpiry({ projectId, date: next }),
    onSuccess: async () => {
      toast.success("Saved.");
      await refresh();
    },
    onError: () => toast.error("The date couldn't be saved."),
  });
  return (
    <form
      className="mt-2 flex flex-wrap items-center gap-2"
      onSubmit={(event) => {
        event.preventDefault();
        const next = new FormData(event.currentTarget).get("date");
        save.mutate(typeof next === "string" && next ? next : null);
      }}
    >
      <input
        key={value}
        type="date"
        name="date"
        className="o-input"
        defaultValue={value}
        aria-label="Domain end date"
      />
      <Btn size="sm" type="submit" pending={save.isPending}>
        Save date
      </Btn>
    </form>
  );
}

/** One bar per stretch of time: height is the response time, red means a failed check. */
function Times({ points }: { points: Watched["points"] }) {
  if (points.length === 0)
    return (
      <SectionMessage title="No checks in this period yet">
        The first one appears within a few minutes.
      </SectionMessage>
    );
  const peak = Math.max(1, ...points.map((point) => point.ms ?? 0));
  const failed = points.filter((point) => !point.ok).length;
  // The first few checks stay slim bars instead of filling the whole width.
  const wide = Math.max(points.length, 48);
  return (
    <figure className="p-5">
      <svg
        viewBox={`0 0 ${wide} 100`}
        preserveAspectRatio="none"
        className="h-32 w-full"
        role="img"
        aria-label={`Response time, at most ${peak} ms. ${failed} periods with a failed check.`}
      >
        {points.map((point, index) => {
          const height = point.ok
            ? Math.max(2, ((point.ms ?? 0) / peak) * 100)
            : 100;
          return (
            <rect
              key={point.at}
              x={index + 0.1}
              y={100 - height}
              width={0.8}
              height={height}
              fill={point.ok ? "var(--o-bar-on)" : "var(--o-bad)"}
            >
              <title>
                {`${new Date(point.at).toLocaleString()}: ${point.ok ? `${point.ms ?? "?"} ms` : "failed"}`}
              </title>
            </rect>
          );
        })}
      </svg>
      <figcaption className="mt-2 text-[12px]">
        {new Date(points[0].at).toLocaleString()} to{" "}
        {new Date(points[points.length - 1].at).toLocaleString()}. Slowest{" "}
        {peak} ms.
      </figcaption>
    </figure>
  );
}
