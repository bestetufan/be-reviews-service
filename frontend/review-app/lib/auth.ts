import { login, refreshAccessToken } from "@/app/actions";
import type { AuthOptions } from "next-auth";
import type { JWT } from "next-auth/jwt";
import CredentialsProvider from "next-auth/providers/credentials";

/**
 * NextAuth configuration lives outside the route file on purpose: a route module
 * may only export the HTTP handlers, otherwise the generated route types reject
 * the extra exports.
 */
export const authOptions: AuthOptions = {
  providers: [
    CredentialsProvider({
      name: "Credentials",
      credentials: {
        email: {
          label: "Email",
          type: "email",
          placeholder: "you@example.com",
          value: "",
        },
        password: { label: "Password", type: "password", value: "" },
      },

      async authorize(credentials) {
        if (!credentials?.email || !credentials.password) {
          return null;
        }

        return await login({
          email: credentials.email,
          password: credentials.password,
        });
      },
    }),
  ],
  pages: {
    signIn: "/login",
  },
  session: { strategy: "jwt" },
  secret: process.env.NEXTAUTH_SECRET,
  callbacks: {
    async jwt({ token, user, account, trigger, session }) {
      // The username is not a token claim, but the session keeps the handle so
      // the nav and profile links can render it. A successful rename pushes the
      // fresh value here without forcing a full sign-out.
      if (trigger === "update" && typeof session?.name === "string") {
        return {
          ...token,
          data: {
            ...token.data,
            user: { ...token.data.user, name: session.name },
          },
        };
      }

      // Initial signin contains a 'User' object from authorize method
      if (user && account) {
        return { ...token, data: user };
      }

      // The current access token is still valid
      if (Date.now() < token.data.validity.valid_until * 1000) {
        return token;
      }

      // The current access token has expired, but the refresh token is still valid
      if (Date.now() < token.data.validity.refresh_until * 1000) {
        return await refreshAccessToken(token);
      }

      // The current access token and refresh token have both expired
      // This should not really happen unless you get really unlucky with
      // the timing of the token expiration because the middleware should
      // have caught this case before the callback is called
      return { ...token, error: "RefreshTokenExpired" } as JWT;
    },
    async session({ session, token }) {
      session.user = token.data.user;
      session.tokens = token.data.tokens;
      session.validity = token.data.validity;
      session.error = token.error;
      return session;
    },
  },
};
