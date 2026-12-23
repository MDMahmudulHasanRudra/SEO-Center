import { useEffect, useId, useRef, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";
import {
  BookmarkSimpleIcon,
  CopyIcon,
  DownloadSimpleIcon,
  MagnifyingGlassIcon,
  WarningIcon,
} from "@phosphor-icons/react";
import { toast } from "sonner";
import {
  findKeywordIdeas,
  getTopicInterest,
  type Idea,
  type IdeaGroup,
} from "@/api/keywordIdeas";
import {
  copyLines,
  DataGrid,
  fmtInt,
  Notice,
  PageFrame,
  Panel,
  PanelHead,
  SectionMessage,
  SelectionDock,
  Spinner,
  type GridColumn,
} from "@/client/components/optic";
import { ConnectCard } from "@/client/features/connect/ConnectCard";
import { useProjectMarket } from "@/client/features/projects/useProjectMarket";
import { buildCsv } from "@/client/lib/csv";
import { downloadFile } from "@/client/lib/download";
import { saveKeywords } from "@/serverFunctions/keywords";
import {
  getLanguageCode,
  getLanguageOptions,
  LOCATION_OPTIONS,
} from "@/shared/keyword-locations";
import { PlannerImport } from "./PlannerImport";

const GROUPS: { id: IdeaGroup; title: string }[] = [
  { id: "suggestions", title: "Suggestions" },
  { id: "questions", title: "Questions" },
  { id: "comparisons", title: "Comparisons" },
  { id: "az", title: "A to Z" },
];
const FIRST_ROWS = 25;
const SOURCE_NAMES: Record<string, string> = {
  google: "Google",
  youtube: "YouTube",
  bing: "Bing",
  duckduckgo: "DuckDuckGo",
};
const STRENGTH_HELP =
  "How high the phrase is offered in search boxes, and by how many of them. It is not search volume.";

type Search = {
  seed: string;
  locationCode: number;
  languageCode: string;
};
type Found = {
  search: Search;
  rows: Map<string, Idea>;
  paused: { source: string; until: string | null }[];
  asked: number;
  answered: number;
  searchConsole: boolean;
  /** The group being fetched, or null when finished. */
  step: number | null;
  failed: boolean;
};

function merge(into: Map<string, Idea>, rows: Idea[]) {
  const next = new Map(into);
  for (const row of rows) {
    const had = next.get(row.keyword);
    next.set(
      row.keyword,
      had
        ? {
            ...had,
            strength: Math.max(had.strength, row.strength),
            sources: [...new Set([...had.sources, ...row.sources])],
          }
        : row,
    );
  }
  return next;
}

/** Runs the four groups one after another, so results show up as they come. */
function useIdeas(projectId: string) {
  const [found, setFound] = useState<Found | null>(null);
  const running = useRef<AbortController | null>(null);
  useEffect(() => () => running.current?.abort(), []);

  async function run(search: Search) {
    running.current?.abort();
    const controller = new AbortController();
    running.current = controller;
    let now: Found = {
      search,
      rows: new Map(),
      paused: [],
      asked: 0,
      answered: 0,
      searchConsole: false,
      step: 0,
      failed: false,
    };
    setFound(now);
    try {
      for (const [step, group] of GROUPS.entries()) {
        const result = await findKeywordIdeas(
          { projectId, ...search, group: group.id },
          controller.signal,
        );
        if (controller.signal.aborted) return;
        now = {
          ...now,
          rows: merge(now.rows, result.rows),
          paused: result.paused,
          asked: now.asked + result.asked,
          answered: now.answered + result.answered,
          searchConsole: result.searchConsole,
          step: step + 1 < GROUPS.length ? step + 1 : null,
        };
        setFound(now);
      }
    } catch {
      if (!controller.signal.aborted)
        setFound({ ...now, step: null, failed: true });
    }
  }
  return { found, run };
}

export function KeywordIdeasPage({
  projectId,
  initialSeed,
}: {
  projectId: string;
  initialSeed: string;
}) {
  const market = useProjectMarket(projectId);
  const [seed, setSeed] = useState(initialSeed);
  const [pickedLocation, setLocation] = useState<number | null>(null);
  const [pickedLanguage, setLanguage] = useState<string | null>(null);
  const [selected, setSelected] = useState(new Set<string>());
  const [open, setOpen] = useState(new Set<IdeaGroup>());
  const [saving, setSaving] = useState(false);
  const queryClient = useQueryClient();
  const { found, run } = useIdeas(projectId);
  const ids = { seed: useId(), country: useId(), language: useId() };

  const locationCode = pickedLocation ?? market?.locationCode ?? 2840;
  const languages = getLanguageOptions(locationCode);
  const wanted =
    pickedLanguage ??
    (pickedLocation === null ? market?.languageCode : undefined);
  const languageCode =
    languages.find((l) => l.code === wanted)?.code ??
    getLanguageCode(locationCode);
  const busy = found !== null && found.step !== null;

  const interest = useQuery({
    queryKey: [
      "topicInterest",
      projectId,
      found?.search.seed,
      found?.search.languageCode,
    ],
    queryFn: () =>
      getTopicInterest({
        projectId,
        seed: found!.search.seed,
        languageCode: found!.search.languageCode,
      }),
    enabled: found !== null,
    staleTime: Infinity,
  }).data?.interest;

  const rows = [...(found?.rows.values() ?? [])];
  const chosen = rows.filter((row) => selected.has(row.keyword));

  const columns: GridColumn<Idea>[] = [
    {
      id: "keyword",
      header: "Keyword",
      width: "minmax(160px, 1fr)",
      cell: (row) => (
        <span className="break-words" lang={found?.search.languageCode}>
          {row.keyword}
        </span>
      ),
    },
    {
      id: "strength",
      header: "Suggestion strength",
      help: STRENGTH_HELP,
      width: "160px",
      align: "end",
      cell: (row) => (
        <span
          title={`Offered by ${row.sources.map((s) => SOURCE_NAMES[s] ?? s).join(", ")}`}
        >
          {row.strength}
        </span>
      ),
    },
    ...(found?.searchConsole
      ? [
          {
            id: "impressions",
            header: "Your impressions",
            help: "How often your site was shown for exactly this search in the last 28 days (Search Console). Not search volume.",
            width: "130px",
            align: "end" as const,
            hideBelow: 560,
            cell: (row: Idea) =>
              row.impressions === null ? "–" : fmtInt(row.impressions),
          },
        ]
      : []),
  ];

  async function save() {
    if (!found) return;
    setSaving(true);
    try {
      const keywords = chosen.map((row) => row.keyword);
      for (let i = 0; i < keywords.length; i += 500)
        await saveKeywords({
          data: {
            projectId,
            keywords: keywords.slice(i, i + 500),
            locationCode: found.search.locationCode,
            languageCode: found.search.languageCode,
          },
        });
      toast.success(
        `Saved ${keywords.length} keyword${keywords.length === 1 ? "" : "s"}`,
      );
      setSelected(new Set());
      void queryClient.invalidateQueries({
        queryKey: ["savedKeywords", projectId],
      });
    } catch {
      toast.error("Couldn't save the keywords. Try again.");
    } finally {
      setSaving(false);
    }
  }

  function exportCsv() {
    // The leading mark makes Excel read Bangla correctly.
    downloadFile(
      "\uFEFF" +
        buildCsv(
          [
            "Keyword",
            "Group",
            "Suggestion strength",
            "Suggested by",
            "Search Console impressions (28 days)",
          ],
          (chosen.length ? chosen : rows).map((row) => [
            row.keyword,
            GROUPS.find((g) => g.id === row.group)?.title,
            row.strength,
            row.sources.map((s) => SOURCE_NAMES[s] ?? s).join(", "),
            row.impressions,
          ]),
        ),
      "keyword-ideas.csv",
      "text/csv",
    );
  }

  const lastMonth = interest?.months.at(-1);

  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Keywords}
          description="What people type into search boxes around your topic. Free, no key needed."
        />
      }
      band={
        <form
          className="flex flex-wrap items-end gap-3"
          onSubmit={(event) => {
            event.preventDefault();
            if (!seed.trim()) return;
            setSelected(new Set());
            setOpen(new Set());
            void run({ seed: seed.trim(), locationCode, languageCode });
          }}
        >
          <label
            className="grid min-w-[200px] flex-1 gap-1 text-xs"
            htmlFor={ids.seed}
          >
            Word or phrase
            <input
              id={ids.seed}
              className="o-input"
              value={seed}
              maxLength={80}
              onChange={(event) => setSeed(event.target.value)}
              placeholder="coffee, or কফি"
            />
          </label>
          <label className="grid gap-1 text-xs" htmlFor={ids.country}>
            Country
            <select
              id={ids.country}
              className="o-input max-w-[200px]"
              value={locationCode}
              onChange={(event) => {
                setLocation(Number(event.target.value));
                setLanguage(null);
              }}
            >
              {LOCATION_OPTIONS.map((location) => (
                <option key={location.code} value={location.code}>
                  {location.label}
                </option>
              ))}
            </select>
          </label>
          <label className="grid gap-1 text-xs" htmlFor={ids.language}>
            Language
            <select
              id={ids.language}
              className="o-input"
              value={languageCode}
              onChange={(event) => setLanguage(event.target.value)}
            >
              {languages.map((language) => (
                <option key={language.code} value={language.code}>
                  {language.label}
                </option>
              ))}
            </select>
          </label>
          <button
            type="submit"
            className="o-btn o-btn-primary o-lg"
            disabled={!seed.trim()}
          >
            <MagnifyingGlassIcon aria-hidden />
            Find ideas
          </button>
        </form>
      }
      dock={
        <SelectionDock
          count={chosen.length}
          total={rows.length}
          onSelectAll={() => setSelected(new Set(rows.map((r) => r.keyword)))}
          onClear={() => setSelected(new Set())}
        >
          <button
            type="button"
            className="o-btn o-btn-quiet"
            disabled={saving}
            onClick={() => void save()}
          >
            {saving ? (
              <Spinner size="xs" />
            ) : (
              <BookmarkSimpleIcon aria-hidden />
            )}
            <span className="o-t">Save</span>
          </button>
          <button
            type="button"
            className="o-btn o-btn-quiet"
            onClick={() => void copyLines(chosen.map((r) => r.keyword))}
          >
            <CopyIcon aria-hidden />
            <span className="o-t">Copy</span>
          </button>
          <button
            type="button"
            className="o-btn o-btn-quiet"
            onClick={exportCsv}
          >
            <DownloadSimpleIcon aria-hidden />
            <span className="o-t">CSV</span>
          </button>
        </SelectionDock>
      }
    >
      {found?.paused.length ? (
        <Notice icon={WarningIcon} tone="warn" title="A source is pausing">
          {found.paused
            .map(
              (p) =>
                `${p.source} refused a request and is left alone until ${p.until ? new Date(p.until).toLocaleString() : "later"}.`,
            )
            .join(" ")}{" "}
          Results may be incomplete.
        </Notice>
      ) : null}
      {found && !busy && !found.failed && found.answered < found.asked ? (
        <Notice icon={WarningIcon} tone="warn" title="Partial results">
          Some searches got no answer: a source was unreachable, pausing or at
          its daily limit. Searching again later fills the gaps.
        </Notice>
      ) : null}
      {found?.failed ? (
        <Notice icon={WarningIcon} tone="bad" title="The search stopped">
          Something went wrong on the way. Press Find ideas to try again.
        </Notice>
      ) : null}

      {found ? (
        <>
          <p
            className="flex items-center gap-2 text-[13px] text-[var(--o-ink-2)]"
            role="status"
          >
            {busy ? (
              <>
                <Spinner size="xs" /> Looking for{" "}
                {GROUPS[found.step!].title.toLowerCase()} ({found.step! + 1} of{" "}
                {GROUPS.length}). Sources are asked slowly, so this takes a
                minute or two.
              </>
            ) : (
              `${fmtInt(rows.length)} ideas for “${found.search.seed}”. Country is a hint: suggestions can also follow where the server is.`
            )}
          </p>
          {interest && lastMonth ? (
            <Panel labelledBy="wiki-title">
              <PanelHead id="wiki-title" title="Wikipedia interest" />
              <p className="px-5 pt-1 pb-5 text-[13px]">
                <b className="text-2xl">{fmtInt(lastMonth.searchVolume)}</b>{" "}
                views of{" "}
                <a
                  className="o-link"
                  href={interest.url}
                  target="_blank"
                  rel="noreferrer"
                >
                  {interest.title}
                </a>{" "}
                in{" "}
                {new Date(lastMonth.year, lastMonth.month - 1).toLocaleString(
                  "en",
                  { month: "long", year: "numeric" },
                )}
                . This is reading interest in the topic, not search volume.
              </p>
            </Panel>
          ) : null}
          {GROUPS.map((group) => {
            const all = rows
              .filter((row) => row.group === group.id)
              .sort((a, b) => b.strength - a.strength);
            if (all.length === 0) return null;
            const shown = open.has(group.id) ? all : all.slice(0, FIRST_ROWS);
            const keys = new Set(shown.map((row) => row.keyword));
            return (
              <Panel key={group.id} labelledBy={`ideas-${group.id}`}>
                <PanelHead
                  id={`ideas-${group.id}`}
                  title={group.title}
                  count={fmtInt(all.length)}
                />
                <DataGrid
                  label={group.title}
                  columns={columns}
                  rows={shown}
                  getRowId={(row) => row.keyword}
                  selection={{
                    selected: new Set(
                      [...selected].filter((key) => keys.has(key)),
                    ),
                    onChange: (next) =>
                      setSelected(
                        new Set([
                          ...[...selected].filter((key) => !keys.has(key)),
                          ...next,
                        ]),
                      ),
                  }}
                />
                {all.length > shown.length ? (
                  <button
                    type="button"
                    className="o-btn o-btn-quiet m-2"
                    onClick={() => setOpen(new Set([...open, group.id]))}
                  >
                    Show all {fmtInt(all.length)}
                  </button>
                ) : null}
              </Panel>
            );
          })}
          {!busy && !found.failed && rows.length === 0 ? (
            <Panel>
              <SectionMessage title="No ideas came back">
                Try a shorter or more common phrase, or another language.
              </SectionMessage>
            </Panel>
          ) : null}
        </>
      ) : (
        <Panel>
          <SectionMessage
            size="page"
            icon={MagnifyingGlassIcon}
            title="Start with one word or phrase"
          >
            You get suggestions, questions, comparisons and an A to Z list from
            Google, YouTube and Bing, in the language you choose.
          </SectionMessage>
        </Panel>
      )}

      <PlannerImport
        projectId={projectId}
        locationCode={locationCode}
        languageCode={languageCode}
      />
      <ConnectCard id="dataforseo" title="Want exact search volumes?">
        Connecting DataForSEO adds monthly search volume, keyword difficulty and
        cost per click for each keyword. It is a paid service.
      </ConnectCard>
    </PageFrame>
  );
}
