import type { AuditIssueType } from "@/shared/audit-issues";

/** Each problem the website check finds, as something to do and why it matters. */
const PLAIN: Record<AuditIssueType, [todo: string, why: string]> = {
  "blocked-page": ["Let our website check in", "Your website turned our check away, so some pages couldn't be looked at. Search engines may hit the same wall. Ask whoever runs your website."],
  "javascript-rendering-suspected": ["Check that your pages show text without extra loading", "Some pages look empty until scripts run, and search engines may see the same."],
  "rate-limited-page": ["Ask your host to allow more visits", "Your website refused some pages because they were asked for too quickly."],
  "crawl-rate-limited": ["Run the check again later", "Your website asked us to slow down, so the check stopped early."],
  "crawl-time-limit": ["Run a smaller check", "The check ran out of time before it saw every page."],
  "crawl-credits-exhausted": ["Run the check again", "The check stopped before it saw every page."],
  "crawl-page-limit": ["Check more pages when you're ready", "This first check looked at only part of your website."],
  "server-error": ["Fix the pages that crash", "Visitors and Google get an error instead of the page."],
  "broken-internal-link": ["Fix links that lead nowhere", "Some links on your website go to pages that don't work."],
  "broken-page": ["Fix or redirect missing pages", "These addresses answer “page not found”."],
  "missing-title": ["Give every page a title", "The title is the blue line people click in Google."],
  "duplicate-title": ["Give each page its own title", "Pages with the same title look alike to Google."],
  "duplicate-meta-description": ["Write a different summary for each page", "The same short description is used on several pages."],
  "duplicate-content": ["Merge or rewrite copied pages", "Several pages say the same thing, so they compete with each other."],
  "missing-meta-description": ["Add a short summary to your pages", "It is the text shown under your title in Google."],
  "missing-h1": ["Add a main heading to each page", "A clear heading tells visitors and Google what the page is about."],
  "multiple-h1": ["Keep one main heading per page", "Several main headings blur what the page is about."],
  "redirect-chain": ["Point links straight at the final page", "Visitors are passed along several addresses before arriving."],
  "redirect-loop": ["Fix pages that redirect in circles", "These pages never open."],
  "canonical-conflict": ["Tell Google which copy of a page is the main one", "Some pages give Google two different answers about this."],
  "thin-content": ["Say more on very short pages", "Pages with little text rarely show up in Google."],
  "images-missing-alt": ["Describe your pictures", "A short description helps blind visitors and picture search."],
  "orphan-page": ["Link to pages nothing points at", "Visitors can't find them by clicking around."],
  "no-outgoing-links": ["Add links from dead-end pages", "Give visitors somewhere to go next."],
  "title-too-long": ["Shorten long page titles", "Google cuts them off."],
  "title-too-short": ["Make short page titles more descriptive", "A few extra words help people choose your page."],
  "meta-description-too-long": ["Shorten long page summaries", "Google cuts them off."],
  "meta-description-too-short": ["Make short page summaries more useful", "A full sentence or two earns more clicks."],
  "heading-order-skip": ["Tidy up the order of headings", "Jumping between heading sizes makes a page harder to follow."],
  "slow-response": ["Speed up slow pages", "People leave when a page takes too long."],
  "noindex-page": ["Check the pages hidden from Google", "They ask search engines not to list them. Make sure that is on purpose."],
  "canonicalized-page": ["Check pages that point Google elsewhere", "They ask Google to show another address instead."],
  "deep-page": ["Make buried pages easier to reach", "They take many clicks to get to from your home page."],
};

// Notes about the check itself, not about the website.
const ABOUT_THE_CHECK = /^crawl-/;
const RANK = { critical: 0, warning: 1, info: 2 } as const;

/** The most important things to fix: serious ones first, then the ones on most pages. */
export function topFixes(
  issues: { issueType: string; severity: string; pageUrl: string | null }[],
  count = 3,
) {
  const found = new Map<string, { severity: string; pages: Set<string> }>();
  for (const issue of issues) {
    if (!(issue.issueType in PLAIN) || ABOUT_THE_CHECK.test(issue.issueType)) continue;
    const entry = found.get(issue.issueType) ?? { severity: issue.severity, pages: new Set<string>() };
    entry.pages.add(issue.pageUrl ?? "");
    found.set(issue.issueType, entry);
  }
  const rank = (severity: string) => RANK[severity as keyof typeof RANK] ?? 2;
  return [...found]
    .sort(([, a], [, b]) => rank(a.severity) - rank(b.severity) || b.pages.size - a.pages.size)
    .slice(0, count)
    .map(([type, { pages }]) => {
      const [title, why] = PLAIN[type as AuditIssueType];
      return { type, title, why, pages: pages.size };
    });
}
