import { fn } from "@/api/fn";
import type { PageWord, ToolAnswer } from "@/api/tools-page";

export type ImageRow = {
  url: string;
  alt: string | null;
  bytes: number | null;
  format: string | null;
  oldFormat: boolean;
  big: boolean;
};
export type ComparedPage = {
  ok: boolean;
  message: string | null;
  url: string;
  title: string;
  description: string;
  words: number;
  headings: { level: number; text: string }[];
  topWords: PageWord[];
};

export const checkImages = fn<
  { projectId: string; url: string },
  ToolAnswer<{ url: string; total: number; images: ImageRow[] }>
>("tools-page/checkImages");

export const comparePages = fn<
  { projectId: string; url: string; other: string },
  ToolAnswer<{ mine: ComparedPage; theirs: ComparedPage; missing: PageWord[] }>
>("tools-page/comparePages");
