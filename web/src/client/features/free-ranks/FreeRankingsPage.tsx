import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import {
  BroadcastIcon,
  DownloadSimpleIcon,
  MagnifyingGlassIcon,
  PlusIcon,
  TrashIcon,
  WarningIcon,
} from "@phosphor-icons/react";
import {
  getFreeRankHistory,
  getFreeRanks,
  refreshFreeRanks,
  removeFreeRanks,
  setFreeRankPlace,
  type FreeRankKeyword,
} from "@/api/freeRanks";
import {
  Btn,
  ConfirmAction,
  DataGrid,
  ExportMenu,
  fmtInt,
  PageFrame,
  Panel,
  PanelHead,
  Seg,
  SectionMessage,
  SelectionDock,
  type GridColumn,
  type GridSort,
} from "@/client/components/optic";
import { ConnectCard, useConnection } from "@/client/features/connect/ConnectCard";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";
import { GoogleConnectionCard } from "@/client/features/integrations/GoogleConnectionCard";
import { buildCsv, type CsvValue } from "@/client/lib/csv";
import { downloadFile } from "@/client/lib/download";
import { getStandardErrorMessage } from "@/client/lib/error-messages";
import { AddKeywordsDialog } from "./AddKeywordsDialog";
import { LiveCheckDialog } from "./LiveCheckDialog";
import { Sparkline } from "./Sparkline";

type Show = "all" | "up" | "down" | "top" | "unseen";

const matches: Record<Show, (k: FreeRankKeyword) => boolean> = {
  all: () => true,
  up: (k) => (k.numbers.change7 ?? 0) > 0,
  down: (k) => (k.numbers.change7 ?? 0) < 0,
  top: (k) => k.numbers.position !== null && k.numbers.position <= 10,
  unseen: (k) => !k.pending && k.numbers.position === null,
};

const day = (value: string) =>
  new Date(value).toLocaleDateString(undefined, {
    day: "numeric",
    month: "short",
  });

function Change({ value }: { value: number | null }) {
  if (value === null) return <span className="text-[var(--o-ink-3)]">–</span>;
  if (value === 0) return <span>0</span>;
  return (
    <span style={{ color: `var(--o-${value > 0 ? "good" : "bad"})` }}>
      <span aria-label={value > 0 ? "up" : "down"}>{value > 0 ? "▲" : "▼"}</span>{" "}
      {Math.abs(value)}
    </span>
  );
}

function sortValue(k: FreeRankKeyword, field: string): number | string | null {
  if (field === "keyword") return k.keyword;
  const n = k.numbers;
  if (field === "position") return n.position;
  if (field === "change7") return n.change7;
  if (field === "change28") return n.change28;
  if (field === "clicks") return n.clicks;
  return n.impressions;
}

/** Rankings without a paid data provider: Search Console averages, plus optional live checks. */
export function FreeRankingsPage({ projectId }: { projectId: string }) {
  const queryClient = useQueryClient();
  const google = useConnection("google-signin");
  const [adding, setAdding] = useState(false);
  const [checking, setChecking] = useState<FreeRankKeyword[] | null>(null);
  const [removing, setRemoving] = useState<string[] | null>(null);
  const [selected, setSelected] = useState(new Set<string>());
  const [search, setSearch] = useState("");
  const [show, setShow] = useState<Show>("all");
  const [sort, setSort] = useState<GridSort>({
    field: "impressions",
    dir: "desc",
  });
  const query = useQuery({
    queryKey: ["freeRanks", projectId],
    queryFn: () => getFreeRanks({ projectId }),
    refetchInterval: (q) => (q.state.data?.syncing ? 4000 : false),
  });
  const refresh = () =>
    queryClient.invalidateQueries({ queryKey: ["freeRanks", projectId] });
  const onError = (error: unknown) =>
    toast.error(getStandardErrorMessage(error));
  const remove = useMutation({
    mutationFn: (ids: string[]) => removeFreeRanks({ projectId, ids }),
    onSuccess: () => {
      setSelected(new Set());
      setRemoving(null);
      void refresh();
    },
    onError,
  });
  const place = useMutation({
    mutationFn: (ownCountryOnly: boolean) =>
      setFreeRankPlace({ projectId, ownCountryOnly }),
    onSuccess: refresh,
    onError,
  });
  const retry = useMutation({
    mutationFn: () => refreshFreeRanks({ projectId }),
    onSuccess: refresh,
    onError,
  });

  const data = query.data;
  const all = data?.keywords ?? [];
  const rows = all.filter(
    (k) => k.keyword.includes(search.trim().toLowerCase()) && matches[show](k),
  );
  rows.sort((a, b) => {
      const [x, y] = [sortValue(a, sort.field), sortValue(b, sort.field)];
      // Unknown stays at the bottom whichever way the column is sorted.
      if (x === null || y === null) return x === y ? 0 : x === null ? 1 : -1;
      const order =
        typeof x === "string" ? x.localeCompare(String(y)) : x - Number(y);
      return sort.dir === "asc" ? order : -order;
  });
  const chosen = all.filter((k) => selected.has(k.id));

  const download = (name: string, headers: string[], lines: CsvValue[][]) =>
    downloadFile(buildCsv(headers, lines), name, "text/csv");
  const exportTable = () =>
    download(
      "rankings.csv",
      [
        "Keyword",
        "Average position (Search Console), last 7 days",
        "Change over 7 days",
        "Change over 28 days",
        "Best page",
        "Clicks, 28 days",
        "Impressions, 28 days",
        "Data up to",
        "Live position",
        "Live checked at",
        "Live place",
        "Live device",
      ],
      rows.map((k) => [
        k.keyword,
        k.numbers.position ?? (k.pending ? "" : "not seen"),
        k.numbers.change7,
        k.numbers.change28,
        k.page,
        k.numbers.clicks,
        k.numbers.impressions,
        data?.dataDay,
        k.check
          ? (k.check.position ?? `not in first ${k.check.pages * 10}`)
          : "",
        k.check?.checkedAt,
        k.check ? (k.check.place ?? k.check.country) : "",
        k.check?.device,
      ]),
    );
  const exportDays = () =>
    getFreeRankHistory({ projectId }).then(
      (days) =>
        download(
          "rankings-by-day.csv",
          [
            "Keyword",
            "Date",
            "Average position (Search Console)",
            "Clicks",
            "Impressions",
          ],
          days.map((d) => [
            d.keyword,
            d.date,
            d.position,
            d.clicks,
            d.impressions,
          ]),
        ),
      onError,
    );

  const columns: GridColumn<FreeRankKeyword>[] = [
    {
      id: "keyword",
      header: "Keyword",
      width: "minmax(96px, 2fr)",
      sortable: true,
      cell: (k) => <span title={k.keyword}>{k.keyword}</span>,
    },
    {
      id: "position",
      header: "Avg. position",
      help: "Average position (Search Console) over the last 7 days of data. 1 is the top.",
      width: "92px",
      align: "end",
      sortable: true,
      cell: (k) =>
        k.pending && k.numbers.position === null ? (
          <span className="text-[var(--o-ink-3)]">Fetching…</span>
        ) : k.numbers.position === null ? (
          <span
            className="text-[var(--o-ink-3)]"
            title="Google reported no views of your site for this search in these 7 days. That does not mean you do not rank."
          >
            Not seen
          </span>
        ) : (
          <b
            title={
              k.numbers.latestDay
                ? `Latest day seen: ${k.numbers.latestPosition} on ${day(k.numbers.latestDay)}`
                : undefined
            }
          >
            {k.numbers.position.toFixed(1)}
          </b>
        ),
    },
    {
      id: "change7",
      header: "7 days",
      help: "Against the 7 days before",
      width: "64px",
      align: "end",
      sortable: true,
      cell: (k) => <Change value={k.numbers.change7} />,
    },
    {
      id: "change28",
      header: "28 days",
      help: "Average of the last 28 days against the 28 before",
      width: "72px",
      hideBelow: 480,
      align: "end",
      sortable: true,
      cell: (k) => <Change value={k.numbers.change28} />,
    },
    {
      id: "chart",
      header: "Last 90 days",
      width: "132px",
      hideBelow: 720,
      cell: (k) => <Sparkline values={k.numbers.chart} />,
    },
    {
      id: "page",
      header: "Best page",
      help: "The page Google showed most for this search in the last 28 days",
      width: "minmax(120px, 1fr)",
      hideBelow: 1080,
      cell: (k) =>
        k.page ? (
          <a
            className="o-link block truncate"
            href={k.page}
            target="_blank"
            rel="noreferrer"
            title={k.page}
          >
            {k.page.replace(/^https?:\/\/[^/]+/, "") || "/"}
          </a>
        ) : (
          <span className="text-[var(--o-ink-3)]">–</span>
        ),
    },
    {
      id: "clicks",
      header: "Clicks",
      help: "Last 28 days",
      width: "64px",
      hideBelow: 840,
      align: "end",
      sortable: true,
      cell: (k) => fmtInt(k.numbers.clicks),
    },
    {
      id: "impressions",
      header: "Impressions",
      help: "How often your site was shown, last 28 days",
      width: "100px",
      hideBelow: 600,
      align: "end",
      sortable: true,
      cell: (k) => fmtInt(k.numbers.impressions),
    },
    {
      id: "live",
      header: "Live check",
      width: "minmax(150px, 1fr)",
      hideBelow: 960,
      cell: (k) =>
        k.check ? (
          <span
            title={`${k.check.url ?? ""} ${k.check.place ?? k.check.country}`}
          >
            {k.check.position === null
              ? `Not in first ${k.check.pages * 10}`
              : `Number ${k.check.position}`}
            <span className="text-[var(--o-ink-3)]">
              {" · "}
              {day(k.check.checkedAt)} ·{" "}
              {k.check.place ?? k.check.country} ·{" "}
              {k.check.device === "mobile" ? "phone" : "computer"}
            </span>
          </span>
        ) : (
          <span className="text-[var(--o-ink-3)]">–</span>
        ),
    },
  ];

  // With no keywords yet, the message below holds the one button.
  const actions = all.length ? (
    <Btn
      variant="primary"
      icon={<PlusIcon aria-hidden />}
      onClick={() => setAdding(true)}
    >
      Add keywords
    </Btn>
  ) : null;

  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.RankTracking}
          description={
            data?.dataDay
              ? `Average positions from Search Console, up to ${day(data.dataDay)}. Google runs 2 to 3 days behind.`
              : "Daily average positions from Search Console. The numbers are averages, 2 to 3 days old."
          }
          actions={actions}
        />
      }
      dock={
        <SelectionDock
          count={chosen.length}
          total={rows.length}
          onSelectAll={() => setSelected(new Set(rows.map((k) => k.id)))}
          onClear={() => setSelected(new Set())}
        >
          <button
            type="button"
            className="o-btn o-btn-quiet"
            onClick={() => setChecking(chosen)}
          >
            <BroadcastIcon aria-hidden />
            <span className="o-t">Check live now</span>
          </button>
          <button
            type="button"
            className="o-btn o-btn-quiet"
            onClick={() => setRemoving(chosen.map((k) => k.id))}
          >
            <TrashIcon aria-hidden />
            <span className="o-t">Remove</span>
          </button>
        </SelectionDock>
      }
    >
      {google.on === false ? (
        <Panel>
          <ConnectCard id="google-signin" title="Connect Google">
            Free. It lets the app read your real positions from Search Console.
            After that, choose this website's property right here.
          </ConnectCard>
        </Panel>
      ) : null}
      {data && !data.connected && google.on ? (
        <GoogleConnectionCard
          provider="gsc"
          projectId={projectId}
          prominent
          onDone={() => void refresh()}
        />
      ) : null}
      {data?.error ? (
        <Panel>
          <SectionMessage
            icon={WarningIcon}
            tone="warn"
            title={data.error}
            actions={
              <Btn pending={retry.isPending} onClick={() => retry.mutate()}>
                Try again
              </Btn>
            }
          >
            What was fetched before stays below.
          </SectionMessage>
          {data.connected ? (
            <GoogleConnectionCard provider="gsc" projectId={projectId} />
          ) : null}
        </Panel>
      ) : null}
      {query.isError && !data ? (
        <Panel>
          <SectionMessage
            icon={WarningIcon}
            tone="bad"
            title="The rankings did not load"
            actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
          >
            {getStandardErrorMessage(query.error)}
          </SectionMessage>
        </Panel>
      ) : data && all.length === 0 ? (
        <Panel>
          <SectionMessage
            size="page"
            icon={MagnifyingGlassIcon}
            title="Follow your positions on Google"
            actions={
              <Btn variant="primary" onClick={() => setAdding(true)}>
                Add keywords
              </Btn>
            }
          >
            Type or paste the searches you care about, or pick them from the ones
            Search Console already reports. Past months are filled in by itself.
          </SectionMessage>
        </Panel>
      ) : (
        <Panel>
          <PanelHead
            title="Keywords"
            count={fmtInt(rows.length)}
            actions={
              <>
                <Btn
                  variant="secondary"
                  size="sm"
                  icon={<BroadcastIcon aria-hidden />}
                  onClick={() => setChecking(chosen.length ? chosen : rows)}
                  disabled={rows.length === 0}
                >
                  Check live now
                </Btn>
                <ExportMenu
                  label={`Export ${rows.length} keywords`}
                  formats={["csv"]}
                  onExport={exportTable}
                  disabled={rows.length === 0}
                />
                <Btn
                  variant="quiet"
                  size="sm"
                  icon={<DownloadSimpleIcon aria-hidden />}
                  onClick={() => void exportDays()}
                >
                  Every day (CSV)
                </Btn>
              </>
            }
          />
          <div className="flex flex-wrap items-center gap-3 px-5 py-3">
            <input
              className="o-input w-full max-w-60"
              aria-label="Find a keyword"
              placeholder="Find a keyword"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
            <Seg
              label="Show"
              size="sm"
              value={show}
              onChange={setShow}
              options={[
                { value: "all", label: "All" },
                { value: "up", label: "Up" },
                { value: "down", label: "Down" },
                { value: "top", label: "Top 10" },
                { value: "unseen", label: "Not seen" },
              ]}
            />
            {data?.connected ? (
              <label className="flex items-center gap-2">
                Searches from
                <select
                  className="o-input"
                  value={data.ownCountryOnly ? "own" : "all"}
                  disabled={place.isPending}
                  onChange={(event) =>
                    place.mutate(event.target.value === "own")
                  }
                >
                  <option value="all">all countries</option>
                  <option value="own">{data.ownCountry} only</option>
                </select>
              </label>
            ) : null}
            {data?.syncing ? (
              <span role="status" className="text-[var(--o-ink-3)]">
                Reading Search Console, past months included…
              </span>
            ) : null}
          </div>
          <DataGrid
            label="Keyword rankings"
            columns={columns}
            rows={rows}
            getRowId={(k) => k.id}
            loading={query.isPending}
            sort={sort}
            onSort={(field) =>
              setSort((now) => ({
                field,
                dir:
                  now.field === field
                    ? now.dir === "asc"
                      ? "desc"
                      : "asc"
                    : field === "keyword" || field === "position"
                      ? "asc"
                      : "desc",
              }))
            }
            selection={{ selected, onChange: setSelected }}
            rowActions={(k) => (
              <button
                type="button"
                className="o-btn o-btn-quiet o-sm o-icon-btn"
                aria-label={`Check ${k.keyword} live now`}
                onClick={() => setChecking([k])}
              >
                <BroadcastIcon aria-hidden />
              </button>
            )}
            actionsWidth="48px"
            actionsVisible
          />
          {data && rows.length === 0 ? (
            <p className="px-5 py-4">No keyword matches this filter.</p>
          ) : null}
          <p className="px-5 py-3 text-[var(--o-ink-3)]">
            “Not seen” means Google reported no views of your site for that
            search in those days, not that you do not rank.
          </p>
        </Panel>
      )}
      {adding ? (
        <AddKeywordsDialog
          projectId={projectId}
          connected={data?.connected ?? false}
          onClose={() => setAdding(false)}
        />
      ) : null}
      {checking && data ? (
        <LiveCheckDialog
          projectId={projectId}
          keywords={checking}
          live={data.live}
          country={data.ownCountry}
          onClose={() => {
            setChecking(null);
            void refresh();
          }}
        />
      ) : null}
      {removing ? (
        <ConfirmAction
          title={`Remove ${removing.length} ${removing.length === 1 ? "keyword" : "keywords"}?`}
          confirmLabel="Remove"
          pending={remove.isPending}
          onConfirm={() => remove.mutate(removing)}
          onClose={() => setRemoving(null)}
        >
          Their history and live checks are deleted from this app.
        </ConfirmAction>
      ) : null}
    </PageFrame>
  );
}
