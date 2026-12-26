/**
 * Finds keys and passwords in chat text before it leaves the browser. Mirrors
 * KeyShapes.Mask in Integrations/QuickConnect.cs: change both together.
 */
export type Secret = { label: string; value: string; mask: string };

const context = "(?:password|passwd|pwd|passcode|app password|secret|token|api[ _-]?key|পাসওয়ার্ড)";
const word = "((?:[a-z]{4} ){3}[a-z]{4}(?!\\w)|[^\\s\\[\\]]{6,})";

const SHAPES: [string, RegExp][] = [
  ["Google file", /^\s*\{(?=[\s\S]*"(?:client_secret|private_key)")[\s\S]*$/g],
  ["Private key", /-----BEGIN [A-Z ]*PRIVATE KEY-----[\s\S]*?(?:-----END [A-Z ]*PRIVATE KEY-----|$)/g],
  ["Discord webhook", /https:\/\/(?:(?:ptb|canary)\.)?discord(?:app)?\.com\/api\/webhooks\/\d+\/[\w-]+/g],
  ["Slack webhook", /https:\/\/hooks\.slack\.com\/services\/[\w/-]+/g],
  ["Telegram bot key", /(?<![\w-])\d{5,}:[\w-]{30,}/g],
  ["Google key", /(?<![\w-])AIza[\w-]{30,}/g],
  ["Google secret", /(?<![\w-])GOCSPX-[\w-]{10,}/g],
  ["OpenRouter key", /(?<![\w-])sk-or-[\w-]{8,}/g],
  ["AI key", /(?<![\w-])sk-[A-Za-z0-9_-]{16,}/g],
  ["Groq key", /(?<![\w-])gsk_\w{8,}/g],
  ["Chithii AI key", /(?<![\w-])rudra_\w{8,}/g],
  ["Chithii key", /(?<![\w-])ga_[A-Za-z0-9_-]{16,}/g],
  ["Tavily key", /(?<![\w-])tvly-[\w-]{8,}/g],
  ["Open PageRank key", /(?<![\w-])opr_\w{8,}/g],
  ["GitHub token", /(?<![\w-])(?:gh[pousr]_\w{20,}|github_pat_\w{20,})/g],
  ["Brevo key", /(?<![\w-])x(?:keysib|smtpsib)-[\w-]{16,}/g],
  ["SendGrid key", /(?<![\w-])SG\.[\w-]{16,}\.[\w-]{16,}/g],
  ["Service key", /(?<![\w-])(?:shpat_|cfut_|whsec_)[\w-]{16,}/g],
  ["Password", /(?<![\w-])(?=(?:[A-Za-z0-9]{4} ){0,5}[A-Za-z]{0,3}(?:\d|(?<=[A-Za-z0-9])[A-Z]))(?:[A-Za-z0-9]{4} ){5}[A-Za-z0-9]{4}(?![\w-])/g],
  ["Password", new RegExp(`(?<=${context}\\s{0,3}(?:[:=]|->)\\s{0,3})${word}`, "gi")],
  ["Password", new RegExp(`(?<=(?:[Pp]assword|PASSWORD|passwd|pwd|passcode|API key|api key|পাসওয়ার্ড)(?: +is)?\\s+)((?:[a-z]{4} ){3}[a-z]{4}(?!\\w)|(?=\\S*[0-9!@#$%^&*])[^\\s\\[\\]]{6,})`, "g")],
];

const LONE = /^(?![a-z]+(?:-[a-z0-9]+)+$)(?=.*[A-Za-z])(?=.*\d)[A-Za-z0-9_-]{24,200}$/;

/** The text with every secret replaced by its label and last four characters. */
export function maskSecrets(text: string): { text: string; secrets: Secret[] } {
  const secrets: Secret[] = [];
  const hide = (label: string, value: string) => {
    const tail = value.replace(/["'}\s-]+$/, "").slice(-4);
    const hidden = ["Password", "Google file", "Private key"].includes(label);
    const mask = hidden ? `[${label} ••••]` : `[${label} ••••${tail}]`;
    secrets.push({ label, value, mask });
    return mask;
  };
  let masked = text;
  for (const [label, shape] of SHAPES)
    masked = masked.replace(shape, (value) => hide(label, value));
  const lone = masked.trim().replace(/^(["'`])(.*)\1$/, "$2");
  if (!secrets.length && LONE.test(lone)) masked = hide("Key", lone);
  return { text: masked, secrets };
}

/** Whether nothing but labels is left, so there is no question to send along. */
export const onlySecrets = (masked: string) =>
  !masked.replace(/\[[^\]]*••••[^\]]*\]/g, "").trim();

