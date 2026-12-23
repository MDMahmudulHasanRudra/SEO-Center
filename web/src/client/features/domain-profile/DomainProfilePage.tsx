import { useState, type FormEvent } from "react";
import { useQuery } from "@tanstack/react-query";
import { checkSite, getStart } from "@/api/domainProfile";
import {
  Btn,
  PageFrame,
  PageHead,
  Panel,
  SectionMessage,
  SkeletonRows,
} from "@/client/components/optic";
import { ConnectCard } from "@/client/features/connect/ConnectCard";
import { CompareSites } from "./CompareSites";
import { ProfileCards } from "./ProfileCards";

/** The free stand-in for Domain Overview while DataForSEO isn't connected. */
export function DomainProfilePage({ projectId }: { projectId: string }) {
  // The project's own website is where the page starts; it may have none.
  const start = useQuery({
    queryKey: ["domainProfile", "start", projectId],
    queryFn: () => getStart({ projectId }),
  });
  return (
    <PageFrame
      head={
        <PageHead
          title="Website profile"
          description="Free public facts about any website. Each card says where it comes from."
        />
      }
    >
      {start.isPending ? (
        <SkeletonRows label="Loading" />
      ) : (
        <Profile projectId={projectId} own={start.data?.site ?? null} />
      )}
    </PageFrame>
  );
}

function Profile({ projectId, own }: { projectId: string; own: string | null }) {
  const [typed, setTyped] = useState(own ?? "");
  const [site, setSite] = useState(own);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function look(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const answer = await checkSite({ projectId, site: typed });
      if (answer.site) setSite(answer.site);
      else setError(answer.message ?? "Enter a website address.");
    } catch {
      setError("Enter a website address like example.com.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <>
      <form onSubmit={(event) => void look(event)}>
        <div className="flex flex-wrap gap-2">
          <label className="o-field min-w-0 flex-1">
            <input
              aria-label="Website address"
              aria-invalid={error ? true : undefined}
              aria-describedby={error ? "site-error" : undefined}
              placeholder="Any website, like example.com"
              value={typed}
              onChange={(event) => setTyped(event.target.value)}
            />
          </label>
          <Btn type="submit" variant="primary" pending={busy}>
            Look it up
          </Btn>
        </div>
        {error ? (
          <p id="site-error" role="alert" className="mt-2">
            {error}
          </p>
        ) : null}
      </form>
      {site ? (
        <>
          <h2 className="o-panel-title">{site}</h2>
          <ProfileCards key={site} projectId={projectId} site={site} />
          <CompareSites projectId={projectId} own={own ?? site} />
        </>
      ) : (
        <Panel>
          <SectionMessage title="Which website?">
            Type any website address above to see its age, hosting, popularity
            and more.
          </SectionMessage>
        </Panel>
      )}
      <ConnectCard id="dataforseo" title="Want search traffic and keywords?">
        <p>
          Free sources can't estimate a competitor's search visitors, keywords or
          every backlink. DataForSEO, a paid service, can.
        </p>
      </ConnectCard>
    </>
  );
}
