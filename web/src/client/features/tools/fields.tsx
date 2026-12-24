import type { ReactNode } from "react";

/** A labelled box: one line, or several when rows is given. */
export function Field({
  label,
  value,
  onChange,
  note,
  rows,
  placeholder,
}: {
  label: string;
  value: string;
  onChange: (value: string) => void;
  note?: ReactNode;
  rows?: number;
  placeholder?: string;
}) {
  return (
    <label className="flex min-w-0 flex-col gap-1 text-sm">
      {label}
      {rows ? (
        <textarea
          className="o-input w-full"
          style={{ height: "auto" }}
          rows={rows}
          placeholder={placeholder}
          value={value}
          onChange={(event) => onChange(event.target.value)}
        />
      ) : (
        <input
          className="o-input w-full"
          placeholder={placeholder}
          value={value}
          onChange={(event) => onChange(event.target.value)}
        />
      )}
      {note ? <span className="text-muted-foreground">{note}</span> : null}
    </label>
  );
}

export function Warnings({ list }: { list: string[] }) {
  if (list.length === 0) return null;
  return (
    <ul role="alert" className="mt-3 space-y-1 text-sm text-destructive">
      {list.map((warning) => (
        <li key={warning}>{warning}</li>
      ))}
    </ul>
  );
}

export const codeClass = "text-xs break-all whitespace-pre-wrap";
