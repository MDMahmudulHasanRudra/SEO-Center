import { createFileRoute } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { MonitorIcon, MoonIcon, SunIcon } from "@phosphor-icons/react";
import { btnClass, Seg } from "@/client/components/optic";
import { BillingUsage } from "@/client/features/billing/BillingUsage";
import { useIsLimitedToPickedProjects } from "@/client/features/team/organizationQueries";
import { ApiKeySettings } from "@/client/features/settings/ApiKeySettings";
import { CurrencySetting } from "@/client/features/settings/CurrencySetting";
import { DistanceUnitSetting } from "@/client/features/settings/DistanceUnitSetting";
import { everyAppAccountQueryOptions } from "@/client/features/every-app/everyAppAccountQueries";
import { DeleteAccountSettings } from "@/client/features/settings/DeleteAccountSettings";
import { McpConnectionsSettings } from "@/client/features/settings/McpConnectionsSettings";
import { SecuritySettings } from "@/client/features/settings/SecuritySettings";
import { PrivacySettings } from "@/client/features/settings/PrivacySettings";
import { Row, Section } from "@/client/features/settings/optic/layout";
import { type ThemePreference, useThemePreference } from "@/client/lib/theme";
import {
  isEveryAppClientAuthMode,
  isHostedClientAuthMode,
  usesBetterAuthClient,
} from "@/lib/auth-mode";
import { version } from "../../../../package.json";

export const Route = createFileRoute("/_app/settings/")({
  component: PersonalSettings,
});

function PersonalSettings() {
  const isHosted = isHostedClientAuthMode();
  // API keys need Better Auth accounts (hosted or the standalone Docker
  // edition); the analytics choices only exist on hosted.
  const hasAccounts = usesBetterAuthClient();
  const limited = useIsLimitedToPickedProjects();
  return (
    <>
      <Section title="Appearance">
        <Row label="Theme">
          <ThemeSeg />
        </Row>
        <DistanceUnitSetting />
        <CurrencySetting />
      </Section>

      {isEveryAppClientAuthMode() ? <EveryAppSettings /> : null}

      {hasAccounts ? <SecuritySettings /> : null}

      {hasAccounts ? <McpConnectionsSettings /> : null}

      {hasAccounts ? <ApiKeySettings /> : null}

      {!isHosted && !limited ? (
        <Section
          title="Data spend"
          description="What DataForSEO, the AI helper and context.dev charged for this organization over the last 30 days."
        >
          <BillingUsage />
        </Section>
      ) : null}

      {isHosted ? (
        <PrivacySettings />
      ) : (
        <Section title="About">
          <Row label="Version">
            <span className="o-ws-faint o-tnum">v{version}</span>
          </Row>
        </Section>
      )}

      {hasAccounts ? <DeleteAccountSettings /> : null}
    </>
  );
}

const THEME_OPTIONS: {
  value: ThemePreference;
  label: string;
  Icon: typeof SunIcon;
}[] = [
  { value: "system", label: "System", Icon: MonitorIcon },
  { value: "light", label: "Light", Icon: SunIcon },
  { value: "dark", label: "Dark", Icon: MoonIcon },
];

function ThemeSeg() {
  const { themePreference, setThemePreference } = useThemePreference();
  return (
    <Seg
      label="Theme"
      value={themePreference}
      onChange={setThemePreference}
      options={THEME_OPTIONS.map(({ value, label, Icon }) => ({
        value,
        label: (
          <span className="o-ws-seg-opt">
            <Icon aria-hidden />
            {label}
          </span>
        ),
      }))}
    />
  );
}

function EveryAppSettings() {
  const { data: account } = useQuery(everyAppAccountQueryOptions());
  return (
    <Section title="Every App">
      <Row
        label="Account and team"
        description="Your account, teammates and AI connections are managed on Every App."
      >
        {account?.gatewayUrl ? (
          <a className={btnClass("secondary", "sm")} href={account.gatewayUrl}>
            Open Every App
          </a>
        ) : null}
      </Row>
    </Section>
  );
}
