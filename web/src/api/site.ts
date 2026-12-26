import { fn } from "@/api/fn";

export type SiteStatus = {
  kind: "wordpress" | "github" | "paste" | null;
  url: string | null;
  username: string | null;
  ok: boolean;
  message: string | null;
  checkedAt: string | null;
  plugin: "yoast" | "rankmath" | "aioseo" | null;
  repository: string | null;
  folder: string | null;
  domain: string | null;
};
export type SiteAnswer = {
  ok: boolean;
  message: string;
  approveUrl: string | null;
};
type Project = { projectId: string };

export const getSite = fn<Project, SiteStatus>("site/get");
export const startWordPress = fn<Project & { url: string }, SiteAnswer>(
  "site/wordpressStart",
);
export const connectWordPress = fn<
  Project & { url: string; username: string; password: string },
  SiteAnswer
>("site/wordpressPassword");
export const connectGitHub = fn<
  Project & { repository: string; token: string; folder: string },
  SiteAnswer
>("site/github");
export const pasteByHand = fn<Project, SiteAnswer>("site/paste");
export const checkSite = fn<Project, SiteAnswer>("site/check");
export const disconnectSite = fn<Project, SiteAnswer>("site/disconnect");
