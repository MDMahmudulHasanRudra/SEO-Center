import type { Integration } from "@/api/integrations";
import { Badge } from "@/client/components/ui/badge";
import { formatRelativeTime } from "@/client/lib/relative-time";
import { cn } from "cn";
import { COST_LABEL } from "./connect";

export function CostBadge({ cost }: { cost: Integration["cost"] }) {
  return (
    <Badge variant={cost === "free" ? "success" : "outline"}>
      {COST_LABEL[cost]}
    </Badge>
  );
}

const STATUS = {
  on: { label: "Connected", dot: "bg-success" },
  off: { label: "Not connected", dot: "bg-muted-foreground/40" },
  problem: { label: "Needs attention", dot: "bg-destructive" },
};

export function StatusLine({ item }: { item: Integration }) {
  const status = STATUS[item.status];
  return (
    <p className="flex flex-wrap items-center gap-x-2">
      <span className={cn("size-2 rounded-full", status.dot)} aria-hidden />
      <span className="font-medium">{status.label}</span>
      {item.status !== "off" && item.checkedAt ? (
        <span className="text-muted-foreground">
          · checked {formatRelativeTime(item.checkedAt)}
        </span>
      ) : null}
    </p>
  );
}

/** The last checks as dots, newest on the right. */
export function CheckHistory({ checks }: { checks: Integration["checks"] }) {
  if (checks.length === 0) return null;
  return (
    <div>
      <p className="text-muted-foreground">Last checks, newest on the right</p>
      <ul className="mt-1 flex flex-wrap items-center gap-1.5">
        {[...checks].reverse().map((check, index) => {
          const text = `${check.ok ? "Worked" : "Failed"} ${formatRelativeTime(check.at)}. ${check.message}`;
          return (
            <li key={`${check.at}-${index}`} title={text}>
              <span
                className={cn(
                  "block size-2.5 rounded-full",
                  check.ok ? "bg-success" : "bg-destructive",
                )}
                aria-hidden
              />
              <span className="sr-only">{text}</span>
            </li>
          );
        })}
      </ul>
    </div>
  );
}
