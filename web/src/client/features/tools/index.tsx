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
import { TitleMaker } from "@/client/features/tools/TitleMaker";
import { RobotsMaker } from "@/client/features/tools/RobotsMaker";
import { RedirectMaker } from "@/client/features/tools/RedirectMaker";
import { ImageChecker } from "@/client/features/tools/ImageChecker";
import { TextChecker } from "@/client/features/tools/TextChecker";
import { KeywordGroups } from "@/client/features/tools/KeywordGroups";
import { UtmMaker } from "@/client/features/tools/UtmMaker";
import { ComparePages } from "@/client/features/tools/ComparePages";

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

/** Every tool here runs on this server or in the browser: no key, no cost. */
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
      {
        id: "images",
        name: "Image checker",
        summary: "Pictures with no description, large files and old formats.",
        Component: ImageChecker,
      },
      {
        id: "compare",
        name: "Compare with a competitor",
        summary: "Their headings, words and topics next to yours.",
        Component: ComparePages,
      },
    ],
  },
  {
    label: "Check a site",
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
      {
        id: "hreflang",
        name: "Language versions",
        summary: "Checks the tags that tell Google which language a page is for.",
        Component: Hreflang,
      },
    ],
  },
  {
    label: "Write and plan",
    tools: [
      {
        id: "title",
        name: "Title and description maker",
        summary: "Write them and see how long they look in Google.",
        Component: TitleMaker,
      },
      {
        id: "text",
        name: "Text checker",
        summary: "Words, reading time and repeated phrases, in English or Bangla.",
        Component: TextChecker,
      },
      {
        id: "groups",
        name: "Keyword grouping",
        summary: "Paste a list and get it sorted into groups.",
        Component: KeywordGroups,
      },
      {
        id: "utm",
        name: "Campaign link maker",
        summary: "Links that show where your visitors came from.",
        Component: UtmMaker,
      },
    ],
  },
  {
    label: "Make files",
    tools: [
      {
        id: "schema",
        name: "Rich result code",
        summary: "Makes and checks the code behind stars, prices and business details in Google.",
        Component: Schema,
      },
      {
        id: "llms",
        name: "Guide file for AI (experimental)",
        summary: "Makes an llms.txt file. Few AI services say they read it yet.",
        Component: LlmsTxt,
      },
      {
        id: "robotsfile",
        name: "robots.txt maker",
        summary: "The file that tells search engines what to leave alone.",
        Component: RobotsMaker,
      },
      {
        id: "rules",
        name: "Redirect rule maker",
        summary: "Send old addresses to new ones: Apache, Nginx or Cloudflare.",
        Component: RedirectMaker,
      },
    ],
  },
];
