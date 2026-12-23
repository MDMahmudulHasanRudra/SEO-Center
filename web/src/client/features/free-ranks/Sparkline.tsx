/** Position over time. Higher on the chart is better; days Google did not report leave a gap. */
export function Sparkline({ values }: { values: (number | null)[] }) {
  const seen = values.filter((v): v is number => v !== null);
  if (seen.length === 0)
    return <span className="text-[var(--o-ink-3)]">No history</span>;
  const [best, worst] = [Math.min(...seen), Math.max(...seen)];
  const x = (i: number) => (i / Math.max(1, values.length - 1)) * 116 + 2;
  const y = (v: number) =>
    worst === best ? 14 : ((v - best) / (worst - best)) * 22 + 3;
  // A day alone between two gaps still shows, as a dot (round caps on a zero-length line).
  const path = values
    .map((v, i) => {
      if (v === null) return "";
      const start = values[i - 1] == null;
      const alone = start && values[i + 1] == null;
      return `${start ? "M" : "L"}${x(i).toFixed(1)} ${y(v).toFixed(1)}${alone ? "h0" : ""}`;
    })
    .join("");
  return (
    <svg
      width="120"
      height="28"
      viewBox="0 0 120 28"
      role="img"
      aria-label={`Average position over ${values.length} days: best ${best}, worst ${worst}`}
    >
      <path
        d={path}
        fill="none"
        stroke="var(--o-accent)"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}
