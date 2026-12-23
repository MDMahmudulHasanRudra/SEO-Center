import { useQuery } from "@tanstack/react-query";
import { Panel, PanelHead } from "@/client/components/optic";
import { ConnectCard, useConnection } from "@/client/features/connect/ConnectCard";
import { FactCard, Facts, Trend } from "./FactCard";
import {
  dnsQuery,
  firstSeenQuery,
  pageRankQuery,
  popularityQuery,
  registrationQuery,
  subdomainsQuery,
  technologyQuery,
} from "./queries";

type Props = { projectId: string; site: string };

export function ProfileCards(props: Props) {
  return (
    <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3">
      <AgeCard {...props} />
      <PopularityCard {...props} />
      <PageRankCard {...props} />
      <DnsCard {...props} />
      <FirstSeenCard {...props} />
      <TechnologyCard {...props} />
      <SubdomainsCard {...props} />
    </div>
  );
}

function AgeCard({ projectId, site }: Props) {
  return (
    <FactCard
      title="Age and registrar"
      source="domain registry (RDAP)"
      sourceUrl="https://rdap.org"
      meaning="When the domain name was registered and who it was bought through. An old name does not by itself rank better, and some country endings publish nothing."
      query={useQuery(registrationQuery(projectId, site))}
    >
      {(data) =>
        data.found ? (
          <Facts
            rows={[
              ["Domain", data.domain],
              ["Registered", data.registered],
              ["Expires", data.expires],
              ["Last changed", data.changed],
              ["Registrar", data.registrar],
            ]}
          />
        ) : (
          <p>
            No registration record for {data.domain}. It may not be registered,
            or its ending does not publish one.
          </p>
        )
      }
    </FactCard>
  );
}

function PopularityCard({ projectId, site }: Props) {
  return (
    <FactCard
      title="Popularity rank"
      source="Tranco list"
      sourceUrl="https://tranco-list.eu"
      meaning="Where the site sits among the million most visited, as estimated from several public traffic lists. 1 is the most popular. It is not a visitor count or a Google ranking."
      query={useQuery(popularityQuery(projectId, site))}
    >
      {(data) =>
        data.rank == null ? (
          <p>Not among the top million sites. That is normal for most sites.</p>
        ) : (
          <>
            <p className="text-2xl font-semibold">
              #{data.rank.toLocaleString()}
            </p>
            <Trend
              points={data.history}
              label="Popularity rank"
              lowerIsBetter
            />
          </>
        )
      }
    </FactCard>
  );
}

function PageRankCard({ projectId, site }: Props) {
  const { on } = useConnection("openpagerank");
  const query = useQuery({
    ...pageRankQuery(projectId, [site]),
    enabled: on === true,
  });
  if (on === false)
    return (
      <Panel className="min-w-0">
        <PanelHead title="Link score" />
        <div className="px-[var(--o-pad)] pb-[var(--o-pad)]">
          <ConnectCard id="openpagerank" title="Connect Open PageRank (free)">
            <p>
              Adds a 0 to 10 score for how well linked-to a website is, with its
              history. A free key works from one internet address only.
            </p>
          </ConnectCard>
        </div>
      </Panel>
    );
  return (
    <FactCard
      title="Link score"
      source="Open PageRank"
      sourceUrl="https://openpagerank.keywordseverywhere.com"
      meaning="How well linked-to the site is, from 0 to 10, worked out from a public crawl of the web. It is not Google's score, nor another company's authority rating, and it lags by weeks."
      query={query}
    >
      {([data]) =>
        data?.found ? (
          <>
            <p className="text-2xl font-semibold">
              {data.score ?? "Not known"}
              <span className="text-sm font-normal"> out of 10</span>
            </p>
            <Facts
              rows={[
                ["Sites linking to it", data.referringDomains?.toLocaleString()],
                ["Position", data.position?.toLocaleString()],
              ]}
            />
            {data.domain !== site ? <p>This is for {data.domain}.</p> : null}
            <Trend points={data.history} label="Link score" />
          </>
        ) : (
          <p>Open PageRank has no score for this site yet.</p>
        )
      }
    </FactCard>
  );
}

const yesNo = (value: boolean | null, yes: string, no: string) =>
  value == null ? null : value ? yes : no;

function DnsCard({ projectId, site }: Props) {
  return (
    <FactCard
      title="Hosting and email setup"
      source="public DNS (Cloudflare 1.1.1.1)"
      sourceUrl="https://developers.cloudflare.com/1.1.1.1/"
      meaning="The domain's public address book. SPF and DMARC help stop others sending mail in its name; they do not affect search rankings. A delivery network can hide the real host."
      query={useQuery(dnsQuery(projectId, site))}
    >
      {(data) =>
        data.exists ? (
          <Facts
            rows={[
              ["Address", data.addresses?.slice(0, 3).join(", ") || "None"],
              ["Network", data.network],
              ["DNS run by", data.dnsHost ?? data.nameServers?.join(", ")],
              [
                "Email",
                data.mail == null
                  ? null
                  : (data.mailProvider ??
                    (data.mail.join(", ") || "Does not receive email")),
              ],
              ["SPF", yesNo(data.spf, "Set up", "Missing")],
              [
                "DMARC",
                yesNo(
                  data.dmarc,
                  data.dmarcPolicy === "none"
                    ? "Watching only (nothing is blocked)"
                    : "Set up",
                  "Missing",
                ),
              ],
            ]}
          />
        ) : (
          <p>This website name does not exist in DNS. Check the spelling.</p>
        )
      }
    </FactCard>
  );
}

function FirstSeenCard({ projectId, site }: Props) {
  return (
    <FactCard
      title="First seen on the web"
      source="Internet Archive (Wayback Machine)"
      sourceUrl="https://web.archive.org"
      meaning="The first time the archive saved a copy. The site may be older, and an earlier owner may have used the name."
      query={useQuery(firstSeenQuery(projectId, site))}
    >
      {(data) =>
        data.firstSeen ? (
          <>
            <p className="text-2xl font-semibold">{data.firstSeen}</p>
            <p>
              Saved in {data.years} different {data.years === 1 ? "year" : "years"}.
            </p>
            {data.url ? (
              <a
                className="underline"
                href={data.url}
                target="_blank"
                rel="noreferrer"
              >
                See the first copy
              </a>
            ) : null}
          </>
        ) : (
          <p>The archive has no copy of this site.</p>
        )
      }
    </FactCard>
  );
}

function TechnologyCard({ projectId, site }: Props) {
  return (
    <FactCard
      title="Built with"
      source="the site's own home page"
      sourceUrl={`https://${site}`}
      meaning="Tools we recognised from clues in the home page. Our list is short, so something missing here may still be in use."
      query={useQuery(technologyQuery(projectId, site))}
    >
      {(data) =>
        data.tools.length ? (
          <Facts
            rows={data.tools.map((tool) => [
              tool.name,
              `${tool.kind} (seen: ${tool.sign})`,
            ])}
          />
        ) : (
          <p>No tool we know of was recognised.</p>
        )
      }
    </FactCard>
  );
}

function SubdomainsCard({ projectId, site }: Props) {
  return (
    <FactCard
      title="Subdomains"
      source="Cert Spotter certificate records"
      sourceUrl="https://sslmate.com/certspotter/"
      meaning="Names under this site that have had a security certificate. Some may no longer be live, and names covered by a wildcard certificate do not show."
      query={useQuery(subdomainsQuery(projectId, site))}
    >
      {(data) => (
        <>
          <p>
            {data.partial ? "At least " : ""}
            {data.total} found.
            {data.partial ? " The free lookup shows only part of the list." : ""}
          </p>
          {data.names.length ? (
            <ul
              className="max-h-40 overflow-auto"
              tabIndex={0}
              aria-label="Subdomains found"
            >
              {data.names.map((name) => (
                <li key={name}>{name}</li>
              ))}
            </ul>
          ) : null}
        </>
      )}
    </FactCard>
  );
}
