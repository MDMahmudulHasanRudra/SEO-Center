import { createFileRoute, Link } from "@tanstack/react-router";
import { Section, WorkspacePage } from "@/client/features/settings/optic/layout";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/support")({
  head: () => pageHead("Help"),
  component: SupportPage,
});

function SupportPage() {
  return (
    <WorkspacePage title="Help" description="Short guides. Nothing here needs technical knowledge.">
      <Section title="Guides">
        <ol className="o-ws-steps o-ws-help-steps">
          <li>
            <Link className="o-ws-link" to="/help/setup" hash="google">
              Connect Google
            </Link>
            : see your real clicks and visits. Free.
          </li>
          <li>
            <Link className="o-ws-link" to="/help/openrouter-api-key">
              Connect an AI helper
            </Link>
          </li>
          <li>
            <Link className="o-ws-link" to="/help/dataforseo-api-key">
              Connect paid search data (optional)
            </Link>
          </li>
          <li>
            <Link className="o-ws-link" to="/help/setup">
              Everything else you can connect
            </Link>
          </li>
          <li>
            <Link className="o-ws-link" to="/ai" search={{}}>
              Use SEO Center inside ChatGPT or Claude
            </Link>
          </li>
        </ol>
      </Section>
    </WorkspacePage>
  );
}
