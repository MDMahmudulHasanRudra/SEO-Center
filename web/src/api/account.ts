import { fn } from "@/api/fn";

export type AccountDeletionStatus = {
  blockers: { organizationName: string; otherMemberCount: number }[];
  workspacesDeleted: string[];
  hasPassword: boolean;
  signedInRecently: boolean;
  email: string;
};

export const getDeletionStatus = fn<Record<string, never>, AccountDeletionStatus>(
  "account-deletion/getAccountDeletionStatus",
);
export const deleteAccount = fn<
  { confirmEmail: string; password?: string },
  { ok: boolean; message: string }
>("account-deletion/requestAccountDeletion");

export type Security = {
  email: string;
  emailVerified: boolean;
  hasPassword: boolean;
  googleLinked: boolean;
  emailReady: boolean;
  googleReady: boolean;
  sessions: {
    id: string;
    userAgent: string | null;
    ipAddress: string | null;
    createdAt: string;
    current: boolean;
  }[];
};

export async function getSecurity(): Promise<Security> {
  const response = await fetch("/api/auth/security");
  if (!response.ok) throw new Error(`security: ${response.status}`);
  return response.json();
}
