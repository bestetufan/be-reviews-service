import { headers } from "next/headers";

/**
 * The browser address reaches the API as X-Forwarded-For only when a trusted
 * proxy in front of the Next server wrote it. The proxy header name is opt-in
 * via TRUSTED_CLIENT_IP_HEADER; leaving it unset makes every request share the
 * Next server's address, which is stricter than accepting an address a client
 * can choose for itself.
 *
 * The value is forwarded verbatim. The API's ForwardedHeaders configuration
 * decides whether the peer may supply it and how many proxy hops to trust.
 */
export async function forwardedClientHeaders(): Promise<Record<string, string>> {
  const source = process.env.TRUSTED_CLIENT_IP_HEADER?.trim().toLowerCase();

  if (!source) {
    return {};
  }

  try {
    const incoming = await headers();
    const value = incoming.get(source)?.trim();

    return value ? { "X-Forwarded-For": value } : {};
  } catch {
    // A build-time or unit-test call has no incoming request; the API then
    // keeps its own peer address as the partition key.
    return {};
  }
}
