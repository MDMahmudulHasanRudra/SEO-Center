import { fn } from "@/api/fn";

export type Idea = {
  id: string;
  topic: string;
  why: string;
  message: string | null;
};
export type Waiting = {
  id: string;
  topic: string;
  title: string;
  checks: string[];
  blocked: boolean;
  message: string | null;
  onWebsite: "waiting" | "byhand" | null;
};
export type Published = {
  id: string;
  title: string;
  url: string | null;
  sentAt: string | null;
  draft: boolean;
  result: string;
};
export type Articles = {
  aiReady: boolean;
  factCount: number;
  website: string | null;
  searchConsole: boolean;
  perWeek: number;
  paused: boolean;
  ideas: Idea[];
  writing: { id: string; topic: string }[];
  waiting: Waiting[];
  published: Published[];
};
export type Article = {
  id: string;
  topic: string;
  title: string;
  description: string;
  body: string;
  checks: string[];
  blocked: boolean;
};
type Done = { ok: boolean; message: string };
type Of = { projectId: string; id: string };

export const listArticles = fn<{ projectId: string }, Articles>(
  "articles/list",
);
export const getArticle = fn<Of, Article>("articles/get");
export const addIdea = fn<{ projectId: string; topic: string }, Done>(
  "articles/addIdea",
);
export const findIdeas = fn<{ projectId: string }, Done>("articles/findIdeas");
export const moveIdea = fn<Of & { up: boolean }, void>("articles/move");
export const rejectArticle = fn<Of, void>("articles/reject");
export const writeArticle = fn<Of, Done>("articles/write");
export const saveArticle = fn<
  Of & { title: string; description: string; body: string },
  { checks: string[]; blocked: boolean }
>("articles/save");
export const publishArticle = fn<Of & { draft: boolean }, Done>(
  "articles/publish",
);
