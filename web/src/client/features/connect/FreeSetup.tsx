import { useState } from "react";
import type { Integration } from "@/api/integrations";
import { Btn, Panel } from "@/client/components/optic";
import { SafeExternalLink } from "@/client/components/SafeExternalLink";

const SKIPPED = "connect-skipped";
const readSkipped = (): string[] => {
  try {
    const saved: unknown = JSON.parse(localStorage.getItem(SKIPPED) ?? "[]");
    return Array.isArray(saved) ? saved.map(String) : [];
  } catch {
    return [];
  }
};

/** The free services one at a time. What is connected is skipped by itself. */
export function FreeSetup({
  items,
  onOpen,
}: {
  items: Integration[];
  onOpen: (id: string) => void;
}) {
  const [skipped, setSkipped] = useState(readSkipped);
  const list = items
    .filter((item) => item.rank !== null && item.cost !== "paid")
    .sort((a, b) => (a.rank ?? 0) - (b.rank ?? 0));
  const left = list.filter((item) => item.status !== "on");
  const current = left.find((item) => !skipped.includes(item.id));
  const minutes = left.reduce((sum, item) => sum + (item.minutes ?? 0), 0);
  const keep = (ids: string[]) => {
    setSkipped(ids);
    try {
      localStorage.setItem(SKIPPED, JSON.stringify(ids));
    } catch {
      // Private windows: skipping then lasts until the page is closed.
    }
  };
  if (list.length === 0) return null;

  return (
    <Panel className="p-4">
      {/* Open while something is left, so the next step is in front of people. */}
      <details open={Boolean(current)}>
        <summary className="cursor-pointer">
          <h2 className="inline text-base font-semibold">
            Set up everything free
          </h2>{" "}
          <span className="text-muted-foreground">
            {list.length - left.length} of {list.length} done
            {left.length ? `, about ${minutes} minutes left` : ""}
          </span>
        </summary>
        <div className="mt-3 space-y-3">
          {current ? (
            <div className="space-y-2" aria-live="polite">
              <h3 className="font-semibold">
                Next: {current.name} (about {current.minutes} minutes)
              </h3>
              <p>{current.summary}</p>
              <p className="text-muted-foreground">{current.costNote}</p>
              <ol className="list-decimal space-y-1 pl-6">
                {current.steps.map((step) => (
                  <li key={step.text}>
                    {step.text}{" "}
                    {step.url ? (
                      <SafeExternalLink
                        url={step.url}
                        label={step.urlLabel ?? "Open"}
                        className="o-ws-ext"
                      />
                    ) : null}
                  </li>
                ))}
              </ol>
              <div className="flex flex-wrap items-center gap-2">
                {current.keyPage ? (
                  <SafeExternalLink
                    url={current.keyPage}
                    label="Open the page"
                    className="o-ws-ext"
                  />
                ) : null}
                <Btn variant="primary" onClick={() => onOpen(current.id)}>
                  Enter it here
                </Btn>
                <Btn
                  variant="quiet"
                  onClick={() => keep([...skipped, current.id])}
                >
                  Skip for now
                </Btn>
              </div>
            </div>
          ) : (
            <p aria-live="polite">
              {left.length
                ? "You skipped the rest."
                : "Everything free is connected."}
            </p>
          )}
          <ul className="space-y-1">
            {list.map((item) => (
              <li key={item.id} className="flex flex-wrap gap-x-2">
                <span aria-hidden>{item.status === "on" ? "✓" : "○"}</span>
                <span>{item.name}</span>
                <span className="text-muted-foreground">
                  {item.status === "on"
                    ? "Done"
                    : skipped.includes(item.id)
                      ? "Skipped"
                      : `${item.minutes} min`}
                </span>
              </li>
            ))}
          </ul>
          {skipped.length && left.length ? (
            <Btn variant="quiet" onClick={() => keep([])}>
              Show skipped ones again
            </Btn>
          ) : null}
        </div>
      </details>
    </Panel>
  );
}
