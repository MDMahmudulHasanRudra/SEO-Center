import type { LeadRow, LeadStage } from "@/api/leads";

export const STAGES: { value: LeadStage; label: string }[] = [
  { value: "new", label: "New" },
  { value: "contacted", label: "Written to" },
  { value: "replied", label: "Answered" },
  { value: "interested", label: "Interested" },
  { value: "won", label: "Won" },
  { value: "lost", label: "Lost" },
];
export const stageLabel = (stage: string) =>
  STAGES.find((s) => s.value === stage)?.label ?? stage;

export const words = (text: string) => {
  const plain = text.replaceAll("_", " ");
  return plain.charAt(0).toUpperCase() + plain.slice(1);
};

/** "new → contacted: too far" in words. */
export const eventText = (kind: string, text: string) =>
  kind === "stage"
    ? text.replace(
        /^(\w+) → (\w+)/,
        (_, from: string, to: string) =>
          `${stageLabel(from)} → ${stageLabel(to)}`,
      )
    : text;

export const date = (iso: string) =>
  new Date(iso).toLocaleDateString(undefined, {
    day: "numeric",
    month: "short",
    year: "numeric",
  });

export const MOST_ROWS = 5000;

export const FIELDS: {
  key: keyof LeadRow;
  label: string;
  names: string[];
}[] = [
  {
    key: "name",
    label: "Name",
    names: ["name", "business", "businessname", "company", "title"],
  },
  {
    key: "website",
    label: "Website",
    names: ["website", "url", "web", "site", "domain"],
  },
  {
    key: "email",
    label: "Email",
    names: ["email", "emailaddress", "mail"],
  },
  {
    key: "phone",
    label: "Phone",
    names: ["phone", "phonenumber", "mobile", "tel", "telephone", "whatsapp"],
  },
  { key: "city", label: "City", names: ["city", "town", "district"] },
  { key: "country", label: "Country", names: ["country", "countrycode"] },
  { key: "address", label: "Address", names: ["address", "street"] },
  {
    key: "category",
    label: "Kind of business",
    names: ["kind", "category", "type", "industry"],
  },
  { key: "note", label: "Note", names: ["note", "notes", "comment"] },
];

export type Mapping = Partial<Record<keyof LeadRow, number>>;

/** Which column of the file is which, by the column's name. */
export function guessColumns(header: string[]): Mapping {
  const plain = header.map((h) => h.toLowerCase().replace(/[^a-z]/g, ""));
  const mapping: Mapping = {};
  for (const field of FIELDS) {
    const at = field.names
      .map((name) => plain.indexOf(name))
      .find((index) => index >= 0);
    if (at !== undefined) mapping[field.key] = at;
  }
  return mapping;
}

export function toRows(data: string[][], mapping: Mapping): LeadRow[] {
  return data.map((cells) => {
    const row: LeadRow = {};
    for (const field of FIELDS) {
      const at = mapping[field.key];
      // Our own export puts a ' before = + - @ so a spreadsheet does not run it.
      const value =
        at === undefined
          ? ""
          : (cells[at] ?? "").trim().replace(/^'(?=\s*[=+\-@])/, "");
      if (value) row[field.key] = value;
    }
    return row;
  });
}
