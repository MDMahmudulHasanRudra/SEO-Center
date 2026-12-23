import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { checkPage, type PageReport, type PageWord } from "@/api/tools-page";
import { Section } from "@/client/features/settings/optic/layout";
import type { ToolProps } from "@/client/features/tools";
import { Mark, ToolStatus, UrlForm } from "@/client/features/tools/UrlForm";

export function PageChecker({ projectId, url, setUrl }: ToolProps) {
  const [keyword, setKeyword] = useState("");
  const check = useMutation({
    mutationFn: (address: string) =>
      checkPage({
        projectId,
        url: address,
        keyword: keyword.trim() || undefined,
      }),
  });
  return (
    <>
      <UrlForm
        url={url}
        setUrl={setUrl}
        onCheck={check.mutate}
        pending={check.isPending}
        button="Check page"
      >
        <label className="flex min-w-0 flex-[1_1_12rem] flex-col gap-1 text-sm">
          Search words you want to be found for (optional)
          <input
            className="o-input w-full"
            maxLength={100}
            value={keyword}
            onChange={(event) => setKeyword(event.target.value)}
          />
        </label>
      </UrlForm>
      <ToolStatus
        pending={check.isPending}
        error={check.error}
        answer={check.data}
        working="Reading the page…"
      />
      {check.data?.ok && !check.isPending ? (
        <Report report={check.data} />
      ) : null}
    </>
  );
}

function Report({ report }: { report: PageReport }) {
  return (
    <>
      <Section
        title="Our score"
        description="Our own quick measure of this one page. Google has no such score, and it does not predict your position."
      >
        <p className="flex flex-wrap items-baseline gap-x-3">
          <span className="text-5xl font-semibold tabular-nums">
            {report.score}
          </span>
          <span className="text-muted-foreground">out of 100</span>
          <span className="font-medium">{report.band}</span>
        </p>
        <p className="mt-2 text-sm break-all text-muted-foreground">
          {report.url}
        </p>
      </Section>
      <Section title="What to fix first" count={report.fixes.length}>
        {report.fixes.length === 0 ? (
          <p>Nothing stands out. Good work.</p>
        ) : (
          <ol className="flex flex-col gap-4">
            {report.fixes.map((fix) => (
              <li key={fix.id} className="flex gap-3">
                <Mark kind={fix.severity} />
                <div className="min-w-0 break-words">
                  <h3 className="font-medium">{fix.title}</h3>
                  <p className="text-sm text-muted-foreground">{fix.why}</p>
                  <p className="text-sm">
                    <b>How to fix:</b> {fix.how}
                  </p>
                </div>
              </li>
            ))}
          </ol>
        )}
      </Section>
      {report.keyword ? (
        <Section
          title="Your search words"
          description="Where they appear. This is not part of the score, and repeating them more does not help."
        >
          <ul className="flex flex-col gap-2">
            {report.keyword.map((place) => (
              <li key={place.where} className="flex gap-3">
                <Mark kind={place.found ? "good" : "info"} />
                {place.found ? "In the" : "Not in the"}{" "}
                {place.where.toLowerCase()}
              </li>
            ))}
          </ul>
        </Section>
      ) : null}
      {report.good.length > 0 ? (
        <Section title="Already good" count={report.good.length}>
          <ul className="flex flex-col gap-2">
            {report.good.map((text) => (
              <li key={text} className="flex gap-3">
                <Mark kind="good" />
                {text}
              </li>
            ))}
          </ul>
        </Section>
      ) : null}
      <Section
        title="Words used most"
        description={`${report.words} words on the page. Common filler words are left out.`}
      >
        {report.topWords.length === 0 ? (
          <p>No word is used more than once.</p>
        ) : (
          <div className="grid gap-4 sm:grid-cols-3">
            <Words title="Single words" words={report.topWords} />
            <Words title="Two words" words={report.topPairs} />
            <Words title="Three words" words={report.topTriples} />
          </div>
        )}
      </Section>
      {report.imagesWithoutDescription.length > 0 ? (
        <Section
          title="Images without a description"
          count={report.imagesWithoutDescription.length}
        >
          <ul className="flex flex-col gap-1 text-sm break-all">
            {report.imagesWithoutDescription.map((src) => (
              <li key={src}>
                <Address url={src} />
              </li>
            ))}
          </ul>
        </Section>
      ) : null}
      {report.largeImages.length > 0 ? (
        <Section title="Large images" count={report.largeImages.length}>
          <ul className="flex flex-col gap-1 text-sm break-all">
            {report.largeImages.map((image) => (
              <li key={image.url}>
                <Address url={image.url} /> (
                {Math.round(image.bytes / 1000).toLocaleString()} KB)
              </li>
            ))}
          </ul>
        </Section>
      ) : null}
    </>
  );
}

function Address({ url }: { url: string }) {
  return url.startsWith("http") ? (
    <a className="underline" href={url} target="_blank" rel="noreferrer">
      {url}
    </a>
  ) : (
    <>{url}</>
  );
}

function Words({ title, words }: { title: string; words: PageWord[] }) {
  return (
    <div>
      <h3 className="mb-1 text-sm font-medium">{title}</h3>
      {words.length === 0 ? (
        <p className="text-sm text-muted-foreground">None repeated.</p>
      ) : (
        <ul className="text-sm">
          {words.map((word) => (
            <li key={word.text} className="flex justify-between gap-3">
              <span className="min-w-0 break-words">{word.text}</span>
              <span className="shrink-0 text-muted-foreground tabular-nums">
                {word.count}× · {word.percent}%
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
