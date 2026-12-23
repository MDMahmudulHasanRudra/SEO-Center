import { createFileRoute } from "@tanstack/react-router";
import {
  AiGuide,
  DataForSeoGuide,
  GoogleGuide,
  Guide,
} from "@/client/features/help/HelpGuide";
import { WorkspacePage } from "@/client/features/settings/optic/layout";
import { pageHead } from "@/client/lib/pageHead";

export const Route = createFileRoute("/_app/help/setup")({
  head: () => pageHead("Connecting services"),
  component: SetupPage,
});

// The section ids are old addresses other pages still link to.
function SetupPage() {
  return (
    <WorkspacePage
      title="Connecting services"
      description="Everything is connected on the Integrations page: paste, press Connect, done. Nothing here is required."
    >
      <GoogleGuide />
      <AiGuide />
      <DataForSeoGuide />
      <Guide
        id="email"
        title="Alerts and email"
        about="Get told when something changes or breaks."
        card="email"
      >
        <li>Open Integrations and pick how to be told, for example email.</li>
        <li>Follow the steps on that card and send a test.</li>
      </Guide>
      <Guide
        id="maps"
        title="Maps and reading web pages (optional)"
        about="Both work without a key. A key can improve them."
        card="google-maps"
      >
        <li>Open Integrations, find the card under Advanced, and follow its steps.</li>
      </Guide>
      <div id="web" />
      <Guide
        id="rendering"
        title="Pages built with JavaScript"
        about="Lets a website check see pages the way a browser does."
      >
        <li>
          This normally works by itself. If the option is greyed out, ask the
          person who installed SEO Center.
        </li>
      </Guide>
      <Guide
        id="crawler"
        title="If your website blocks the check"
        about="Some security services turn away unknown visitors."
      >
        <li>
          Ask whoever runs your website to allow the visitor named{" "}
          <code>SeoAudit</code>.
        </li>
        <li>On Shopify, use Crawler access on the Integrations page.</li>
      </Guide>
      <Guide
        id="public"
        title="Using SEO Center from outside your network"
        about="Needed for ChatGPT, Claude on the web and links you share with others."
      >
        <li>
          Ask the person who installed SEO Center to give it a public address that
          starts with https. Links then use the address you open it at.
        </li>
      </Guide>
    </WorkspacePage>
  );
}
