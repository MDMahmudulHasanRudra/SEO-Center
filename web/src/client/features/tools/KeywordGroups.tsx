import { useDeferredValue, useMemo, useState } from "react";
import { CopyButton } from "@/client/components/optic";
import { Section } from "@/client/features/settings/optic/layout";
import { Field } from "@/client/features/tools/fields";
import { groupKeywords, MAX_KEYWORDS } from "@/client/features/tools/makers";

export function KeywordGroups() {
  const [text, setText] = useState("");
  const later = useDeferredValue(text);
  const result = useMemo(() => groupKeywords(later), [later]);
  const groups = [
    ...result.groups,
    ...(result.alone.length ? [{ name: "On their own", keywords: result.alone }] : []),
  ];
  // Tab separated, so it pastes into a spreadsheet as two columns.
  const all = groups.flatMap((g) => g.keywords.map((k) => `${g.name}\t${k}`)).join("\n");
  return (
    <>
      <Section
        title="Your keywords"
        description="Keywords that share a meaningful word are grouped together; where there is a choice, the most shared word wins."
      >
        <Field
          label={`One per line, up to ${MAX_KEYWORDS}`}
          rows={10}
          value={text}
          onChange={setText}
          placeholder={"red running shoes\nrunning shoes for men\nleather bag price"}
        />
      </Section>
      {result.total > 0 ? (
        <Section
          title={`${result.total} keywords, ${result.groups.length} groups`}
          description={
            result.ignored
              ? `Only the first ${MAX_KEYWORDS} are used; ${result.ignored} were left out.`
              : "One page can usually answer one group."
          }
          actions={<CopyButton value={all} label="Copy all groups" />}
        >
          <div className="grid gap-4 sm:grid-cols-2">
            {groups.map((g) => (
              <div key={g.name} className="min-w-0 text-sm">
                <div className="flex items-center justify-between gap-2">
                  <h3 className="font-medium break-words">
                    {g.name} ({g.keywords.length})
                  </h3>
                  <CopyButton value={g.keywords.join("\n")} ariaLabel={`Copy group ${g.name}`} />
                </div>
                <ul className="text-muted-foreground">
                  {g.keywords.map((k) => (
                    <li key={k} className="break-words">
                      {k}
                    </li>
                  ))}
                </ul>
              </div>
            ))}
          </div>
        </Section>
      ) : null}
    </>
  );
}
