import type { QueryClient } from "@tanstack/react-query";
import { useSyncExternalStore } from "react";
import {
  quickConnect,
  saveIntegration,
  type Integration,
} from "@/api/integrations";
import { integrationsQuery, refreshAfterChange } from "@/client/features/connect/connect";
import { readGoogleFile } from "@/client/features/connect/googleFile";
import { getStandardErrorMessage } from "@/client/lib/error-messages";
import type { Secret } from "./secrets";

export type Result = {
  ok: boolean;
  message: string;
  fix?: string | null;
  item?: Integration;
  choices?: { id: string; label: string; replaces: boolean }[];
  /** Services whose card helps when this could not be connected from the chat. */
  cards?: string[];
};

/** What happened to one pasted secret. Kept in memory only, never stored. */
export type Card = {
  id: string;
  projectId: string;
  mask: string;
  result: Result | null;
  choose?: (choice: string) => void;
};

let cards: Card[] = [];
const listeners = new Set<() => void>();
const set = (next: Card[]) => {
  cards = next;
  for (const listener of listeners) listener();
};
const change = (id: string, patch: Partial<Card>) =>
  set(cards.map((card) => (card.id === id ? { ...card, ...patch } : card)));
export const dismiss = (id: string) => set(cards.filter((card) => card.id !== id));

export function useCards(projectId: string) {
  const all = useSyncExternalStore(
    (listener) => {
      listeners.add(listener);
      return () => void listeners.delete(listener);
    },
    () => cards,
  );
  return all.filter((card) => card.projectId === projectId);
}

const no = (message: string, cards?: string[]): Result => ({
  ok: false,
  message,
  cards,
});

/** Works out what one secret is for and saves it there. */
async function save(
  client: QueryClient,
  secret: Secret,
  email: string | undefined,
  choice?: string,
): Promise<Result> {
  if (secret.label === "Private key")
    return no("This is a private key file. SEO Center uses Google sign-in instead.", ["google-signin"]);
  if (secret.label === "GitHub token")
    return no("A GitHub token belongs to your website. Paste it on the Website page.", ["website"]);
  if (secret.label === "Google file") {
    const file = readGoogleFile(secret.value, window.location.origin);
    if (!file || "error" in file)
      return no(file?.error ?? "This isn't a Google client file.", ["google-signin"]);
    return saveIntegration({ id: "google-signin", values: file.values });
  }
  if (secret.label === "Password") {
    // With the address next to it, this is most likely the mailbox.
    const list = await client.fetchQuery(integrationsQuery);
    const mailbox = list.items.find((item) => item.id === "mailbox");
    const address = mailbox?.fields.find((f) => /address|email|user/i.test(f.key));
    const password = mailbox?.fields.find((f) => f.kind === "secret");
    if (email && mailbox && address && password)
      return saveIntegration({
        id: mailbox.id,
        values: { [address.key]: email, [password.key]: secret.value },
      });
    return no(
      "I kept that password out of the chat. Type it in the card of the service it belongs to. For your mailbox you can also send your email address and “password: …” together.",
      ["mailbox", "website"],
    );
  }
  return quickConnect({ text: secret.value, choice });
}

async function run(
  client: QueryClient,
  id: string,
  work: () => Promise<Result>,
) {
  change(id, { result: null, choose: undefined });
  try {
    const result = await work();
    change(id, { result });
    if (result.item) void refreshAfterChange(client, result.item);
  } catch (error) {
    change(id, { result: no(getStandardErrorMessage(error)) });
  }
}

function add(client: QueryClient, projectId: string, mask: string, work: (choice?: string) => Promise<Result>) {
  const id = crypto.randomUUID();
  set([...cards, { id, projectId, mask, result: null }]);
  const attempt = (choice?: string) =>
    void run(client, id, () => work(choice)).then(() => {
      // Only while a choice is open does anything still hold the secret.
      if (cards.find((card) => card.id === id)?.result?.choices)
        change(id, { choose: attempt });
    });
  attempt();
}

export function connectSecrets(
  client: QueryClient,
  projectId: string,
  secrets: Secret[],
  text: string,
) {
  const email = /[^\s@<>()[\]:,;]+@[^\s@<>()[\]:,;]+\.[a-z]{2,}/i.exec(text)?.[0];
  for (const secret of secrets)
    add(client, projectId, secret.mask, (choice) =>
      save(client, secret, email, choice),
    );
}
