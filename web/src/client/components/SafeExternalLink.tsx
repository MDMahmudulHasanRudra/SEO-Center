import { ArrowSquareOutIcon } from "@phosphor-icons/react";

import { safeHttpUrl } from "@/shared/safe-url";

export function SafeExternalLink({
  url,
  label,
  className,
}: {
  url: string;
  label: string;
  className: string;
}) {
  // Our own help pages are plain paths.
  const safeUrl = /^\/[a-z]/.test(url) ? url : safeHttpUrl(url);
  if (!safeUrl) {
    return <span className={className}>{label}</span>;
  }

  return (
    <a className={className} href={safeUrl} target="_blank" rel="noreferrer">
      {label}
      <ArrowSquareOutIcon className="size-3 shrink-0" />
    </a>
  );
}
