/**
 * The role names the API writes into the access token. This module stays free
 * of server imports so client components (the nav, the footer) can use the same
 * spelling as `lib/backend.ts`.
 */
export const ADMIN_ROLE = "Admin";

export function hasAdminRole(role?: string | null): boolean {
  return role === ADMIN_ROLE;
}
