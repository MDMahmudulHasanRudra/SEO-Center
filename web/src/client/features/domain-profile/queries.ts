import { queryOptions } from "@tanstack/react-query";
import {
  getDns,
  getFirstSeen,
  getPageRank,
  getPopularity,
  getRegistration,
  getSubdomains,
  getTechnology,
  type Card,
} from "@/api/domainProfile";

/** The cards and the comparison table share these, so nothing is asked twice. */
function lookup<T>(
  kind: string,
  ask: (input: { projectId: string; site: string }) => Promise<Card<T>>,
) {
  return (projectId: string, site: string) =>
    queryOptions({
      queryKey: ["domainProfile", kind, projectId, site],
      queryFn: () => ask({ projectId, site }),
      // A failed card is asked again next time; a good one is left alone.
      staleTime: (query) => (query.state.data?.ok ? 3_600_000 : 0),
      retry: false,
      refetchOnWindowFocus: false,
    });
}

export const registrationQuery = lookup("registration", getRegistration);
export const dnsQuery = lookup("dns", getDns);
export const popularityQuery = lookup("popularity", getPopularity);
export const firstSeenQuery = lookup("firstSeen", getFirstSeen);
export const subdomainsQuery = lookup("subdomains", getSubdomains);
export const technologyQuery = lookup("technology", getTechnology);

export const pageRankQuery = (projectId: string, sites: string[]) =>
  queryOptions({
    queryKey: ["domainProfile", "pageRank", projectId, ...sites],
    queryFn: () => getPageRank({ projectId, sites }),
    staleTime: (query) => (query.state.data?.ok ? 3_600_000 : 0),
    retry: false,
    refetchOnWindowFocus: false,
  });
