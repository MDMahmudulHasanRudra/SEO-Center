import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { comparePages, type ComparedPage } from "@/api/tools-make";
import { CopyButton } from "@/client/components/optic";
import { Section } from "@/client/features/settings/optic/layout";
import type { ToolProps } from "@/client/features/tools";
import { Field } from "@/client/features/tools/fields";
import { ToolStatus, UrlForm } from "@/client/features/tools/UrlForm";

export function ComparePages({ projectId, url, setUrl }: ToolProps) {
  const [other, setOther] = useState("");
  const [asked, setAsked] = useState(false);
  const compare = useMutation({
    mutationFn: (address: string) => comparePages({ projectId, url: address, other: other.trim() }),
  });
  const data = compare.data?.ok && !compare.isPending ? compare.data : null;
  const missing = data?.missing.map((w) => `${w.text} (${w.count} times)`) ?? [];
  return (
    <>
      <UrlForm
        url={url}
        setUrl={setUrl}
        onCheck={(address) => {
          setAsked(true);
          if (other.trim()) compare.mutate(address);
        }}
        pending={compare.isPending}
        button="Compare"
      >
        <div className="min-w-0 flex-[2_1_16rem]">
          <Field label="Competitor's page address" value={other} onChange={setOther} placeholder="competitor.com/page" note={other.trim() || !asked ? undefined : "Needed to compare."} />
        </div>
      </UrlForm>
      <ToolStatus pending={compare.isPending} error={compare.error} answer={compare.data} working="Reading both pages…" />
      {data ? (
        <>
          {data.mine.ok && data.theirs.ok ? (
            <Section
              title="Words they use and you don't"
              description="Used at least twice on their page and never on yours, spelled this way. Add only what is true and useful to your readers."
              actions={missing.length ? <CopyButton value={missing.join("\n")} label="Copy words" /> : null}
            >
              {missing.length === 0 ? (
                <p className="text-sm">Nothing stands out.</p>
              ) : (
                <ul className="columns-1 gap-6 text-sm sm:columns-2">
                  {missing.map((line) => (
                    <li key={line} className="break-words">
                      {line}
                    </li>
                  ))}
                </ul>
              )}
            </Section>
          ) : null}
          <div className="grid gap-4 lg:grid-cols-2">
            <Side name="Your page" page={data.mine} />
            <Side name="Their page" page={data.theirs} />
          </div>
        </>
      ) : null}
    </>
  );
}

function Side({ name, page }: { name: string; page: ComparedPage }) {
  const headings = page.headings.map((h) => `H${h.level} ${h.text}`);
  const text = [
    page.url,
    `Title: ${page.title}`,
    `Description: ${page.description}`,
    `Words: ${page.words}`,
    ...headings,
  ].join("\n");
  return (
    <Section title={name} actions={page.ok ? <CopyButton value={text} ariaLabel={`Copy ${name}`} /> : null}>
      {!page.ok ? (
        <p role="alert" className="text-sm text-destructive">
          {page.message}
        </p>
      ) : (
        <div className="space-y-2 text-sm break-words">
          <p className="break-all text-muted-foreground">{page.url}</p>
          <p>
            <b>Title:</b> {page.title || "none"}
          </p>
          <p>
            <b>Description:</b> {page.description || "none"}
          </p>
          <p>
            <b>Words:</b> {page.words}
            {page.words < 50 ? " (very little to read; the page may need scripts to show its text)" : ""}
          </p>
          <p>
            <b>Most used:</b> {page.topWords.map((w) => w.text).join(", ") || "nothing repeated"}
          </p>
          <ul>
            {page.headings.map((h, i) => (
              <li key={i} style={{ paddingLeft: (h.level - 1) * 12 }}>
                <span className="text-muted-foreground">H{h.level}</span> {h.text}
              </li>
            ))}
          </ul>
        </div>
      )}
    </Section>
  );
}
