import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { Btn, CopyButton, Seg } from "@/client/components/optic";
import { checkSchema } from "@/api/tools-site";
import { areaClass, Card, Failure, SiteForm } from "@/client/features/tools/SiteForm";
import { kinds, makeSchema } from "@/client/features/tools/schemaMaker";
import type { ToolProps } from "@/client/features/tools";

export function Schema({ projectId, url, setUrl }: ToolProps) {
  const [code, setCode] = useState("");
  const check = useMutation({
    mutationFn: (input: { url?: string; code?: string }) => checkSchema({ projectId, ...input }),
  });
  const report = check.data?.ok ? check.data : null;
  return (
    <>
      <SiteForm url={url} setUrl={setUrl} pending={check.isPending} onSubmit={(address) => check.mutate({ url: address })} />
      <p className="text-sm text-muted-foreground">
        Reads the "structured data" (JSON-LD) on a page and compares it with Google's guides. It is our own check, not
        Google's test, and it does not read microdata.{" "}
        <a className="underline" href="https://search.google.com/test/rich-results" target="_blank" rel="noreferrer">
          Google's Rich Results Test
        </a>{" "}
        has the final word.
      </p>
      <details className="text-sm">
        <summary className="cursor-pointer font-medium">Or paste code to check</summary>
        <textarea className={areaClass} rows={6} aria-label="Code to check" value={code} onChange={(e) => setCode(e.target.value)} />
        <Btn size="sm" disabled={!code.trim()} pending={check.isPending} onClick={() => check.mutate({ code })}>
          Check this code
        </Btn>
      </details>
      <Failure data={check.data} error={check.error} />
      {report ? (
        <Card title={report.blocks === 0 ? "No structured data here" : `${report.items.length} items found`}>
          {report.blocks === 0 ? <p>Use the maker below to create some, then paste it into the page.</p> : null}
          {report.errors.map((error) => (
            <p key={`${error.block}${error.message}`} className="text-red-600 dark:text-red-400">
              Block {error.block}: {error.message}
            </p>
          ))}
          <ul className="space-y-3">
            {report.items.map((item, i) => (
              <li key={i}>
                <p className="font-medium">
                  {item.type}
                  {item.name ? `: ${item.name}` : ""}
                </p>
                {item.missing.length > 0 ? (
                  <p className="text-red-600 dark:text-red-400">Missing and needed: {item.missing.join(", ")}</p>
                ) : item.known ? (
                  <p>Nothing that Google's guide requires is missing.</p>
                ) : null}
                {item.recommended.length > 0 ? (
                  <p className="text-muted-foreground">Good to add: {item.recommended.join(", ")}</p>
                ) : null}
                {item.notes.map((note) => (
                  <p key={note}>{note}</p>
                ))}
              </li>
            ))}
          </ul>
        </Card>
      ) : null}
      <Maker />
    </>
  );
}

function Maker() {
  const [kind, setKind] = useState("localBusiness");
  const [values, setValues] = useState<Record<string, Record<string, string>>>({});
  const mine = values[kind] ?? {};
  const output = makeSchema(kind, mine);
  return (
    <Card title="Make the code">
      <div className="max-w-full overflow-x-auto">
        <Seg
          label="What is it about?"
          value={kind}
          onChange={setKind}
          options={Object.entries(kinds).map(([value, item]) => ({ value, label: item.label }))}
        />
      </div>
      {kinds[kind].note ? <p>{kinds[kind].note}</p> : null}
      <div className="grid gap-3 sm:grid-cols-2">
        {kinds[kind].fields.map((field) => {
          const change = (value: string) => setValues({ ...values, [kind]: { ...mine, [field.key]: value } });
          return (
            <label key={field.key} className={field.type === "lines" ? "block sm:col-span-2" : "block"}>
              {field.label}
              {field.type === "lines" ? (
                <textarea className={areaClass} rows={4} placeholder={field.hint} value={mine[field.key] ?? ""} onChange={(e) => change(e.target.value)} />
              ) : (
                <span className="o-field">
                  <input type={field.type ?? "text"} placeholder={field.hint} value={mine[field.key] ?? ""} onChange={(e) => change(e.target.value)} />
                </span>
              )}
            </label>
          );
        })}
      </div>
      {output ? (
        <>
          <pre className={`${areaClass} max-h-96 overflow-auto`}>{output}</pre>
          <p className="text-muted-foreground">
            Paste this into the page it describes. Only describe what visitors can see there.
          </p>
          <CopyButton value={output} label="Copy code" variant="primary" />
        </>
      ) : (
        <p className="text-muted-foreground">Fill in the boxes and the code appears here.</p>
      )}
    </Card>
  );
}
