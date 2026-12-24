// The logic behind the tools that need no server. Plain functions, no imports.

// Vowel signs in Bangla and other scripts are marks, which \w leaves out. The danda (।) is punctuation.
const WORD = /[\p{L}\p{M}\p{N}\u200c\u200d]+(?:['’-][\p{L}\p{M}\p{N}\u200c\u200d]+)*/gu;
export const wordsOf = (text: string): string[] =>
  text.normalize("NFC").toLowerCase().match(WORD) ?? [];

const STOP = new Set(
  "a about after all also an and any are as at be because been best but by can could did do does for from get had has have he her here him his how i if in into is it its just like may me more most my near no not of on one only or our out over she so some such than that the their them then there these they this those through to too up us use very vs was we were what when where which while who why will with would you your এবং ও যে এই সেই তার আর একটি এক থেকে করে করা হয় হবে ছিল আছে জন্য সাথে না কি তা তবে বা আপনি আপনার আমরা আমাদের তাদের কিভাবে কীভাবে কোথায়".split(
    " ",
  ),
);

export const isBangla = (text: string) =>
  (text.match(/\p{Script=Bengali}/gu)?.length ?? 0) >
  (text.match(/\p{Script=Latin}/gu)?.length ?? 0);

/* ---- Text checker ---- */

const syllables = (word: string) => {
  const w = word.replace(/(?:[^aeiouyl]es|[^aeiouytd]ed|[^laeiouy]e)$/, "");
  return Math.max(1, w.match(/[aeiouy]{1,2}/g)?.length ?? 0);
};

export function textStats(text: string) {
  const sentences = text
    .split(/[.!?…]+(?=\s|["'”’)]|$)|[।॥\n]+/u)
    .map(wordsOf)
    .filter((s) => s.length > 0);
  const words = sentences.flat();
  const bangla = isBangla(text);
  // Flesch reading ease: the formula was made for English, so nothing else gets a number.
  const english =
    !bangla &&
    words.length >= 30 &&
    words.filter((w) => /^[a-z0-9'’-]+$/.test(w)).length > words.length * 0.9;
  const ease = english
    ? Math.round(
        206.835 -
          (1.015 * words.length) / sentences.length -
          (84.6 * words.reduce((n, w) => n + syllables(w), 0)) / words.length,
      )
    : null;

  const counts = new Map<string, number>();
  for (const sentence of sentences)
    for (let size = 2; size <= 4; size++)
      for (let i = 0; i + size <= sentence.length; i++) {
        const gram = sentence.slice(i, i + size);
        if (STOP.has(gram[0]) || STOP.has(gram[size - 1])) continue;
        const key = gram.join(" ");
        counts.set(key, (counts.get(key) ?? 0) + 1);
      }
  const repeated: { text: string; count: number }[] = [];
  // Longest first, so "red running shoes" hides "red running" when both appear equally often.
  for (const [phrase, count] of [...counts]
    .filter(([, n]) => n > 1)
    .sort((a, b) => b[1] - a[1] || b[0].length - a[0].length)) {
    if (
      repeated.length < 15 &&
      !repeated.some(
        (r) => r.count === count && ` ${r.text} `.includes(` ${phrase} `),
      )
    )
      repeated.push({ text: phrase, count });
  }

  return {
    words: words.length,
    sentences: sentences.length,
    characters: [...text].length,
    minutes: words.length === 0 ? 0 : Math.max(1, Math.round(words.length / 200)),
    longSentences: sentences.filter((s) => s.length > 25).length,
    bangla,
    ease,
    repeated,
  };
}

/* ---- Keyword grouping ---- */

export const MAX_KEYWORDS = 1000;

// "shoes" and "shoe" are one word for grouping.
const stem = (w: string) =>
  /^[a-z]{4,}$/.test(w) && w.endsWith("s") && !w.endsWith("ss")
    ? w.slice(0, -1)
    : w;

export function groupKeywords(text: string) {
  const all = [
    ...new Map(
      text
        .split(/[\n\r]+/)
        .map((line) => line.trim().replace(/\s+/g, " "))
        .filter(Boolean)
        .map((line) => [line.toLowerCase(), line]),
    ).values(),
  ];
  const keywords = all.slice(0, MAX_KEYWORDS);
  const parts = keywords.map((k) => [
    ...new Set(
      wordsOf(k)
        .filter((w) => !STOP.has(w) && [...w].length > 1 && !/^\p{N}+$/u.test(w))
        .map(stem),
    ),
  ]);
  const counts = new Map<string, number>();
  for (const words of parts)
    for (const w of words) counts.set(w, (counts.get(w) ?? 0) + 1);
  // A word in most of the list is the list's subject: it would put everything in one group.
  const usable = (w: string) => {
    const n = counts.get(w)!;
    return n > 1 && (keywords.length < 6 || n <= keywords.length * 0.6);
  };
  const members = new Map<string, number[]>();
  parts.forEach((words, i) => {
    for (const w of words)
      if (usable(w)) (members.get(w) ?? members.set(w, []).get(w)!).push(i);
  });
  // Most shared word first; it takes every keyword still free. One pass, so long lists stay quick.
  const taken = new Set<number>();
  const list: { name: string; keywords: string[] }[] = [];
  for (const [name, indexes] of [...members].sort((a, b) => b[1].length - a[1].length)) {
    const free = indexes.filter((i) => !taken.has(i));
    if (free.length < 2) continue;
    for (const i of free) taken.add(i);
    list.push({ name, keywords: free.map((i) => keywords[i]) });
  }
  const alone = keywords.filter((_, i) => !taken.has(i));
  list.sort((a, b) => b.keywords.length - a.keywords.length);
  return { groups: list, alone, total: keywords.length, ignored: all.length - keywords.length };
}

/* ---- Title and description ---- */

const capital = (s: string) => s.charAt(0).toUpperCase() + s.slice(1);
// Mid-sentence, "Red shoes" becomes "red shoes" but "SEO services" stays as it is.
const small = (s: string) => (/^\p{Lu}\p{Ll}/u.test(s) ? s.charAt(0).toLowerCase() + s.slice(1) : s);

export function suggestTitles(topic: string, brand: string, special: string) {
  const t = capital(topic.trim());
  const b = brand.trim();
  const s = capital(special.trim().replace(/[.।]+$/, ""));
  if (!t) return { titles: [], descriptions: [] };
  const join = (...parts: string[]) => parts.filter(Boolean).join(" | ");
  const titles = [join(t, b), s ? join(`${t} – ${s}`, b) : "", b ? `${b}: ${t}` : ""];
  const descriptions = isBangla(t)
    ? [
        `${t} সম্পর্কে বিস্তারিত জানুন। ${s ? `${s}। ` : ""}${b ? `${b}` : ""}`,
        `${b ? `${b}-এ ` : ""}${t}। ${s ? `${s}। ` : ""}আজই যোগাযোগ করুন।`,
      ]
    : [
        `Looking for ${small(t)}? ${s ? `${s}. ` : ""}See what ${b || "we"} can do for you.`,
        `${t}${b ? ` from ${b}` : ""}. ${s ? `${s}. ` : ""}Get details and prices today.`,
      ];
  return {
    titles: [...new Set(titles.filter(Boolean))],
    descriptions: descriptions.map((d) => d.trim()),
  };
}

/* ---- robots.txt ---- */

/** Companies that say they keep these names out of AI training when told to. */
export const AI_BOTS = ["GPTBot", "ClaudeBot", "Google-Extended", "CCBot", "Applebot-Extended", "meta-externalagent"];

function rulePath(line: string) {
  let path = line.trim();
  if (/^https?:\/\//i.test(path)) {
    try {
      const u = new URL(path);
      path = u.pathname + u.search;
    } catch {
      return "";
    }
  }
  if (!path) return "";
  // A space ends nothing but # starts a comment, so both are written encoded.
  path = path.replace(/\s/g, "%20").replace(/#/g, "%23");
  return path.startsWith("/") || path.startsWith("*") ? path : `/${path}`;
}

export function makeRobots(options: {
  block: string;
  allow: string;
  blockAi: boolean;
  sitemap: string;
}) {
  const paths = (text: string) => [...new Set(text.split("\n").map(rulePath).filter(Boolean))];
  const block = paths(options.block);
  const allow = paths(options.allow);
  const lines = ["User-agent: *", ...allow.map((p) => `Allow: ${p}`)];
  lines.push(...(block.length ? block.map((p) => `Disallow: ${p}`) : ["Disallow:"]));
  if (options.blockAi)
    lines.push("", ...AI_BOTS.map((bot) => `User-agent: ${bot}`), "Disallow: /");
  const sitemap = options.sitemap.trim().replace(/\s/g, "%20");
  if (sitemap) lines.push("", `Sitemap: ${sitemap}`);
  const warnings: string[] = [];
  // "/", "*", "/*" and friends all match every address.
  if (block.some((p) => /^\/?\**\$?$/.test(p) || p === "/"))
    warnings.push(
      "This blocks your WHOLE website. Google will stop reading it and it can drop out of search. Only use this for a site nobody should find.",
    );
  if (sitemap && !/^https?:\/\//i.test(sitemap))
    warnings.push("The sitemap needs a full address, starting with https://.");
  return { text: `${lines.join("\n")}\n`, warnings };
}

/* ---- Redirects ---- */

export type Server = "apache" | "nginx" | "cloudflare";

const decode = (s: string) => {
  try {
    const out = decodeURIComponent(s);
    // A decoded line break or slash would change what the rule means.
    return /[\u0000-\u001f\u007f]/.test(out) || /%2f/i.test(s) ? s : out;
  } catch {
    return s;
  }
};
const parse = (address: string, host: string) => {
  const full = /^https?:\/\//i.test(address);
  const url = new URL(full ? address : `https://${host}/${address.replace(/^\/+/, "")}`);
  return { full, url };
};
const regex = (s: string) => s.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
const apacheArg = (s: string) => (/[\s"#]/.test(s) ? `"${s.replace(/"/g, '\\"')}"` : s);
const nginxArg = (s: string) =>
  /[\s;{}"'#\\]/.test(s) ? `"${s.replace(/[\\"]/g, "\\$&")}"` : s;
const csv = (s: string) => (/[",\n]/.test(s) ? `"${s.replace(/"/g, '""')}"` : s);

export function makeRedirects(input: string, server: Server, site: string) {
  const warnings: string[] = [];
  let host = "example.com";
  try {
    if (site.trim())
      host = new URL(/^https?:\/\//i.test(site.trim()) ? site.trim() : `https://${site.trim()}`).host;
  } catch {
    warnings.push("The website name doesn't look right.");
  }

  type Rule = { line: number; from: URL; to: string; toKey: string | null; key: string };
  const rules = new Map<string, Rule>();
  input.split("\n").forEach((raw, index) => {
    const line = raw.trim();
    if (!line) return;
    const n = index + 1;
    const parts = line.split(/\s+(?:->|=>)?\s*/).filter(Boolean);
    if (parts.length !== 2) {
      warnings.push(`Line ${n}: write the old address, a space, then the new one. Left out.`);
      return;
    }
    let from, to;
    try {
      from = parse(parts[0], host);
      to = parse(parts[1], host);
    } catch {
      warnings.push(`Line ${n}: that is not a web address. Left out.`);
      return;
    }
    if (from.full) {
      if (host === "example.com") host = from.url.host;
    }
    const sameSite = (u: URL) => u.host.replace(/^www\./, "") === host.replace(/^www\./, "");
    const keyOf = (u: URL) => decode(u.pathname) + u.search;
    const key = keyOf(from.url);
    const rule: Rule = {
      line: n,
      from: from.url,
      key,
      to: to.full ? to.url.href : to.url.pathname + to.url.search + to.url.hash,
      toKey: !to.full || sameSite(to.url) ? keyOf(to.url) : null,
    };
    const first = rules.get(key);
    if (first)
      warnings.push(
        `Line ${n}: the same old address is already on line ${first.line}. Only line ${first.line} is used.`,
      );
    else rules.set(key, rule);
  });

  // Follow each rule to where it ends: coming back to a visited address is a loop.
  const loops = new Set<Rule>();
  for (const rule of rules.values()) {
    const seen = new Set([rule.key]);
    let next = rule.toKey;
    while (next !== null) {
      if (seen.has(next)) {
        loops.add(rule);
        break;
      }
      seen.add(next);
      next = rules.get(next)?.toKey ?? null;
    }
    if (!loops.has(rule) && seen.size > 2)
      warnings.push(
        `Line ${rule.line}: this goes through more than one redirect. Point it straight at the last address.`,
      );
  }
  for (const rule of loops)
    warnings.push(`Line ${rule.line}: this redirects in a circle, so browsers would give up. Left out.`);

  const out: string[] = [];
  for (const rule of rules.values()) {
    if (loops.has(rule)) continue;
    const path = decode(rule.from.pathname);
    const query = rule.from.search.slice(1);
    if (server === "apache") {
      if (query) out.push(`RewriteCond %{QUERY_STRING} ${apacheArg(`^${regex(query)}$`)}`);
      // In the new address % and $ would be read as "copy part of the old one".
      const to = rule.to.replace(/[%$\\]/g, "\\$&");
      const flags = query && !rule.to.includes("?") ? "R=301,L,NE,QSD" : "R=301,L,NE";
      out.push(`RewriteRule ${apacheArg(`^${regex(path.slice(1))}$`)} ${apacheArg(to)} [${flags}]`);
    } else if (server === "nginx") {
      // nginx has no way to write a literal $, so it goes in encoded.
      const to = nginxArg(rule.to.replace(/\$/g, "%24"));
      if (query) {
        const old = (rule.from.pathname + rule.from.search).replace(/\$/g, "%24");
        out.push(`if ($request_uri = "${old.replace(/[\\"]/g, "\\$&")}") { return 301 ${to}; }`);
      } else out.push(`location = ${nginxArg(path)} { return 301 ${to}; }`);
    } else {
      if (query) {
        warnings.push(
          `Line ${rule.line}: Cloudflare Bulk Redirects can't match the part after "?". Left out.`,
        );
        continue;
      }
      const target = rule.to.startsWith("/") ? `https://${host}${rule.to}` : rule.to;
      const keep = rule.to.includes("?") ? "FALSE" : "TRUE";
      out.push([host + rule.from.pathname, target, "301", keep, "FALSE", "FALSE", "FALSE"].map(csv).join(","));
    }
  }
  if (server === "cloudflare" && host === "example.com" && out.length)
    warnings.push("Type your website name above: it is written as example.com for now.");
  if (server === "apache" && out.length) out.unshift("RewriteEngine On");
  return { text: out.length ? `${out.join("\n")}\n` : "", warnings };
}

/* ---- Campaign links ---- */

export function makeUtm(address: string, fields: Record<string, string>) {
  const typed = address.trim();
  if (!typed) return null;
  let url: URL;
  try {
    url = new URL(/^[a-z][a-z0-9+.-]*:/i.test(typed) ? typed : `https://${typed}`);
  } catch {
    return null;
  }
  if (!/^https?:$/.test(url.protocol) || !url.hostname.includes(".")) return null;
  for (const [name, value] of Object.entries(fields)) {
    // Analytics counts "Email" and "email" apart, so everything is written one way.
    const clean = value.trim().toLowerCase().replace(/\s+/g, "_");
    if (clean) url.searchParams.set(`utm_${name}`, clean);
  }
  return url.href;
}
