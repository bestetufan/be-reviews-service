"use client";
import { SessionProvider } from "next-auth/react";
import type { Session } from "next-auth";
import React, { ReactNode } from "react";

interface Props {
  children: ReactNode;
  /**
   * The session read on the server in the root layout. Passing it means the
   * provider does not fetch `/api/auth/session` on mount, so the header and
   * footer never paint signed-out while waiting for that round trip.
   */
  session: Session | null;
}

function SessionWrapperProvider({ children, session }: Props) {
  return <SessionProvider session={session}>{children}</SessionProvider>;
}

export default SessionWrapperProvider;
