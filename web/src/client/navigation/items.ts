import {
  ArticleIcon,
  ChartLineIcon,
  ChatCenteredIcon,
  ChatsCircleIcon,
  MapPinIcon,
  ClipboardTextIcon,
  EnvelopeSimpleIcon,
  FileTextIcon,
  GlobeIcon,
  SquaresFourIcon,
  LinkIcon,
  GaugeIcon,
  MagnifyingGlassIcon,
  PencilLineIcon,
  PlugsConnectedIcon,
  PulseIcon,
  RobotIcon,
  TextboxIcon,
  TrendUpIcon,
  UsersThreeIcon,
  WrenchIcon,
} from "@phosphor-icons/react";
import { linkOptions } from "@tanstack/react-router";
import { GoogleGlyphMuted } from "@/client/features/gsc/GoogleGlyph";
import { SparkScanIcon } from "./SparkScanIcon";

export enum Tool {
  Audit = "Website check",
  Keywords = "Keywords",
  RankTracking = "Rankings",
  AiVisibility = "AI visibility",
  Customers = "Customers",
  Growth = "Website growth",
}

export const toolTabs = {
  [Tool.Audit]: [
    { label: "All pages", to: "/p/$projectId/audit", icon: ClipboardTextIcon },
    { label: "Speed", to: "/p/$projectId/speed", icon: GaugeIcon },
  ],
  [Tool.Keywords]: [
    { label: "Research", to: "/p/$projectId/keywords", icon: null },
    { label: "Saved", to: "/p/$projectId/saved", icon: null },
  ],
  [Tool.RankTracking]: [
    {
      label: "Google Search",
      to: "/p/$projectId/rank-tracking",
      icon: MagnifyingGlassIcon,
    },
    { label: "Google Maps", to: "/p/$projectId/local-seo", icon: MapPinIcon },
  ],
  [Tool.AiVisibility]: [
    {
      label: "Research",
      to: "/p/$projectId/ai-visibility/research",
      icon: MagnifyingGlassIcon,
    },
    {
      label: "Explorer",
      to: "/p/$projectId/prompt-explorer",
      icon: ChatCenteredIcon,
    },
    {
      label: "Tracking",
      to: "/p/$projectId/ai-visibility",
      icon: ChartLineIcon,
    },
  ],
  [Tool.Customers]: [
    { label: "Leads", to: "/p/$projectId/customers", icon: UsersThreeIcon },
    {
      label: "Messages",
      to: "/p/$projectId/customers/messages",
      icon: EnvelopeSimpleIcon,
    },
    {
      label: "Website forms",
      to: "/p/$projectId/customers/forms",
      icon: TextboxIcon,
    },
  ],
  [Tool.Growth]: [
    { label: "Changes", to: "/p/$projectId/growth", icon: PencilLineIcon },
    {
      label: "Articles",
      to: "/p/$projectId/growth/articles",
      icon: ArticleIcon,
    },
    {
      label: "Connection",
      to: "/p/$projectId/growth/website",
      icon: PlugsConnectedIcon,
    },
  ],
} as const;

type TabRoute = (typeof toolTabs)[Tool][number]["to"];

function tabKey(projectId: string, tool: Tool) {
  return `openseo:tab:${projectId}:${tool}`;
}

// Only an explicit tab choice changes the sidebar destination. Following a
// deep link, including a link to another project's report, never changes it.
export function rememberTab(projectId: string, tool: Tool, to: TabRoute) {
  try {
    localStorage.setItem(tabKey(projectId, tool), to);
  } catch {
    // Navigation still works when browser storage is unavailable.
  }
}

function sidebarDestination(projectId: string, tool: Tool) {
  const tabs = toolTabs[tool];
  const initial =
    tool === Tool.AiVisibility ? "/p/$projectId/ai-visibility" : tabs[0].to;
  try {
    const saved = localStorage.getItem(tabKey(projectId, tool));
    return tabs.find((tab) => tab.to === saved)?.to ?? initial;
  } catch {
    return initial;
  }
}

export function getProjectNavGroups(
  projectId: string,
  hasAgentAccess: boolean,
) {
  const params = { projectId };
  return [
    {
      label: null,
      items: linkOptions([
        {
          label: "Home",
          to: "/p/$projectId",
          params,
          icon: SquaresFourIcon,
          activeOptions: { exact: true },
        },
        {
          label: "AI assistant",
          to: "/agent",
          search: { project: projectId },
          icon: ChatsCircleIcon,
        },
        {
          label: "Reports",
          to: "/p/$projectId/reports",
          params,
          icon: FileTextIcon,
        },
      ]).filter((item) => item.to !== "/agent" || hasAgentAccess),
    },
    {
      label: "Autopilot",
      items: linkOptions([
        {
          label: "Overview",
          to: "/p/$projectId/autopilot",
          params,
          icon: RobotIcon,
        },
        {
          label: Tool.Customers,
          to: sidebarDestination(projectId, Tool.Customers),
          params,
          icon: UsersThreeIcon,
        },
        {
          label: Tool.Growth,
          to: sidebarDestination(projectId, Tool.Growth),
          params,
          icon: PencilLineIcon,
        },
      ]),
    },
    {
      label: "My website",
      items: linkOptions([
        {
          label: "Google results",
          to: "/p/$projectId/search-performance",
          params,
          icon: GoogleGlyphMuted,
        },
        {
          label: Tool.RankTracking,
          to: sidebarDestination(projectId, Tool.RankTracking),
          params,
          icon: TrendUpIcon,
        },
        {
          label: Tool.Audit,
          to: sidebarDestination(projectId, Tool.Audit),
          params,
          icon: ClipboardTextIcon,
        },
        {
          label: "Site monitor",
          to: "/p/$projectId/monitor",
          params,
          icon: PulseIcon,
        },
      ]),
    },
    {
      label: "Research",
      items: linkOptions([
        {
          label: Tool.Keywords,
          to: sidebarDestination(projectId, Tool.Keywords),
          params,
          icon: MagnifyingGlassIcon,
        },
        {
          label: Tool.AiVisibility,
          to: sidebarDestination(projectId, Tool.AiVisibility),
          params,
          icon: SparkScanIcon,
        },
        {
          label: "Competitors",
          to: "/p/$projectId/domain",
          params,
          icon: GlobeIcon,
        },
        {
          label: "Backlinks",
          to: "/p/$projectId/backlinks",
          params,
          icon: LinkIcon,
        },
      ]),
    },
    {
      label: "Tools",
      items: linkOptions([
        {
          label: "Free tools",
          to: "/p/$projectId/free-tools",
          params,
          icon: WrenchIcon,
        },
        {
          label: "Integrations",
          to: "/p/$projectId/integrations",
          params,
          icon: PlugsConnectedIcon,
        },
      ]),
    },
  ];
}
