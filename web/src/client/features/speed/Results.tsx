import { useQuery } from "@tanstack/react-query";
import {
  getSpeedReport,
  getSpeedVitals,
  type SpeedDevice,
  type SpeedRun,
  type Vital,
} from "@/api/speed";
import { Btn, Panel, PanelHead, SectionMessage } from "@/client/components/optic";
import { ConnectCard } from "@/client/features/connect/ConnectCard";
import { ScoreRing } from "@/client/features/audit/display";
import { LAB, RATING, VITALS, labRating, plain, vitalText, when } from "./words";

function Rating({ rating }: { rating: Vital["rating"] }) {
  return (
    <span className="font-semibold" style={{ color: RATING[rating].color }}>
      {RATING[rating].word}
    </span>
  );
}

/** A small line of the last weeks; the words beside it carry the meaning. */
function Trend({ points }: { points: Vital["history"] }) {
  const values = points.flatMap((p) => (p.value == null ? [] : [p.value]));
  if (values.length < 2) return null;
  const [min, max] = [Math.min(...values), Math.max(...values)];
  const line = values
    .map(
      (v, i) =>
        `${(i / (values.length - 1)) * 120},${22 - ((v - min) / (max - min || 1)) * 20}`,
    )
    .join(" ");
  return (
    <svg width="120" height="24" role="img" aria-label="Trend over past weeks">
      <polyline
        points={line}
        fill="none"
        stroke="currentColor"
        strokeWidth="1.5"
      />
    </svg>
  );
}

export function VisitorPanel({
  projectId,
  url,
  device,
  connected,
}: {
  projectId: string;
  url: string;
  device: SpeedDevice;
  connected: boolean;
}) {
  const query = useQuery({
    queryKey: ["speed-vitals", projectId, url],
    queryFn: () => getSpeedVitals({ projectId, url }),
    enabled: connected,
  });
  const data = query.data?.[device];

  return (
    <Panel>
      <PanelHead title="What real visitors saw" />
      {!connected ? (
        <div className="px-5 pt-1 pb-5">
          <ConnectCard id="google-api" title="See real-visitor speed">
            <p>Google's numbers from people who visited your pages. Free.</p>
          </ConnectCard>
        </div>
      ) : query.isPending ? (
        <SectionMessage title="Asking Google for visitor data…" />
      ) : query.isError || !query.data.ok ? (
        <SectionMessage
          tone="bad"
          title="Visitor data could not be loaded"
          actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
        >
          {query.data?.message}
        </SectionMessage>
      ) : !data || data.vitals.length === 0 ? (
        <SectionMessage title="Google has no visitor data for this site yet">
          This is normal for smaller sites. The test results still show what to
          improve.
        </SectionMessage>
      ) : (
        <div className="p-5">
          <p className="mb-3">
            {data.scope === "site"
              ? "Not enough visits to this one page, so these are for the whole website."
              : "Visits to this page."}{" "}
            Past 28 days{data.lastDate ? `, up to ${data.lastDate}` : ""}. 3 out
            of 4 visits were at least this good.
          </p>
          <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {data.vitals.map((v) => (
              <li key={v.key}>
                <div>{VITALS[v.key]?.name ?? v.key}</div>
                <div className="text-2xl o-tnum">{vitalText(v.key, v.value)}</div>
                <Rating rating={v.rating} />
                <div>
                  <Trend points={v.history} />
                </div>
                <p>{VITALS[v.key]?.explain}</p>
              </li>
            ))}
          </ul>
        </div>
      )}
    </Panel>
  );
}

export function TestPanel({
  projectId,
  run,
}: {
  projectId: string;
  /** The latest finished or failed test for the chosen device. */
  run: SpeedRun | undefined;
}) {
  const report = useQuery({
    queryKey: ["speed-report", projectId, run?.id],
    queryFn: () => getSpeedReport({ projectId, id: run!.id }),
    enabled: run?.status === "done",
    staleTime: Infinity,
  });

  if (!run)
    return (
      <Panel>
        <SectionMessage title="Not tested yet">
          Press "Test this page" to see its scores and what to fix.
        </SectionMessage>
      </Panel>
    );
  if (run.status === "failed")
    return (
      <Panel>
        <SectionMessage tone="bad" title="This test did not work">
          {run.error}
        </SectionMessage>
      </Panel>
    );

  return (
    <>
      <Panel>
        <PanelHead title="Scores" count={when(run.createdAt)} />
        {run.source === "sample" ? (
          <p className="px-5 pt-3">These are made-up sample numbers.</p>
        ) : null}
        <div className="flex flex-wrap justify-around gap-4 px-5 pt-1 pb-5">
          <ScoreRing label="Speed" score={run.performance} />
          <ScoreRing label="Accessibility" score={run.accessibility} />
          <ScoreRing label="Best practices" score={run.bestPractices} />
          <ScoreRing label="SEO basics" score={run.seo} />
        </div>
        <ul className="grid gap-4 px-5 pb-5 sm:grid-cols-2 lg:grid-cols-3">
          {LAB.map(([key, name]) => {
            const metric = report.data?.metrics[key];
            return metric?.displayValue ? (
              <li key={key}>
                <div>{name}</div>
                <div className="text-xl o-tnum">{metric.displayValue}</div>
                {metric.score == null ? null : (
                  <Rating rating={labRating(metric.score)} />
                )}
              </li>
            ) : null;
          })}
        </ul>
      </Panel>
      <Panel>
        <PanelHead title="What to fix first" />
        {report.isPending ? (
          <SectionMessage title="Loading the advice…" />
        ) : report.isError ? (
          <SectionMessage
            tone="bad"
            title="The advice could not be loaded"
            actions={<Btn onClick={() => void report.refetch()}>Try again</Btn>}
          />
        ) : report.data.issues.length === 0 ? (
          <SectionMessage tone="ok" title="Nothing important to fix" />
        ) : (
          <ol className="px-5 pb-3">
            {report.data.issues.slice(0, 10).map((issue) => (
              <li
                key={`${issue.category}-${issue.auditKey}`}
                className="border-b border-(--o-slab-edge) py-3 last:border-0"
              >
                <details>
                  <summary className="cursor-pointer break-words">
                    <b
                      style={{
                        color:
                          issue.severity === "critical"
                            ? "var(--o-bad)"
                            : "var(--o-warn)",
                      }}
                    >
                      {issue.severity === "critical" ? "Important" : "Improve"}
                    </b>{" "}
                    {plain(issue.title)}
                    {issue.displayValue ? ` (${issue.displayValue})` : ""}
                  </summary>
                  <p className="mt-2 break-words">{plain(issue.description)}</p>
                </details>
              </li>
            ))}
          </ol>
        )}
      </Panel>
    </>
  );
}
