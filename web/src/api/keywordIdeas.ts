import { fn } from "@/api/fn";

export type IdeaGroup = "suggestions" | "questions" | "comparisons" | "az";

export type Idea = {
  keyword: string;
  group: IdeaGroup;
  strength: number;
  sources: string[];
  impressions: number | null;
};

export const findKeywordIdeas = fn<
  {
    projectId: string;
    seed: string;
    languageCode: string;
    locationCode: number;
    group: IdeaGroup;
  },
  {
    rows: Idea[];
    paused: { source: string; until: string | null }[];
    asked: number;
    answered: number;
    searchConsole: boolean;
  }
>("keywordIdeas/find");

export const getTopicInterest = fn<
  { projectId: string; seed: string; languageCode: string },
  {
    interest: {
      title: string;
      url: string;
      months: { year: number; month: number; searchVolume: number }[];
    } | null;
  }
>("keywordIdeas/wikipedia");

export const importPlannerFile = fn<
  {
    projectId: string;
    file: string;
    locationCode: number;
    languageCode: string;
  },
  { ok: boolean; message: string }
>("keywordIdeas/importPlanner");
