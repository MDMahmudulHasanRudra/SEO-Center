import { useMutation } from "@tanstack/react-query";
import { checkRedirects, type RedirectReport } from "@/api/tools-page";
import { Section } from "@/client/features/settings/optic/layout";
import type { ToolProps } from "@/client/features/tools";
import { Mark, ToolStatus, UrlForm } from "@/client/features/tools/UrlForm";

export function Redirects({ projectId, url, setUrl }: ToolProps) {
  const check = useMutation({
    mutationFn: (address: string) =>
      checkRedirects({ projectId, url: address }),
  });
  return (
    <>
      <UrlForm
        url={url}
        setUrl={setUrl}
        onCheck={check.mutate}
        pending={check.isPending}
      />
      <ToolStatus
        pending={check.isPending}
        error={check.error}
        answer={check.data}
        working="Following the address…"
      />
      {check.data?.ok && !check.isPending ? (
        <Report report={check.data} />
      ) : null}
    </>
  );
}

const status = (code: number) =>
  code === 0
    ? "No answer"
    : code === 301 || code === 308
      ? `${code} permanent redirect`
      : code >= 300 && code < 400
        ? `${code} temporary redirect`
        : `${code}${code < 300 ? " OK" : " error"}`;

function Report({ report }: { report: RedirectReport }) {
  return (
    <>
      <Section title="Where it leads">
        <p className="break-all">
          {report.final ? (
            <>
              Final address: <b>{report.final}</b>
            </>
          ) : (
            "The address never reaches a page."
          )}
        </p>
        {report.findings.length > 0 ? (
          <ul className="mt-3 flex flex-col gap-2 break-words">
            {report.findings.map((finding) => (
              <li key={finding.text} className="flex gap-3">
                <Mark kind={finding.state === "good" ? "good" : "warning"} />
                <span className="min-w-0">{finding.text}</span>
              </li>
            ))}
          </ul>
        ) : null}
      </Section>
      <Section title="Each step" count={report.hops.length}>
        <ol className="flex list-decimal flex-col gap-2 pl-5 text-sm break-all">
          {report.hops.map((hop) => (
            <li key={hop.url}>
              {hop.url}
              <span className="block text-muted-foreground">
                {status(hop.status)} · {hop.ms} ms
              </span>
            </li>
          ))}
        </ol>
      </Section>
      <Section title="With and without www and https">
        <ul className="flex flex-col gap-2 text-sm break-all">
          {report.variants.map((variant) => (
            <li key={variant.url}>
              {variant.url}
              <span className="block text-muted-foreground">
                {variant.final
                  ? `ends at ${variant.final} (${status(variant.status ?? 0)})`
                  : "doesn't answer"}
              </span>
            </li>
          ))}
        </ul>
      </Section>
      {report.headers.length > 0 ? (
        <Section
          title="Safety basics"
          description="A few protective settings your server can send. This is not a security audit and not a ranking score."
        >
          <ul className="flex flex-col gap-3">
            {report.headers.map((header) => (
              <li key={header.name} className="flex gap-3">
                <Mark
                  kind={header.state === "warn" ? "warning" : header.state}
                />
                <div className="min-w-0 text-sm break-words">
                  <h3 className="font-medium">{header.name}</h3>
                  <p>{header.advice}</p>
                  {header.value ? (
                    <p className="text-muted-foreground break-all">
                      {header.value}
                    </p>
                  ) : null}
                </div>
              </li>
            ))}
          </ul>
        </Section>
      ) : null}
    </>
  );
}
