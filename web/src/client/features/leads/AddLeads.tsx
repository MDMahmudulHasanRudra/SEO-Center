import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import Papa from "papaparse";
import { toast } from "sonner";
import {
  addLead,
  importLeads,
  type ImportResult,
  type LeadRow,
} from "@/api/leads";
import { Btn, GlassDialog } from "@/client/components/optic";
import {
  FIELDS,
  guessColumns,
  MOST_ROWS,
  toRows,
  type Mapping,
} from "./leadText";

type Props = { projectId: string; onClose: () => void; onAdded: () => void };

export function AddDialog({ projectId, onClose, onAdded }: Props) {
  const [lead, setLead] = useState<LeadRow>({ country: "BD" });
  const [problem, setProblem] = useState("");
  const add = useMutation({
    mutationFn: () => addLead({ projectId, lead }),
    onSuccess: (result) => {
      if (!result.ok) return setProblem(result.message);
      toast.success(result.message);
      onAdded();
      onClose();
    },
    onError: () => setProblem("That didn't save. Try again."),
  });
  return (
    <GlassDialog title="Add a lead" onClose={onClose} busy={add.isPending}>
      <form
        className="flex flex-col gap-3"
        onSubmit={(e) => {
          e.preventDefault();
          setProblem("");
          add.mutate();
        }}
      >
        {FIELDS.map((field) => (
          <label key={field.key} className="flex flex-col gap-1 text-xs">
            {field.key === "country"
              ? "Country (two letters, for phone numbers)"
              : field.label}
            <input
              className="o-input"
              value={lead[field.key] ?? ""}
              maxLength={field.key === "note" ? 2000 : 300}
              onChange={(e) =>
                setLead({ ...lead, [field.key]: e.target.value })
              }
            />
          </label>
        ))}
        {problem && <p role="alert">{problem}</p>}
        <div className="o-dialog-actions">
          <Btn variant="quiet" onClick={onClose}>
            Cancel
          </Btn>
          <Btn type="submit" variant="primary" pending={add.isPending}>
            Add
          </Btn>
        </div>
      </form>
    </GlassDialog>
  );
}

export function ImportDialog({ projectId, onClose, onAdded }: Props) {
  const [header, setHeader] = useState<string[]>([]);
  const [data, setData] = useState<string[][]>([]);
  const [mapping, setMapping] = useState<Mapping>({});
  const [country, setCountry] = useState("BD");
  const [preview, setPreview] = useState<ImportResult | null>(null);
  const [result, setResult] = useState<ImportResult | null>(null);
  const [problem, setProblem] = useState("");
  const rows = toRows(data, mapping);
  const send = useMutation({
    mutationFn: (dry: boolean) =>
      importLeads({ projectId, rows, country, preview: dry }),
    onSuccess: (answer, dry) => {
      if (dry) return setPreview(answer);
      setResult(answer);
      onAdded();
    },
    onError: () => setProblem("That didn't work. Try again."),
  });

  const read = (file: File | undefined) => {
    setProblem("");
    setPreview(null);
    setData([]);
    if (!file) return;
    if (file.size > 5_000_000)
      return setProblem("That file is too big. Use up to 5 MB.");
    Papa.parse<string[]>(file, {
      skipEmptyLines: "greedy",
      complete: ({ data: [first, ...rest] }) => {
        if (!first || rest.length === 0)
          return setProblem(
            "No rows found. The first line must name the columns.",
          );
        if (rest.length > MOST_ROWS)
          return setProblem(
            `That file has ${rest.length} rows. Use up to ${MOST_ROWS}.`,
          );
        setHeader(first);
        setData(rest);
        setMapping(guessColumns(first));
      },
      error: () => setProblem("That file couldn't be read."),
    });
  };

  return (
    <GlassDialog
      title="Import a file"
      description="A CSV file, as Excel and Google Sheets save it. Up to 5,000 rows."
      size="lg"
      onClose={onClose}
      busy={send.isPending}
    >
      {result ? (
        <div className="flex flex-col gap-3" role="status">
          <Counts answer={result} done />
          <div className="o-dialog-actions">
            <Btn variant="primary" onClick={onClose}>
              Close
            </Btn>
          </div>
        </div>
      ) : (
        <div className="flex max-h-[65vh] flex-col gap-3 overflow-y-auto">
          <input
            type="file"
            className="o-file"
            accept=".csv,text/csv"
            aria-label="CSV file"
            onChange={(e) => read(e.target.files?.[0])}
          />
          {data.length > 0 && (
            <>
              <div className="grid gap-2 sm:grid-cols-2">
                {FIELDS.map((field) => (
                  <label
                    key={field.key}
                    className="flex flex-col gap-1 text-xs"
                  >
                    {field.label}
                    <select
                      className="o-input"
                      value={mapping[field.key] ?? ""}
                      onChange={(e) => {
                        setPreview(null);
                        setMapping({
                          ...mapping,
                          [field.key]:
                            e.target.value === ""
                              ? undefined
                              : Number(e.target.value),
                        });
                      }}
                    >
                      <option value="">Not in the file</option>
                      {header.map((name, i) => (
                        <option key={i} value={i}>
                          {name || `Column ${i + 1}`}
                        </option>
                      ))}
                    </select>
                  </label>
                ))}
                <label className="flex flex-col gap-1 text-xs">
                  Country for numbers without +
                  <input
                    className="o-input"
                    maxLength={40}
                    value={country}
                    onChange={(e) => {
                      setPreview(null);
                      setCountry(e.target.value);
                    }}
                  />
                </label>
              </div>
              <div>
                <p className="pb-1 text-xs opacity-70">
                  First rows of {rows.length}:
                </p>
                <ul className="text-xs">
                  {rows.slice(0, 5).map((row, i) => (
                    <li key={i} className="truncate">
                      {Object.values(row).join(" · ") || "(empty)"}
                    </li>
                  ))}
                </ul>
              </div>
              {preview && <Counts answer={preview} />}
            </>
          )}
          {problem && <p role="alert">{problem}</p>}
          <div className="o-dialog-actions">
            <Btn variant="quiet" onClick={onClose}>
              Cancel
            </Btn>
            <Btn
              variant="primary"
              disabled={
                data.length === 0 ||
                (preview !== null && preview.added + preview.duplicates === 0)
              }
              pending={send.isPending}
              onClick={() => {
                setProblem("");
                send.mutate(preview === null);
              }}
            >
              {preview ? `Add ${preview.added} leads` : "Check the file"}
            </Btn>
          </div>
        </div>
      )}
    </GlassDialog>
  );
}

function Counts({ answer, done }: { answer: ImportResult; done?: boolean }) {
  return (
    <ul>
      <li>
        {answer.added} {done ? "added" : "new"}
      </li>
      <li>
        {answer.duplicates} already on your list
        {answer.duplicates > 0 ? " (only missing details are filled in)" : ""}
      </li>
      <li>
        {answer.blocked} left out: they asked not to be contacted
        {answer.blockedNames.length > 0
          ? ` (${answer.blockedNames.join(", ")})`
          : ""}
      </li>
      {answer.empty > 0 && <li>{answer.empty} rows with nothing to go by</li>}
    </ul>
  );
}
