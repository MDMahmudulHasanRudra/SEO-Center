import { useState } from "react";
import { DownloadSimpleIcon } from "@phosphor-icons/react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Btn, CopyButton, Switch } from "@/client/components/optic";
import { downloadFile } from "@/client/lib/download";
import { checkRobots, getBots, type BotGroup, type Verdict } from "@/api/tools-site";
import { areaClass, Card, Failure, SiteForm } from "@/client/features/tools/SiteForm";
import type { ToolProps } from "@/client/features/tools";

const groups: { id: BotGroup; title: string; about: string }[] = [
  { id: "search", title: "Search engines", about: "Blocking one of these takes you out of its search results." },
  { id: "aiSearch", title: "AI search", about: "Blocking these means AI answers may not show or link to your site." },
  { id: "aiUser", title: "AI, when a person asks", about: "These fetch a page because someone asked an assistant about it." },
  { id: "aiTraining", title: "AI training", about: "These collect text to train AI. Blocking them is your choice, not an error." },
];

export function Robots({ projectId, url, setUrl }: ToolProps) {
  const check = useMutation({
    mutationFn: (address: string) => checkRobots({ projectId, url: address }),
  });
  const report = check.data?.ok ? check.data : null;
  return (
    <>
      <SiteForm url={url} setUrl={setUrl} pending={check.isPending} onSubmit={check.mutate} />
      <p className="text-sm text-muted-foreground">
        Type your site, or one page of it, to see who may read it.
      </p>
      <Failure data={check.data} error={check.error} />
      {report ? (
        <>
          <Card title="Your robots.txt">
            <p>
              {report.summary}{" "}
              <a className="underline" href={report.robotsUrl} target="_blank" rel="noreferrer">
                Open the file
              </a>
            </p>
            {report.warnings.map((warning) => (
              <p key={warning}>{warning}</p>
            ))}
            {report.rows.length > 0 ? (
              <p className="text-muted-foreground">
                This only reads robots.txt. A firewall or CDN can still block a bot that the file allows.
              </p>
            ) : null}
            {report.text ? (
              <details>
                <summary className="cursor-pointer font-medium">Show the file</summary>
                <pre className="mt-2 max-h-72 overflow-auto whitespace-pre-wrap break-all text-xs">{report.text}</pre>
              </details>
            ) : null}
          </Card>
          {report.rows.length > 0
            ? groups.map((group) => (
                <Card key={group.id} title={group.title}>
                  <p className="text-muted-foreground">{group.about}</p>
                  <ul className="divide-y divide-border">
                    {report.rows
                      .filter((row) => row.group === group.id)
                      .map((row) => (
                        <li key={row.name} className="py-2">
                          <p className="font-medium">
                            {row.name} <span className="font-normal text-muted-foreground">({row.owner})</span>
                          </p>
                          <Line label="Home page" verdict={row.home} />
                          {row.page ? <Line label="Your page" verdict={row.page} /> : null}
                          {row.note ? <p className="text-muted-foreground">{row.note}</p> : null}
                        </li>
                      ))}
                  </ul>
                </Card>
              ))
            : null}
          {report.rows.length > 0 ? (
            <p className="text-xs text-muted-foreground">Bot names checked on {report.checkedOn}.</p>
          ) : null}
        </>
      ) : null}
      <Maker
        projectId={projectId}
        sitemap={report ? (report.sitemaps[0] ?? new URL("/sitemap.xml", report.robotsUrl).href) : ""}
      />
    </>
  );
}

function Line({ label, verdict }: { label: string; verdict: Verdict }) {
  return (
    <p>
      {label}:{" "}
      <b className={verdict.allowed ? "text-green-700 dark:text-green-400" : "text-red-600 dark:text-red-400"}>
        {verdict.allowed ? "Allowed" : "Blocked"}
      </b>{" "}
      <span className="break-all text-muted-foreground">
        {verdict.line
          ? `by line ${verdict.lineNumber}: "${verdict.line}" (rules for ${verdict.group})`
          : "no rule mentions it"}
      </span>
    </p>
  );
}

const switches: { group: BotGroup; label: string }[] = [
  { group: "aiTraining", label: "Block AI training bots" },
  { group: "aiSearch", label: "Block AI search bots" },
  { group: "aiUser", label: "Block AI assistants that fetch a page when asked" },
];

function Maker({ projectId, sitemap }: { projectId: string; sitemap: string }) {
  const bots = useQuery({ queryKey: ["tools-bots"], queryFn: () => getBots({ projectId }) });
  const [blocked, setBlocked] = useState<BotGroup[]>([]);
  const [folders, setFolders] = useState("");
  const [typed, setSitemap] = useState<string | null>(null);
  const map = typed ?? sitemap;

  const paths = folders
    .split("\n")
    .map((line) => line.trim())
    .filter(Boolean)
    .map((line) => `Disallow: ${line.startsWith("/") ? line : `/${line}`}`);
  const names = (bots.data ?? []).filter((bot) => blocked.includes(bot.group)).map((bot) => `User-agent: ${bot.name}`);
  const text = [
    ["User-agent: *", ...(paths.length ? paths : ["Disallow:"])].join("\n"),
    names.length ? [...names, "Disallow: /"].join("\n") : "",
    map.trim() ? `Sitemap: ${map.trim()}` : "",
  ]
    .filter(Boolean)
    .join("\n\n")
    .concat("\n");

  return (
    <Card title="Make a robots.txt">
      <p className="text-muted-foreground">
        Search engines stay welcome. Put the file at the top of your site, as /robots.txt. It replaces the one you
        have, so copy over any rules you still need.
      </p>
      {switches.map((item) => (
        <label key={item.group} className="flex items-center gap-3">
          <Switch
            aria-label={item.label}
            checked={blocked.includes(item.group)}
            onCheckedChange={(on) =>
              setBlocked(on ? [...blocked, item.group] : blocked.filter((g) => g !== item.group))
            }
          />
          {item.label}
        </label>
      ))}
      <label className="block">
        Folders no bot should visit (one per line, such as /cart)
        <textarea className={areaClass} rows={3} value={folders} onChange={(e) => setFolders(e.target.value)} />
      </label>
      <label className="block">
        Sitemap address
        <span className="o-field">
          <input value={map} placeholder="https://example.com/sitemap.xml" onChange={(e) => setSitemap(e.target.value)} />
        </span>
      </label>
      <pre aria-label="Your new robots.txt" className={`${areaClass} max-h-72 overflow-auto`}>{text}</pre>
      <div className="flex flex-wrap gap-2">
        <CopyButton value={text} />
        <Btn size="sm" icon={<DownloadSimpleIcon aria-hidden />} onClick={() => downloadFile(text, "robots.txt", "text/plain")}>
          Download
        </Btn>
      </div>
    </Card>
  );
}
