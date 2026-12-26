import { fn } from "@/api/fn";

type P = { projectId: string };
export type Result = { ok: boolean; message: string };

export type Waiting = {
  id: string;
  leadId: string;
  leadName: string;
  email: string | null;
  subject: string | null;
  body: string;
  step: number | null;
  note: string | null;
  footer: string | null;
};
export type Talk = {
  leadId: string;
  leadName: string;
  stage: string;
  lastText: string;
  lastAt: string;
  fromThem: boolean;
  needsYou: boolean;
};
export type Message = {
  id: string;
  leadId: string;
  leadName: string;
  direction: "in" | "out";
  status: string;
  subject: string | null;
  body: string;
  error: string | null;
  at: string;
};
export type Status = {
  today: number;
  sent: number;
  reason: string;
  blockers: string[];
  ask: boolean;
  address: string | null;
};

export const listMessages = fn<
  P,
  {
    waiting: Waiting[];
    conversations: Talk[];
    sent: Message[];
    queued: number;
  }
>("messages/list");
export const messageStatus = fn<P, Status>("messages/status");
export const thread = fn<
  P & { leadId: string },
  {
    messages: Message[];
    canReply: boolean;
    why: string | null;
    canDraft: boolean;
  }
>("messages/thread");
export const replyMessage = fn<P & { leadId: string; text: string }, Result>(
  "messages/reply",
);
export const draftMessage = fn<P & { leadId: string }, Result>(
  "messages/draft",
);
export const editMessage = fn<
  P & { messageId: string; subject: string; body: string },
  Result
>("messages/edit");
export const approveMessage = fn<P & { messageId: string }, Result>(
  "messages/approve",
);
export const approveAll = fn<P, Result>("messages/approveAll");
export const rejectMessage = fn<P & { messageId: string }, Result>(
  "messages/reject",
);
