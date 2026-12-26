import { useState } from "react";
import {
  keepPreviousData,
  useMutation,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";
import { useSearch } from "@tanstack/react-router";
import { CaretLeftIcon, CaretRightIcon } from "@phosphor-icons/react";
import { toast } from "sonner";
import {
  exportLeads,
  leadBoard,
  listLeads,
  moveLead,
  type LeadFilter,
  type LeadShort,
  type LeadStage,
} from "@/api/leads";
import {
  Btn,
  DataGrid,
  PageFrame,
  Pager,
  Panel,
  PanelHead,
  SectionMessage,
  Seg,
  SkeletonRows,
  type GridColumn,
} from "@/client/components/optic";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";
import { AddDialog, ImportDialog } from "./AddLeads";
import { LeadSheet } from "./LeadSheet";
import { date, STAGES, stageLabel, words } from "./leadText";

const columns: GridColumn<LeadShort>[] = [
  {
    id: "name",
    header: "Name",
    width: "minmax(160px, 2fr)",
    sortable: true,
    cell: (l) => <span className="truncate">{l.name}</span>,
  },
  {
    id: "changed",
    header: "Stage",
    width: "110px",
    sortable: true,
    cell: (l) => stageLabel(l.stage),
  },
  {
    id: "score",
    header: "Score",
    width: "70px",
    align: "end",
    sortable: true,
    help: "How well they fit, how easy they are to reach and how much they could use your help. 0 to 100.",
    cell: (l) => l.score ?? "–",
  },
  {
    id: "city",
    header: "City",
    width: "minmax(90px, 1fr)",
    hideBelow: 720,
    cell: (l) => <span className="truncate">{l.city}</span>,
  },
  {
    id: "contact",
    header: "Contact",
    width: "minmax(140px, 1.5fr)",
    hideBelow: 560,
    cell: (l) => <span className="truncate">{l.email ?? l.phone}</span>,
  },
  {
    id: "added",
    header: "Added",
    width: "104px",
    hideBelow: 880,
    sortable: true,
    cell: (l) => date(l.createdAt),
  },
];

export function LeadsPage({ projectId }: { projectId: string }) {
  const client = useQueryClient();
  const linked = (useSearch({ strict: false }) as { lead?: string }).lead;
  const [open, setOpen] = useState<string | null>(linked ?? null);
  const [view, setView] = useState<"list" | "board">("list");
  const [filter, setFilter] = useState<LeadFilter>({
    projectId,
    sort: "score",
  });
  const [dialog, setDialog] = useState<"add" | "import" | null>(null);
  const change = (next: Partial<LeadFilter>) =>
    setFilter((f) => ({ ...f, page: 1, ...next }));

  // Also while the board shows: the numbers and the filter choices come from it.
  const list = useQuery({
    queryKey: ["leads", projectId, "list", filter],
    queryFn: () => listLeads(filter),
    placeholderData: keepPreviousData,
    refetchInterval: 60_000,
  });
  const board = useQuery({
    queryKey: ["leads", projectId, "board", filter],
    queryFn: () => leadBoard({ ...filter, stage: undefined, page: 1 }),
    placeholderData: keepPreviousData,
    refetchInterval: 60_000,
    enabled: view === "board",
  });
  const refresh = () =>
    void client.invalidateQueries({ queryKey: ["leads", projectId] });
  const move = useMutation({
    mutationFn: (to: { id: string; stage: LeadStage }) =>
      moveLead({ projectId, ...to }),
    onSuccess: refresh,
    onError: () => toast.error("That didn't move. Try again."),
  });
  const download = useMutation({
    mutationFn: () =>
      exportLeads(view === "board" ? { ...filter, stage: undefined } : filter),
    onSuccess: ({ csv, count }) => {
      // The mark at the start makes Excel read Bangla correctly.
      const url = URL.createObjectURL(
        new Blob(["\uFEFF", csv], { type: "text/csv;charset=utf-8" }),
      );
      const link = document.createElement("a");
      link.href = url;
      link.download = "leads.csv";
      link.click();
      URL.revokeObjectURL(url);
      toast.success(`Exported ${count} leads.`);
    },
    onError: () => toast.error("The file couldn't be made. Try again."),
  });

  const data = list.data;
  const filtered = !!(
    filter.search ||
    filter.stage ||
    filter.category ||
    filter.city ||
    filter.email ||
    filter.phone ||
    filter.website ||
    filter.minScore
  );

  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Customers}
          description="People and businesses that may want what you sell."
          actions={
            <>
              <Btn variant="quiet" onClick={() => setDialog("import")}>
                Import a file
              </Btn>
              <Btn
                variant="secondary"
                pending={download.isPending}
                disabled={!data?.total}
                onClick={() => download.mutate()}
              >
                Export
              </Btn>
              <Btn variant="primary" onClick={() => setDialog("add")}>
                Add one
              </Btn>
            </>
          }
        />
      }
    >
      {list.isError && !data ? (
        <Panel>
          <SectionMessage
            tone="bad"
            title="Your leads didn't load"
            actions={<Btn onClick={() => void list.refetch()}>Try again</Btn>}
          />
        </Panel>
      ) : !data ? (
        <Panel>
          <SkeletonRows label="Loading your leads" />
        </Panel>
      ) : data.numbers.all === 0 ? (
        <Panel>
          <SectionMessage
            size="page"
            title="No leads yet"
            actions={
              <Btn variant="secondary" onClick={() => setDialog("import")}>
                Import a file
              </Btn>
            }
          >
            Once the autopilot is set up it finds businesses for you and lists
            them here. You can also add your own.
          </SectionMessage>
        </Panel>
      ) : (
        <>
          <Panel>
            <dl className="grid grid-cols-2 gap-3 p-4 sm:grid-cols-5">
              {(
                [
                  ["New this week", data.numbers.newThisWeek],
                  ["Written to", data.numbers.writtenTo],
                  ["Answered", data.numbers.answered],
                  ["Interested", data.numbers.interested],
                  ["Won", data.numbers.won],
                ] as const
              ).map(([label, value]) => (
                <div key={label}>
                  <dt className="text-xs opacity-70">{label}</dt>
                  <dd className="text-2xl tabular-nums">{value}</dd>
                </div>
              ))}
            </dl>
          </Panel>
          <Panel>
            <PanelHead
              title="Leads"
              count={data.total}
              actions={
                <Seg
                  label="View"
                  size="sm"
                  value={view}
                  onChange={setView}
                  options={[
                    { value: "list", label: "List" },
                    { value: "board", label: "Board" },
                  ]}
                />
              }
            />
            <Filters
              filter={filter}
              change={change}
              cities={data.cities}
              categories={data.categories}
              board={view === "board"}
            />
            {view === "board" ? (
              <Board
                columns={board.data?.columns}
                failed={board.isError}
                busy={move.isPending}
                onOpen={setOpen}
                onMove={(id, stage) => move.mutate({ id, stage })}
              />
            ) : data.rows.length === 0 ? (
              <SectionMessage
                title={filtered ? "Nothing matches" : "Nothing here"}
                actions={
                  <Btn
                    onClick={() => setFilter({ projectId, sort: "score" })}
                  >
                    Clear the filters
                  </Btn>
                }
              />
            ) : (
              <>
                <DataGrid
                  label="Leads"
                  columns={columns}
                  rows={data.rows}
                  getRowId={(l) => l.id}
                  onRowOpen={(l) => setOpen(l.id)}
                  currentRowId={open}
                  sort={{
                    field: filter.sort ?? "score",
                    dir: filter.ascending ? "asc" : "desc",
                  }}
                  onSort={(field) =>
                    change({
                      sort: field,
                      ascending:
                        field === filter.sort
                          ? !filter.ascending
                          : field === "name",
                    })
                  }
                />
                <Pager
                  page={data.page}
                  pageCount={Math.ceil(data.total / data.pageSize)}
                  onPage={(page) => change({ page })}
                />
              </>
            )}
          </Panel>
        </>
      )}
      <LeadSheet
        projectId={projectId}
        leadId={open}
        onClose={() => setOpen(null)}
        onChanged={refresh}
      />
      {dialog === "add" && (
        <AddDialog
          projectId={projectId}
          onClose={() => setDialog(null)}
          onAdded={refresh}
        />
      )}
      {dialog === "import" && (
        <ImportDialog
          projectId={projectId}
          onClose={() => setDialog(null)}
          onAdded={refresh}
        />
      )}
    </PageFrame>
  );
}

function Filters({
  filter,
  change,
  cities,
  categories,
  board,
}: {
  filter: LeadFilter;
  change: (next: Partial<LeadFilter>) => void;
  cities: string[];
  categories: string[];
  board: boolean;
}) {
  const select = "o-input w-full sm:w-auto";
  return (
    <div className="flex flex-wrap items-center gap-2 px-4 pb-3">
      <input
        className="o-input w-full sm:w-56"
        type="search"
        aria-label="Search by name, website, email, phone or city"
        placeholder="Search"
        maxLength={100}
        value={filter.search ?? ""}
        onChange={(e) => change({ search: e.target.value })}
      />
      {!board && (
        <select
          className={select}
          aria-label="Stage"
          value={filter.stage ?? ""}
          onChange={(e) => change({ stage: e.target.value })}
        >
          <option value="">Any stage</option>
          {STAGES.map((s) => (
            <option key={s.value} value={s.value}>
              {s.label}
            </option>
          ))}
        </select>
      )}
      <select
        className={select}
        aria-label="Kind of business"
        value={filter.category ?? ""}
        onChange={(e) => change({ category: e.target.value })}
      >
        <option value="">Any kind</option>
        {categories.map((c) => (
          <option key={c} value={c}>
            {words(c)}
          </option>
        ))}
      </select>
      <select
        className={select}
        aria-label="City"
        value={filter.city ?? ""}
        onChange={(e) => change({ city: e.target.value })}
      >
        <option value="">Any city</option>
        {cities.map((c) => (
          <option key={c}>{c}</option>
        ))}
      </select>
      <select
        className={select}
        aria-label="Lowest score"
        value={filter.minScore ?? ""}
        onChange={(e) =>
          change({ minScore: Number(e.target.value) || undefined })
        }
      >
        <option value="">Any score</option>
        {[40, 60, 80].map((n) => (
          <option key={n} value={n}>
            Score {n} or more
          </option>
        ))}
      </select>
      {(
        [
          ["email", "Has email"],
          ["phone", "Has phone"],
          ["website", "Has website"],
        ] as const
      ).map(([key, label]) => (
        <label key={key} className="flex items-center gap-1.5 py-1">
          <input
            type="checkbox"
            checked={filter[key] ?? false}
            onChange={(e) => change({ [key]: e.target.checked })}
          />
          {label}
        </label>
      ))}
    </div>
  );
}

function Board({
  columns: stages,
  failed,
  busy,
  onOpen,
  onMove,
}: {
  columns?: { stage: LeadStage; total: number; rows: LeadShort[] }[];
  failed: boolean;
  busy: boolean;
  onOpen: (id: string) => void;
  onMove: (id: string, stage: LeadStage) => void;
}) {
  if (!stages)
    return failed ? (
      <SectionMessage tone="bad" title="The board didn't load" />
    ) : (
      <SkeletonRows label="Loading the board" />
    );
  return (
    <div className="flex flex-col gap-3 p-4 pt-0 sm:flex-row sm:overflow-x-auto">
      {stages.map((column, at) => (
        <section
          key={column.stage}
          className="min-w-0 sm:w-56 sm:shrink-0"
          aria-label={stageLabel(column.stage)}
        >
          <h3 className="o-sub-title pb-2">
            {stageLabel(column.stage)} ({column.total})
          </h3>
          <ul className="flex flex-col gap-2">
            {column.rows.map((lead) => (
              <li key={lead.id} className="rounded-lg border p-2">
                <button
                  type="button"
                  className="block w-full truncate text-left font-medium"
                  onClick={() => onOpen(lead.id)}
                >
                  {lead.name}
                </button>
                <div className="flex items-center gap-1">
                  <span className="min-w-0 grow truncate text-xs opacity-70">
                    {[lead.city, lead.score && `Score ${lead.score}`]
                      .filter(Boolean)
                      .join(" · ")}
                  </span>
                  {([-1, 1] as const).map((step) => {
                    const to = STAGES[at + step];
                    const Icon = step < 0 ? CaretLeftIcon : CaretRightIcon;
                    return (
                      <button
                        key={step}
                        type="button"
                        className="o-btn o-btn-quiet o-sm o-icon-btn"
                        disabled={!to || busy}
                        aria-label={
                          to
                            ? `Move ${lead.name} to ${to.label}`
                            : "No further stage"
                        }
                        title={to ? `Move to ${to.label}` : undefined}
                        onClick={() => to && onMove(lead.id, to.value)}
                      >
                        <Icon aria-hidden />
                      </button>
                    );
                  })}
                </div>
              </li>
            ))}
          </ul>
          {column.total > column.rows.length && (
            <p className="pt-2 text-xs opacity-70">
              {column.total - column.rows.length} more in the list view.
            </p>
          )}
        </section>
      ))}
    </div>
  );
}
