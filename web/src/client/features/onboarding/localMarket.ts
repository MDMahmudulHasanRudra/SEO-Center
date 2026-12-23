import { getIsoCountryCode, LOCATION_OPTIONS } from "@/shared/keyword-locations";

/** The country whose clock this computer is set to, or null when unsure. */
export function localCountry() {
  try {
    const here = Intl.DateTimeFormat().resolvedOptions().timeZone;
    return (
      LOCATION_OPTIONS.find((option) => {
        // Newer than TypeScript's own description of Intl.Locale.
        const region = new Intl.Locale(
          `und-${getIsoCountryCode(option.code)}`,
        ) as Intl.Locale & { getTimeZones?: () => string[] };
        return region.getTimeZones?.().includes(here);
      }) ?? null
    );
  } catch {
    return null;
  }
}
