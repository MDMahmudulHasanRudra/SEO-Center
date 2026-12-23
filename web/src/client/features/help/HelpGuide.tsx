import { Link } from "@tanstack/react-router";
import type { ReactNode } from "react";
import { btnClass, CopyButton } from "@/client/components/optic";
import { Section } from "@/client/features/settings/optic/layout";
import { getLastProjectId } from "@/client/lib/active-project";

/** Opens the Integrations page of the website last looked at. */
export function IntegrationsLink({
  card,
  className = btnClass("secondary", "sm"),
}: {
  card?: string;
  className?: string;
}) {
  const projectId = getLastProjectId();
  if (!projectId)
    return (
      <Link to="/" className={className}>
        Open SEO Center, then choose Integrations
      </Link>
    );
  return (
    <Link
      to="/p/$projectId/integrations"
      params={{ projectId }}
      hash={card}
      className={className}
    >
      Open Integrations
    </Link>
  );
}

export function Guide({
  id,
  title,
  about,
  card,
  children,
}: {
  id?: string;
  title: string;
  about: string;
  /** The card on the Integrations page this guide ends at. */
  card?: string;
  children: ReactNode;
}) {
  return (
    <div id={id}>
      <Section title={title} description={about}>
        <ol className="o-ws-steps o-ws-help-steps">{children}</ol>
        {card ? (
          <div className="o-ws-help-alt">
            <IntegrationsLink card={card} />
          </div>
        ) : null}
      </Section>
    </div>
  );
}

function Outside({ href, children }: { href: string; children: ReactNode }) {
  return (
    <a className="o-ws-link" href={href} target="_blank" rel="noreferrer">
      {children}
    </a>
  );
}

export function DataForSeoGuide() {
  return (
    <Guide
      id="data"
      title="Search data (DataForSEO, paid)"
      about="Optional. Adds search volumes, difficulty, competitor data and live Google positions. Free tools work without it."
      card="dataforseo"
    >
      <li>
        Create an account at{" "}
        <Outside href="https://app.dataforseo.com/api-access">
          DataForSEO
        </Outside>{" "}
        and open the API Access page.
      </li>
      <li>Copy your API login and API password shown there.</li>
      <li>Paste them into Integrations and press Connect. We test them for you.</li>
    </Guide>
  );
}

export function AiGuide() {
  return (
    <Guide
      id="model"
      title="AI helper"
      about="Lets you ask questions in plain words. Some choices are free."
      card="ai"
    >
      <li>Open Integrations and choose an AI service. It links to where you get a key.</li>
      <li>Sign in at that service and copy the key.</li>
      <li>Paste it into Integrations and press Connect.</li>
    </Guide>
  );
}

export function GoogleGuide() {
  const redirects = ["gsc", "ga4"].map(
    (product) => `${window.location.origin}/api/${product}/oauth/callback`,
  );
  return (
    <Guide
      id="google"
      title="Connect Google (free)"
      about="Shows your real Google clicks and website visits. You set this up once, in about ten minutes."
      card="google-signin"
    >
      <li>
        <Outside href="https://console.cloud.google.com/projectcreate">
          Create a project at Google Cloud
        </Outside>
        . Any name is fine.
      </li>
      <li>
        Turn on three services by opening each and pressing Enable:{" "}
        <Outside href="https://console.cloud.google.com/apis/library/searchconsole.googleapis.com">
          Search Console API
        </Outside>
        ,{" "}
        <Outside href="https://console.cloud.google.com/apis/library/analyticsdata.googleapis.com">
          Analytics Data API
        </Outside>
        ,{" "}
        <Outside href="https://console.cloud.google.com/apis/library/analyticsadmin.googleapis.com">
          Analytics Admin API
        </Outside>
        .
      </li>
      <li>
        Open{" "}
        <Outside href="https://console.cloud.google.com/auth/overview">
          Google Auth Platform
        </Outside>
        , press Get started, give the app a name and your email, choose
        External, and finish.
      </li>
      <li>
        <strong>
          Open Audience and press “Publish app”, then Confirm. The status must
          say “In production”.
        </strong>{" "}
        If you skip this, Google signs you out every 7 days. You do not need to
        send the app for verification.
      </li>
      <li>
        Open Clients, press Create client, choose Web application, and add both
        of these under Authorised redirect URIs (the addresses Google sends you
        back to):
        {redirects.map((url) => (
          <div key={url} className="flex flex-wrap items-center gap-2">
            <code className="break-all">{url}</code>
            <CopyButton value={url} label="Copy" />
          </div>
        ))}
      </li>
      <li>
        Copy the Client ID and Client secret straight away and paste them into
        Integrations.
      </li>
      <li>
        Press Connect Google. On “Google hasn’t verified this app”, choose
        Advanced, then “Go to” your app. This is expected: the app is your own.
        Tick the box that lets it see your data.
      </li>
    </Guide>
  );
}
