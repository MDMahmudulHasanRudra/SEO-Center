import type { ReactNode } from "react";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/client/components/ui/popover";

const TERMS: [match: RegExp, meaning: string][] = [
  [/search volume|^volume$/i, "About how many times a month people search for this."],
  [/difficulty|^kd$/i, "How hard it is to reach Google's first page for this, from 0 (easy) to 100 (very hard)."],
  [/cost per click|^cpc$/i, "What advertisers typically pay Google for one click on an ad for this search."],
  [/canonical/i, "Canonical: the address you tell Google is the main copy of a page."],
  [/noindex|^indexable$/i, "Noindex: a page asking Google not to show it in search results."],
  [/backlink/i, "A backlink is a link to your website from another website."],
];

/** The meaning of a label that uses an SEO word; undefined for plain ones. */
export function termHelp(label: ReactNode) {
  if (typeof label !== "string") return undefined;
  return TERMS.find(([match]) => match.test(label))?.[1];
}

/** A label that explains itself on click, tap or keyboard. */
export function Term({ children }: { children: string }) {
  const meaning = termHelp(children);
  if (!meaning) return children;
  return (
    <Popover>
      <PopoverTrigger className="cursor-help text-left underline decoration-dotted underline-offset-2">
        {children}
      </PopoverTrigger>
      <PopoverContent>{meaning}</PopoverContent>
    </Popover>
  );
}
