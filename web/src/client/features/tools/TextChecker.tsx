import { useDeferredValue, useMemo, useState } from "react";
import { CopyButton } from "@/client/components/optic";
import { Section } from "@/client/features/settings/optic/layout";
import { Field } from "@/client/features/tools/fields";
import { textStats } from "@/client/features/tools/makers";

const level = (ease: number) =>
  ease >= 70 ? "easy to read" : ease >= 50 ? "fairly hard" : "hard to read";

export function TextChecker() {
  const [text, setText] = useState("");
  // Long texts: typing stays smooth while the numbers catch up.
  const later = useDeferredValue(text);
  const s = useMemo(() => textStats(later), [later]);
  const numbers: [string, string | number][] = [
    ["Words", s.words],
    ["Sentences", s.sentences],
    ["Characters", s.characters],
    ["Reading time", `about ${s.minutes} min`],
    ["Sentences over 25 words", s.longSentences],
    ...(s.ease === null ? [] : [["Reading ease (English)", `${s.ease} of 100, ${level(s.ease)}`] as [string, string]]),
  ];
  const summary = [
    ...numbers.map(([name, value]) => `${name}: ${value}`),
    ...s.repeated.map((r) => `Repeated: ${r.text} (${r.count} times)`),
  ].join("\n");
  return (
    <>
      <Section title="Your text" description="English or Bangla. It stays in your browser.">
        <Field label="Paste or write here" rows={10} value={text} onChange={setText} />
      </Section>
      {s.words > 0 ? (
        <Section title="Result" actions={<CopyButton value={summary} label="Copy result" />}>
          <dl className="grid grid-cols-2 gap-3 text-sm sm:grid-cols-3">
            {numbers.map(([name, value]) => (
              <div key={name}>
                <dt className="text-muted-foreground">{name}</dt>
                <dd className="text-lg font-semibold">{value}</dd>
              </div>
            ))}
          </dl>
          {s.ease === null ? (
            <p className="mt-3 text-sm text-muted-foreground">
              {s.bangla
                ? "There is no reading level for Bangla: the known formulas were made for English."
                : "A reading level shows for English texts of 30 words or more."}
            </p>
          ) : null}
          <h3 className="mt-4 text-sm font-medium">Repeated phrases</h3>
          {s.repeated.length === 0 ? (
            <p className="text-sm text-muted-foreground">None found.</p>
          ) : (
            <ul className="text-sm">
              {s.repeated.map((r) => (
                <li key={r.text} className="flex justify-between gap-3">
                  <span className="min-w-0 break-words">{r.text}</span>
                  <span className="shrink-0 tabular-nums">{r.count} times</span>
                </li>
              ))}
            </ul>
          )}
        </Section>
      ) : null}
    </>
  );
}
