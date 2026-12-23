import { useState, type FormEvent, type ReactNode } from "react";
import { useQueries, useQuery, type UseQueryResult } from "@tanstack/react-query";
import { toast } from "sonner";
import { checkSite, type Card } from "@/api/domainProfile";
import { Btn, Panel, PanelHead } from "@/client/components/optic";
import { useConnection } from "@/client/features/connect/ConnectCard";
import {
  firstSeenQuery,
  pageRankQuery,
  popularityQuery,
  registrationQuery,
  technologyQuery,
} from "./queries";

const storeKey = (projectId: string) => `domain-compare:${projectId}`;

function saved(projectId: string): string[] {
  try {
    const list: unknown = JSON.parse(
      localStorage.getItem(storeKey(projectId)) ?? "[]",
    );
    return Array.isArray(list)
      ? list.filter((s): s is string => typeof s === "string").slice(0, 3)
      : [];
  } catch {
    return [];
  }
}

export function CompareSites({
  projectId,
  own,
}: {
  projectId: string;
  own: string;
}) {
  const [others, setOthers] = useState(() => saved(projectId));
  const [typed, setTyped] = useState(() => [0, 1, 2].map((i) => others[i] ?? ""));
  const [busy, setBusy] = useState(false);

  async function compare(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    try {
      const found: string[] = [];
      for (const text of typed.filter((t) => t.trim())) {
        const answer = await checkSite({ projectId, site: text });
        if (!answer.site) {
          toast.error(`${text}: ${answer.message ?? "not a website address"}`);
          return;
        }
        if (answer.site !== own && !found.includes(answer.site))
          found.push(answer.site);
      }
      setOthers(found);
      localStorage.setItem(storeKey(projectId), JSON.stringify(found));
    } catch {
      toast.error("Couldn't check those addresses. Try again.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <Panel labelledBy="compare-title">
      <PanelHead id="compare-title" title="Compare with competitors" />
      <div className="space-y-3 px-[var(--o-pad)] pb-[var(--o-pad)]">
        <form
          onSubmit={(event) => void compare(event)}
          className="flex flex-wrap items-center gap-2"
        >
          {typed.map((value, i) => (
            <label key={i} className="o-field min-w-0 flex-1 basis-48">
              <input
                aria-label={`Competitor ${i + 1} website`}
                placeholder={`Competitor ${i + 1}, like example.com`}
                value={value}
                onChange={(event) =>
                  setTyped(
                    typed.map((old, j) => (j === i ? event.target.value : old)),
                  )
                }
              />
            </label>
          ))}
          <Btn type="submit" pending={busy}>
            Compare
          </Btn>
        </form>
        {others.length ? (
          <Table projectId={projectId} sites={[own, ...others]} />
        ) : (
          <p className="text-[var(--o-ink-3)]">
            Type up to three competitors to see them next to {own}.
          </p>
        )}
      </div>
    </Panel>
  );
}

/** A cell fills in when its own answer lands; one failure leaves the rest alone. */
function cell<T>(
  query: UseQueryResult<Card<T>> | undefined,
  show: (data: T) => ReactNode,
) {
  const card = query?.data;
  if (card?.ok && card.data) return show(card.data) ?? "Not known";
  if (query?.isFetching) return "Loading…";
  return <span title={card?.message ?? undefined}>Unavailable</span>;
}

function Table({ projectId, sites }: { projectId: string; sites: string[] }) {
  const popular = useQueries({
    queries: sites.map((s) => popularityQuery(projectId, s)),
  });
  const registered = useQueries({
    queries: sites.map((s) => registrationQuery(projectId, s)),
  });
  const seen = useQueries({
    queries: sites.map((s) => firstSeenQuery(projectId, s)),
  });
  const tech = useQueries({
    queries: sites.map((s) => technologyQuery(projectId, s)),
  });
  const { on } = useConnection("openpagerank");
  // One request for all sites, which is kinder to the free allowance.
  const ranks = useQuery({
    ...pageRankQuery(projectId, sites),
    enabled: on === true,
  });
  const rank = (i: number) =>
    ranks.data?.data?.find((r) => r.site === sites[i]);

  const rows: [string, (i: number) => ReactNode][] = [
    [
      "Popularity rank (1 is top)",
      (i) =>
        cell(popular[i], (d) =>
          d.rank == null ? "Not in top million" : `#${d.rank.toLocaleString()}`,
        ),
    ],
    ...(on
      ? ([
          [
            "Link score (0 to 10)",
            (i) => cell(ranks, () => rank(i)?.score ?? "No score"),
          ],
          [
            "Sites linking to it",
            (i) =>
              cell(ranks, () => rank(i)?.referringDomains?.toLocaleString()),
          ],
        ] satisfies [string, (i: number) => ReactNode][])
      : []),
    ["Domain registered", (i) => cell(registered[i], (d) => d.registered)],
    ["First archived", (i) => cell(seen[i], (d) => d.firstSeen)],
    [
      "Built with",
      (i) =>
        cell(tech[i], (d) =>
          d.tools.length
            ? d.tools.map((t) => t.name).join(", ")
            : "Nothing recognised",
        ),
    ],
  ];

  return (
    <>
      <div className="overflow-x-auto" tabIndex={0} role="region" aria-label="Comparison table">
        <table className="w-full min-w-[32rem] text-left text-sm">
          <thead>
            <tr>
              <td />
              {sites.map((site, i) => (
                <th key={site} scope="col" className="p-2 align-bottom">
                  {site}
                  {i === 0 ? " (yours)" : ""}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {rows.map(([label, value]) => (
              <tr key={label} className="border-t border-[var(--o-ctl-edge)]">
                <th scope="row" className="p-2 font-normal text-[var(--o-ink-3)]">
                  {label}
                </th>
                {sites.map((site, i) => (
                  <td key={site} className="p-2 align-top">
                    {value(i)}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className="text-xs text-[var(--o-ink-3)]">
        Sources: Tranco{on ? ", Open PageRank" : ""}, domain registry (RDAP),
        Internet Archive and each site's home page. These show how established a
        site is, not how much search traffic it gets.
        {on === false ? " Connect Open PageRank above to add link scores." : ""}
      </p>
    </>
  );
}
