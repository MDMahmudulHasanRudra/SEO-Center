import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useId, useMemo, useRef, useState } from "react";
import { toast } from "sonner";
import {
  getSiteLinks,
  importLinks,
  refreshBingLinks,
  type LinkRow,
} from "@/api/bing";
import {
  Btn,
  PageFrame,
  PageHead,
  Panel,
  PanelHead,
  SectionMessage,
} from "@/client/components/optic";
import { SafeExternalLink } from "@/client/components/SafeExternalLink";
import { ConnectCard, useConnection } from "@/client/features/connect/ConnectCard";
import { buildCsv } from "@/client/lib/csv";
import { downloadFile } from "@/client/lib/download";

const ORIGINS: Record<string, string> = {
  bing: "Bing",
  "bing-file": "Bing export",
  "google-pages": "Search Console: linking pages",
  "google-sites": "Search Console: top linking sites",
  ahrefs: "Ahrefs",
};
const originName = (origin: string) => ORIGINS[origin] ?? origin;
const plural = (n: number, word: string) =>
  `${n.toLocaleString()} ${word}${n === 1 ? "" : "s"}`;

/** Search Console and Ahrefs often save UTF-16, which a plain text read garbles. */
async function readExport(file: File) {
  const bytes = new Uint8Array(await file.arrayBuffer());
  const wide = bytes[0] === 0xff && bytes[1] === 0xfe;
  return new TextDecoder(wide ? "utf-16le" : "utf-8").decode(bytes);
}

type Filter = "all" | "new" | "lost";

/** The Backlinks page without DataForSEO: links to the project's own website. */
export function FreeLinksPage({ projectId }: { projectId: string }) {
  const queryClient = useQueryClient();
  const bing = useConnection("bing").on;
  const key = ["site-links", projectId];
  const query = useQuery({
    queryKey: key,
    queryFn: () => getSiteLinks({ projectId }),
  });
  const done = (result: { ok: boolean; message: string }) => {
    if (result.ok) toast.success(result.message);
    void queryClient.invalidateQueries({ queryKey: key });
  };
  const refresh = useMutation({
    mutationFn: () => refreshBingLinks({ projectId }),
    onSuccess: done,
    onError: () => toast.error("Couldn't ask Bing. Try again."),
  });
  const upload = useMutation({
    mutationFn: async (file: File) => {
      if (file.size > 7_000_000)
        return {
          ok: false,
          message: "That file is too big. Split it into parts under 7 MB.",
        };
      return importLinks({ projectId, text: await readExport(file) });
    },
    onSuccess: done,
    onError: () => toast.error("Couldn't read that file. Try again."),
  });

  const fileId = useId();
  const fileInput = useRef<HTMLInputElement>(null);
  const [filter, setFilter] = useState<Filter>("all");
  const [shown, setShown] = useState(50);
  const data = query.data;
  const rows = data?.rows ?? [];
  const current = rows.filter((r) => !r.lost);
  const counts = {
    all: current.length,
    new: rows.filter((r) => r.new).length,
    lost: rows.filter((r) => r.lost).length,
  };
  const sites = useMemo(() => {
    const groups = new Map<string, LinkRow[]>();
    for (const row of data?.rows ?? []) {
      if (filter === "lost" ? !row.lost : row.lost) continue;
      if (filter === "new" && !row.new) continue;
      const group = groups.get(row.website);
      if (group) group.push(row);
      else groups.set(row.website, [row]);
    }
    return [...groups].sort((a, b) => b[1].length - a[1].length);
  }, [data, filter]);
  const websites = new Set(current.map((r) => r.website)).size;

  const exportCsv = () =>
    downloadFile(
      buildCsv(
        ["Website", "Linking page", "Your page", "Link words", "Linking pages", "Found in", "Status"],
        rows.map((r) => [
          r.website,
          r.source,
          r.target,
          r.anchor,
          r.pages,
          originName(r.origin),
          r.lost ? "Lost" : r.new ? "New" : "",
        ]),
      ),
      `links-${data?.domain ?? "website"}.csv`,
      "text/csv;charset=utf-8",
    );

  const result = refresh.data ?? upload.data;

  return (
    <PageFrame
      head={
        <PageHead
          title="Links to your website"
          description="Who links to your own website, free. Neither Bing nor Google lists every link."
        />
      }
    >
      <Panel>
        <PanelHead title="Get your links" />
        <div className="flex flex-col gap-3 px-5 pt-1 pb-5">
          <div className="flex flex-wrap gap-2">
            {bing ? (
              <Btn
                variant="primary"
                pending={refresh.isPending}
                onClick={() => {
                  upload.reset();
                  refresh.mutate();
                }}
              >
                Get links from Bing
              </Btn>
            ) : null}
            <Btn
              pending={upload.isPending}
              onClick={() => fileInput.current?.click()}
            >
              Upload a link export
            </Btn>
            {rows.length > 0 ? (
              <Btn variant="quiet" onClick={exportCsv}>
                Export CSV
              </Btn>
            ) : null}
            <label htmlFor={fileId} className="sr-only">
              Link export file (CSV)
            </label>
            <input
              ref={fileInput}
              id={fileId}
              type="file"
              accept=".csv,.tsv,.txt,text/csv"
              className="sr-only"
              tabIndex={-1}
              onChange={(event) => {
                const file = event.target.files?.[0];
                event.target.value = "";
                if (!file) return;
                refresh.reset();
                upload.mutate(file);
              }}
            />
          </div>
          {result && !result.ok ? (
            <p role="alert" className="o-ws-hint o-ws-error">
              {result.message}
            </p>
          ) : null}
          <details>
            <summary className="cursor-pointer">
              Which files can I upload?
            </summary>
            <ul className="o-ws-bullets mt-2">
              <li>
                Google Search Console, set to English: open Links, press Export
                external links, then “Latest links” or “More sample links”, as
                CSV. “Top linking sites” works too.
              </li>
              <li>Bing Webmaster Tools: the download on the Backlinks page.</li>
              <li>Ahrefs: the Backlinks or Referring domains CSV.</li>
            </ul>
          </details>
          {bing === false ? (
            <ConnectCard id="bing" title="Connect Bing Webmaster Tools (free)">
              <p>
                Bing then lists links to your site with the words they use.
              </p>
            </ConnectCard>
          ) : null}
        </div>
      </Panel>

      {query.isError ? (
        <Panel>
          <SectionMessage
            tone="bad"
            title="Couldn't load your links"
            actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
          />
        </Panel>
      ) : !data ? (
        <Panel>
          <SectionMessage title="Loading your links…" />
        </Panel>
      ) : rows.length === 0 ? (
        <Panel>
          <SectionMessage title="No links here yet">
            Get them from Bing or upload an export. New and lost links show up
            from your second look on.
          </SectionMessage>
        </Panel>
      ) : (
        <Panel>
          <PanelHead
            title="Linking websites"
            count={websites}
            actions={
              <div className="flex gap-1" role="group" aria-label="Show">
                {(["all", "new", "lost"] as const).map((value) => (
                  <button
                    key={value}
                    type="button"
                    className={`o-btn o-sm ${filter === value ? "o-btn-secondary" : "o-btn-quiet"}`}
                    aria-pressed={filter === value}
                    onClick={() => {
                      setFilter(value);
                      setShown(50);
                    }}
                  >
                    {value === "all" ? "All" : value === "new" ? "New" : "Lost"}{" "}
                    {counts[value].toLocaleString()}
                  </button>
                ))}
              </div>
            }
          />
          <p className="o-ws-faint px-5 pb-2">
            {data.looks
              .map(
                (look) =>
                  `${originName(look.origin)}: looked ${new Date(look.at).toLocaleDateString()}${look.complete ? "" : " (part of the list)"}`,
              )
              .join(" · ")}
            . New and lost compare with the look before.
            {data.truncated ? " Only the first 10,000 rows are shown." : ""}
          </p>
          {sites.length === 0 ? (
            <SectionMessage
              compact
              title={
                filter === "new"
                  ? "No new links since the look before"
                  : "No lost links since the look before"
              }
            />
          ) : (
            <ul>
              {sites.slice(0, shown).map(([website, links]) => (
                <SiteRow key={website} website={website} links={links} />
              ))}
            </ul>
          )}
          {sites.length > shown ? (
            <div className="p-5">
              <Btn onClick={() => setShown(shown + 100)}>
                Show more websites
              </Btn>
            </div>
          ) : null}
        </Panel>
      )}

      <ConnectCard id="dataforseo" title="Want more than your own links?">
        <p>
          DataForSEO (paid) shows the links of any website, competitors
          included, with authority scores.
        </p>
      </ConnectCard>
    </PageFrame>
  );
}

function SiteRow({ website, links }: { website: string; links: LinkRow[] }) {
  const [open, setOpen] = useState(false);
  const pages = Math.max(0, ...links.map((l) => l.pages ?? 0));
  return (
    <li className="border-t border-[var(--o-slab-edge)]">
      <details onToggle={(event) => setOpen(event.currentTarget.open)}>
        <summary className="flex cursor-pointer justify-between gap-3 px-5 py-3">
          <span className="min-w-0 break-all">{website}</span>
          <span className="o-ws-faint shrink-0">
            {pages > 0
              ? plural(pages, "linking page")
              : plural(links.length, "link")}
          </span>
        </summary>
        {open ? (
          <ul className="flex flex-col gap-3 px-5 pb-4">
            {links.slice(0, 50).map((link) => (
              <li
                key={`${link.origin} ${link.source} ${link.target} ${link.anchor}`}
                className="min-w-0 break-all"
              >
                {link.source.includes("://") ? (
                  <SafeExternalLink
                    url={link.source}
                    label={link.source}
                    className="o-ws-ext"
                  />
                ) : (
                  <span>{link.source}</span>
                )}
                <div className="o-ws-faint">
                  {link.anchor ? `Words: “${link.anchor}” · ` : ""}
                  {link.target ? `Links to ${link.target} · ` : ""}
                  {originName(link.origin)}
                  {link.new ? " · New" : ""}
                  {link.lost ? " · Lost" : ""}
                </div>
              </li>
            ))}
            {links.length > 50 ? (
              <li className="o-ws-faint">
                {plural(links.length - 50, "more link")} in the CSV export.
              </li>
            ) : null}
          </ul>
        ) : null}
      </details>
    </li>
  );
}
