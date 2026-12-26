import { fn } from "@/api/fn";

export type Change = {
  id: string;
  recipe: string;
  url: string | null;
  title: string;
  reason: string;
  status:
    | "waiting"
    | "approved"
    | "applying"
    | "applied"
    | "byhand"
    | "failed"
    | "rejected"
    | "undone";
  message: string | null;
  createdAt: string;
  appliedAt: string | null;
  undoneAt: string | null;
  verdict: "early" | "helped" | "none" | "hurt" | null;
  result: string | null;
  oldTitle: string | null;
  oldDescription: string | null;
  newTitle: string | null;
  newDescription: string | null;
  linkText: string | null;
  linkTo: string | null;
  html: string | null;
  jsonLd: string | null;
  oldHtml: string | null;
};
export type ChangeList = {
  site: "wordpress" | "github" | "paste" | null;
  on: boolean;
  paused: boolean;
  ask: boolean;
  changes: Change[];
};
type Done = { ok: boolean; message: string };

export const listChanges = fn<{ projectId: string }, ChangeList>(
  "changes/list",
);
export const getChange = fn<{ projectId: string; id: string }, Change>(
  "changes/get",
);
export const approveChange = fn<{ projectId: string; id: string }, Done>(
  "changes/approve",
);
export const approveAllChanges = fn<{ projectId: string }, Done>(
  "changes/approveAll",
);
export const rejectChange = fn<{ projectId: string; id: string }, Done>(
  "changes/reject",
);
export const undoChange = fn<{ projectId: string; id: string }, Done>(
  "changes/undo",
);
export const checkPasted = fn<{ projectId: string; id: string }, Done>(
  "changes/done",
);
