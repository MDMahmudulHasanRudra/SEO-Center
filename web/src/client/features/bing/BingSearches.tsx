import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { getBingSearches } from "@/api/bing";
import { Btn, Panel, PanelHead, SectionMessage } from "@/client/components/optic";
import { ConnectCard, useConnection } from "@/client/features/connect/ConnectCard";

/** What people searched on Bing to find this website. Kept apart from Google's numbers. */
export function BingSearches({ projectId }: { projectId: string }) {
  const on = useConnection("bing").on;
  const [all, setAll] = useState(false);
  const query = useQuery({
    queryKey: ["bing-searches", projectId],
    queryFn: () => getBingSearches({ projectId }),
    enabled: on === true,
  });
  if (on === null) return null;
  if (!on)
    return (
      <ConnectCard id="bing" title="See your Bing searches too (free)">
        <p>Searches, clicks and position on Bing for your own website.</p>
      </ConnectCard>
    );
  const data = query.data;
  const rows = data?.rows ?? [];
  return (
    <Panel>
      <PanelHead title="Bing searches" />
      {query.isError || (data && !data.ok) ? (
        <SectionMessage
          compact
          tone="warn"
          title={data?.message ?? "Couldn't load Bing searches."}
          actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
        />
      ) : !data ? (
        <SectionMessage compact title="Asking Bing…" />
      ) : rows.length === 0 ? (
        <SectionMessage compact title="Bing has no searches for your site yet" />
      ) : (
        <>
          <p className="o-ws-faint px-5 pb-2">
            From Bing, not Google
            {data.from ? `, added up from ${data.from} to ${data.to}` : ""}.
          </p>
          <div className="overflow-x-auto px-5 pb-4">
            <table className="w-full text-left">
              <thead className="o-ws-faint">
                <tr>
                  <th className="py-1 pr-3">Search</th>
                  <th className="py-1 pr-3 text-right">Clicks</th>
                  <th className="py-1 pr-3 text-right">Impressions</th>
                  <th className="py-1 text-right">Position</th>
                </tr>
              </thead>
              <tbody>
                {rows.slice(0, all ? rows.length : 10).map((row) => (
                  <tr
                    key={row.query}
                    className="border-t border-[var(--o-slab-edge)]"
                  >
                    <td className="py-1.5 pr-3 break-all">{row.query}</td>
                    <td className="py-1.5 pr-3 text-right">
                      {row.clicks.toLocaleString()}
                    </td>
                    <td className="py-1.5 pr-3 text-right">
                      {row.impressions.toLocaleString()}
                    </td>
                    <td className="py-1.5 text-right">{row.position ?? "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {!all && rows.length > 10 ? (
            <div className="px-5 pb-4">
              <Btn size="sm" onClick={() => setAll(true)}>
                Show all {rows.length}
              </Btn>
            </div>
          ) : null}
        </>
      )}
    </Panel>
  );
}
