import { useMutation } from "@tanstack/react-query";
import { checkLinks, type LinkReport, type LinkResult } from "@/api/tools-page";
import { Section } from "@/client/features/settings/optic/layout";
import type { ToolProps } from "@/client/features/tools";
import { Mark, ToolStatus, UrlForm } from "@/client/features/tools/UrlForm";

export function BrokenLinks({ projectId, url, setUrl }: ToolProps) {
  const check = useMutation({
    mutationFn: (address: string) => checkLinks({ projectId, url: address }),
  });
  return (
    <>
      <UrlForm
        url={url}
        setUrl={setUrl}
        onCheck={check.mutate}
        pending={check.isPending}
        button="Check links"
      />
      <ToolStatus
        pending={check.isPending}
        error={check.error}
        answer={check.data}
        working="Trying each link…"
      />
      {check.data?.ok && !check.isPending ? (
        <Report report={check.data} />
      ) : null}
    </>
  );
}

function Report({ report }: { report: LinkReport }) {
  const of = (...states: LinkResult["state"][]) =>
    report.links.filter((link) => states.includes(link.state));
  const broken = of("broken");
  const unsure = of("unsure");
  const moved = of("moved");
  const summary =
    report.found === 0
      ? "This page has no links we can see."
      : `${report.links.length} links checked: ${broken.length} broken, ${unsure.length} we couldn't check, ${moved.length} moved, ${of("ok").length} fine.` +
        (report.found > report.links.length
          ? ` The page has ${report.found}; we check the first ${report.links.length}.`
          : "");
  return (
    <>
      <Section title="Result" description="This one page only.">
        <p role="status">{summary}</p>
      </Section>
      <Links
        title="Broken"
        description="These lead nowhere. Change or remove them."
        kind="critical"
        links={broken}
      />
      <Links
        title="Couldn't check"
        description="Not counted as broken: many sites refuse automated visits. Open each one to see."
        kind="info"
        links={unsure}
      />
      <Links
        title="Moved"
        description="They work, through a redirect. Linking straight to the new address is faster."
        kind="warning"
        links={moved}
      />
    </>
  );
}

function Links({
  title,
  description,
  kind,
  links,
}: {
  title: string;
  description: string;
  kind: "critical" | "warning" | "info";
  links: LinkResult[];
}) {
  if (links.length === 0) return null;
  return (
    <Section title={title} count={links.length} description={description}>
      <ul className="flex flex-col gap-3">
        {links.map((link) => (
          <li key={link.url} className="flex gap-3">
            <Mark kind={kind} />
            <div className="min-w-0 text-sm break-all">
              <a
                className="underline"
                href={link.url}
                target="_blank"
                rel="noreferrer"
              >
                {link.url}
              </a>
              <p className="text-muted-foreground">
                {[
                  link.text && `Link text: “${link.text}”`,
                  link.note,
                  link.status && `Code ${link.status}`,
                ]
                  .filter(Boolean)
                  .join(" · ")}
              </p>
              {link.finalUrl ? <p>Now at {link.finalUrl}</p> : null}
            </div>
          </li>
        ))}
      </ul>
    </Section>
  );
}
