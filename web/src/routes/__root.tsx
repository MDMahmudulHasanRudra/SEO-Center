/// <reference types="vite/client" />
import {
  HeadContent,
  Link,
  Outlet,
  createRootRoute,
} from "@tanstack/react-router";
import { QueryClientProvider } from "@tanstack/react-query";
import { IconContext } from "@phosphor-icons/react";
import { DefaultCatchBoundary } from "@/client/components/DefaultCatchBoundary";
import { captureGoogleLinkError } from "@/client/features/integrations/googleLinkError";
import { ExportToSheetsModal } from "@/client/components/table/ExportToSheetsModal";
import { btnClass } from "@/client/components/optic";
import { AuthPageCard, AuthPageShell } from "@/client/features/auth/AuthPage";
import { cn } from "cn";
import { PrivacyBootstrap } from "@/client/components/PrivacyChoices";
import { TooltipProvider } from "@/client/components/ui/tooltip";
import { Toaster } from "sonner";
import { queryClient } from "@/client/tanstack-db";

// Capture Google link error params before the router starts — a route loader
// redirect would otherwise replace the URL and lose them. See googleLinkError.ts.
captureGoogleLinkError();


export const Route = createRootRoute({
  component: AppLayout,
  errorComponent: DefaultCatchBoundary,
  notFoundComponent: RootNotFound,
});

// An address no route matches (even one under /p/…) renders here, outside the
// app shell, so it gets the frame of the other pages outside the app.
// NotFound is for something missing inside a page that has the shell.
function RootNotFound() {
  return (
    <AuthPageShell>
      <AuthPageCard
        title="404"
        helperText="The page you are looking for does not exist."
      >
        <Link to="/" className={cn(btnClass("secondary", "lg"), "w-full")}>
          Home
        </Link>
      </AuthPageCard>
    </AuthPageShell>
  );
}

// Bold weight everywhere. Icons without a size of their own render at 24px,
// not Phosphor's 1em.
const ICON_DEFAULTS = { size: 24, weight: "bold" } as const;

function AppLayout() {
  return (
    <QueryClientProvider client={queryClient}>
      <HeadContent />
      <IconContext.Provider value={ICON_DEFAULTS}>
        <TooltipProvider>
          <PrivacyBootstrap />
          <Outlet />
          <ExportToSheetsModal />
          <Toaster position="bottom-right" mobileOffset={{ bottom: 100 }} />
        </TooltipProvider>
      </IconContext.Provider>
    </QueryClientProvider>
  );
}
