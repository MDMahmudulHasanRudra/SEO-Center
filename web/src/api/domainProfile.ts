import { fn } from "@/api/fn";

/** One card's answer: either data, or a sentence saying why not. */
export type Card<T> = {
  ok: boolean;
  message: string | null;
  data: T | null;
  checkedAt: string | null;
};
export type Registration = {
  domain: string;
  found: boolean;
  registrar: string | null;
  registered: string | null;
  expires: string | null;
  changed: string | null;
};
export type DnsFacts = {
  domain: string;
  exists: boolean;
  addresses: string[] | null;
  nameServers: string[] | null;
  dnsHost: string | null;
  network: string | null;
  mail: string[] | null;
  mailProvider: string | null;
  spf: boolean | null;
  dmarc: boolean | null;
  dmarcPolicy: string | null;
};
export type Point = { date: string; value: number };
export type Popularity = { rank: number | null; history: Point[] };
export type PageRank = {
  site: string;
  domain: string;
  found: boolean;
  score: number | null;
  position: number | null;
  referringDomains: number | null;
  history: Point[];
};
export type Archive = {
  firstSeen: string | null;
  years: number;
  url: string | null;
};
export type Subdomains = { names: string[]; total: number; partial: boolean };
export type Technology = {
  url: string;
  status: number;
  tools: { name: string; kind: string; sign: string }[];
};

type Site = { projectId: string; site: string };

export const getStart = fn<{ projectId: string }, { site: string | null }>(
  "domainProfile/start",
);
export const checkSite = fn<
  Site,
  { site: string | null; message: string | null }
>("domainProfile/check");
export const getRegistration = fn<Site, Card<Registration>>(
  "domainProfile/registration",
);
export const getDns = fn<Site, Card<DnsFacts>>("domainProfile/dns");
export const getPopularity = fn<Site, Card<Popularity>>(
  "domainProfile/popularity",
);
export const getFirstSeen = fn<Site, Card<Archive>>("domainProfile/firstSeen");
export const getSubdomains = fn<Site, Card<Subdomains>>(
  "domainProfile/subdomains",
);
export const getTechnology = fn<Site, Card<Technology>>(
  "domainProfile/technology",
);
export const getPageRank = fn<
  { projectId: string; sites: string[] },
  Card<PageRank[]>
>("domainProfile/pageRank");
