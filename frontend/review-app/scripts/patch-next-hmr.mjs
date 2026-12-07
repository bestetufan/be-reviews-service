/**
 * Next.js 16.4.6 still has an unfixed dev-only HMR reconnect loop
 * (vercel/next.js#98212): a visibility change that lands while the HMR socket
 * is CONNECTING closes it, and the close handler schedules another connection.
 * Because every successful `onopen` resets the retry counter, the client keeps
 * reconnecting forever.
 *
 * The app cannot recover from that loop from user code, so this postinstall
 * step applies the upstream-proposed fix to the installed copy of Next:
 *   - clear the stale socket's close/error handlers before closing it, so the
 *     old socket cannot schedule another init;
 *   - only reconnect on visibility/online when the socket is fully CLOSED, not
 *     while it is still CONNECTING.
 *
 * The script is idempotent and does nothing when the expected code is absent
 * (for example after Next fixes the bug and the snippets change).
 */
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const appRoot = join(dirname(fileURLToPath(import.meta.url)), "..");
const nextDist = join(appRoot, "node_modules", "next", "dist");

const FILES = [
  "client/dev/hot-reloader/app/web-socket.js",
  "client/dev/hot-reloader/pages/websocket.js",
  "esm/client/dev/hot-reloader/app/web-socket.js",
  "esm/client/dev/hot-reloader/pages/websocket.js",
];

const APP_CLOSE = `        if (webSocket) {
            webSocket.close();
        }`;
const APP_CLOSE_PATCHED = `        if (webSocket) {
            webSocket.onclose = null;
            webSocket.onerror = null;
            webSocket.close();
        }`;

const PAGES_CLOSE = `        if (source) source.close();`;
const PAGES_CLOSE_PATCHED = `        if (source) {
            source.onclose = null;
            source.onerror = null;
            source.close();
        }`;

let patched = 0;

for (const relative of FILES) {
  const file = join(nextDist, relative);
  if (!existsSync(file)) {
    continue;
  }

  const before = readFileSync(file, "utf8");
  let after = before;

  after = after.replace(APP_CLOSE, APP_CLOSE_PATCHED);
  after = after.replace(PAGES_CLOSE, PAGES_CLOSE_PATCHED);
  after = after.replaceAll(
    "webSocket.readyState !== WebSocket.OPEN",
    "webSocket.readyState === WebSocket.CLOSED"
  );
  after = after.replaceAll(
    "source.readyState !== WebSocket.OPEN",
    "source.readyState === WebSocket.CLOSED"
  );

  if (after !== before) {
    writeFileSync(file, after);
    patched += 1;
    console.log(`[patch-next-hmr] patched ${relative}`);
  }
}

if (patched === 0) {
  console.log("[patch-next-hmr] nothing to patch (already fixed or unsupported)");
}
