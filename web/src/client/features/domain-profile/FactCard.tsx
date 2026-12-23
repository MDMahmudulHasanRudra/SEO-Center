import type { ReactNode } from "react";
import type { UseQueryResult } from "@tanstack/react-query";
import type { Card, Point } from "@/api/domainProfile";
import { Btn, Panel, PanelHead, SkeletonRows } from "@/client/components/optic";

/** A card that loads, fails and retries on its own, and always says where its numbers come from. */
export function FactCard<T>({
  title,
  source,
  sourceUrl,
  meaning,
  query,
  children,
}: {
  title: string;
  source: string;
  sourceUrl: string;
  meaning: string;
  query: UseQueryResult<Card<T>>;
  children: (data: T) => ReactNode;
}) {
  const card = query.data;
  return (
    <Panel className="flex min-w-0 flex-col">
      <PanelHead title={title} />
      <div className="flex-1 space-y-2 px-[var(--o-pad)] pb-3 break-words">
        {query.isFetching && !card?.ok ? (
          <SkeletonRows label={`Loading ${title}`} />
        ) : card?.ok && card.data ? (
          children(card.data)
        ) : (
          <>
            <p>{card?.message ?? "This didn't load."}</p>
            <Btn size="sm" onClick={() => void query.refetch()}>
              Try again
            </Btn>
          </>
        )}
      </div>
      <footer className="px-[var(--o-pad)] pb-[var(--o-pad)] text-xs text-[var(--o-ink-3)]">
        <p>{meaning}</p>
        <p className="mt-1">
          Source:{" "}
          <a
            className="underline"
            href={sourceUrl}
            target="_blank"
            rel="noreferrer"
          >
            {source}
          </a>
          {card?.ok && card.checkedAt
            ? ` · checked ${new Date(card.checkedAt).toLocaleDateString()}`
            : null}
        </p>
      </footer>
    </Panel>
  );
}

export function Facts({ rows }: { rows: [string, ReactNode][] }) {
  return (
    <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1">
      {rows.map(([label, value]) => (
        <div key={label} className="contents">
          <dt className="text-[var(--o-ink-3)]">{label}</dt>
          <dd className="min-w-0 break-words">{value ?? "Not known"}</dd>
        </div>
      ))}
    </dl>
  );
}

/** A small line over time. `lowerIsBetter` puts the best value at the top. */
export function Trend({
  points,
  label,
  lowerIsBetter = false,
}: {
  points: Point[];
  label: string;
  lowerIsBetter?: boolean;
}) {
  if (points.length < 2) return null;
  const values = points.map((p) => p.value);
  const min = Math.min(...values);
  const span = Math.max(...values) - min || 1;
  const line = values
    .map((value, i) => {
      const height = (value - min) / span;
      const y = 2 + 36 * (lowerIsBetter ? height : 1 - height);
      return `${(i / (values.length - 1)) * 200},${y}`;
    })
    .join(" ");
  const [first, last] = [points[0], points[points.length - 1]];
  const summary = `${label}: ${first.value.toLocaleString()} on ${first.date}, ${last.value.toLocaleString()} on ${last.date}`;
  return (
    <figure>
      <svg
        viewBox="0 0 200 40"
        preserveAspectRatio="none"
        className="h-10 w-full text-[var(--o-ink-2)]"
        role="img"
        aria-label={summary}
      >
        <polyline
          points={line}
          fill="none"
          stroke="currentColor"
          strokeWidth="1.5"
          vectorEffect="non-scaling-stroke"
        />
      </svg>
      <figcaption className="flex justify-between text-xs text-[var(--o-ink-3)]">
        <span>{first.date}</span>
        <span>{last.date}</span>
      </figcaption>
    </figure>
  );
}
