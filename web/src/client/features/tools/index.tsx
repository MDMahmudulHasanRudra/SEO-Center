import type { ComponentType } from "react";
import { PageChecker } from "@/client/features/tools/PageChecker";
import { Preview } from "@/client/features/tools/Preview";
import { BrokenLinks } from "@/client/features/tools/BrokenLinks";
import { Robots } from "@/client/features/tools/Robots";
import { Sitemap } from "@/client/features/tools/Sitemap";
import { Redirects } from "@/client/features/tools/Redirects";
import { Schema } from "@/client/features/tools/Schema";
import { Hreflang } from "@/client/features/tools/Hreflang";
import { LlmsTxt } from "@/client/features/tools/LlmsTxt";

export type ToolProps = {
  projectId: string;
  /** The address typed at the top of the page, shared by every tool. */
  url: string;
  setUrl: (url: string) => void;
};

export type FreeTool = {
  id: string;
  name: string;
  summary: string;
  Component: ComponentType<ToolProps>;
};

/** Every tool here runs on this server: no key, no cost. */
export const toolGroups: { label: string; tools: FreeTool[] }[] = [
  {
    label: "Check a page",
    tools: [
      {
        id: "page",
        name: "Page checker",
        summary: "A score for any page, with the fixes that matter most.",
        Component: PageChecker,
      },
      {
        id: "preview",
        name: "Google and social preview",
        summary: "How a page looks in Google and when someone shares it.",
        Component: Preview,
      },
      {
        id: "links",
        name: "Broken links",
        summary: "Finds links on a page that lead nowhere.",
        Component: BrokenLinks,
      },
    ],
  },
  {
    label: "Can Google and AI find me?",
    tools: [
      {
        id: "robots",
        name: "Can Google and AI read my site?",
        summary: "Which search engines and AI assistants your site lets in.",
        Component: Robots,
      },
      {
        id: "sitemap",
        name: "Sitemap check and maker",
        summary: "Checks the list of pages you give Google, or makes one.",
        Component: Sitemap,
      },
      {
        id: "redirects",
        name: "Redirects and safety",
        summary: "Where an address really leads, and how safely it is served.",
        Component: Redirects,
      },
    ],
  },
  {
    label: "Make code to paste",
    tools: [
      {
        id: "schema",
        name: "Rich result code",
        summary: "Makes and checks the code behind stars, prices and business details in Google.",
        Component: Schema,
      },
      {
        id: "hreflang",
        name: "Language versions",
        summary: "Checks the tags that tell Google which language a page is for.",
        Component: Hreflang,
      },
      {
        id: "llms",
        name: "Guide file for AI (experimental)",
        summary: "Makes an llms.txt file. Few AI services say they read it yet.",
        Component: LlmsTxt,
      },
    ],
  },
];
