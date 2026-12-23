import type { QueryClient } from "@tanstack/react-query";
import {
  listIntegrations,
  type Integration,
  type IntegrationField,
} from "@/api/integrations";

export const integrationsQuery = {
  queryKey: ["integrations"],
  queryFn: () => listIntegrations({}),
};

type List = Awaited<ReturnType<typeof listIntegrations>>;

/** Shows a changed service at once, then lets every other page wake up with it. */
export function refreshAfterChange(client: QueryClient, item?: Integration) {
  if (item)
    client.setQueryData<List>(integrationsQuery.queryKey, (old) =>
      old
        ? {
            ...old,
            items: old.items.map((e) => (e.id === item.id ? item : e)),
          }
        : old,
    );
  return client.invalidateQueries();
}

/** Has something to show as connected. Older .env keys count though no box is set. */
export const isConnected = (item: Integration) =>
  item.status === "on" || item.fields.some((field) => field.isSet);

export const COST_LABEL = {
  free: "Free",
  freeTier: "Free plan",
  paid: "Paid",
} as const;

export function summaryLine(items: Integration[]) {
  const on = items.filter((item) => item.status === "on").length;
  const broken = items.filter((item) => item.status === "problem").length;
  if (!broken) return `${on} connected`;
  return `${on} connected, ${broken} ${broken === 1 ? "needs" : "need"} attention`;
}

/** What people paste along with a key: spaces, quotes, "NAME=" from a .env line. */
export function cleanValue(text: string) {
  const value = text
    .trim()
    .replace(/^(export\s+)?[A-Z][A-Z0-9]*_[A-Z0-9_]*\s*=\s*/, "");
  return /^(["'`]).*\1$/s.test(value) ? value.slice(1, -1).trim() : value;
}

export function patternError(field: IntegrationField, value: string) {
  if (!value || !field.pattern) return null;
  try {
    if (new RegExp(field.pattern).test(value)) return null;
  } catch {
    return null; // A .NET-only expression: the server still checks it.
  }
  return field.patternHelp ?? `${field.label} doesn't look right.`;
}
