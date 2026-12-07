import { Container, getContainer } from "@cloudflare/containers";

/** Public path the sample browser is served under. Must match PathBase in the Dockerfile. */
const BASE = "/blazor-toolkit";
const SHARD_COOKIE = "bt_shard";

export interface Env {
  SAMPLES: DurableObjectNamespace<SamplesContainer>;
  SHARDS: string;
}

export class SamplesContainer extends Container<Env> {
  defaultPort = 8080;
  // Shorter means cheaper but more cold starts.
  sleepAfter = "15m";
  envVars: Record<string, string> = { PathBase: BASE };
}

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    const url = new URL(request.url);

    if (url.pathname === "/" || url.pathname === BASE) {
      return Response.redirect(new URL(`${BASE}/`, url).toString(), 302);
    }

    if (url.pathname.startsWith(`${BASE}/`)) {
      return routeToContainer(request, env);
    }

    return new Response("Not found", { status: 404 });
  },
};

/**
 * Interactive Server render mode keeps a SignalR circuit on one instance,
 * so each browser is pinned to one container instance with a cookie.
 */
async function routeToContainer(request: Request, env: Env): Promise<Response> {
  const shards = Math.max(1, Number.parseInt(env.SHARDS, 10) || 1);
  const cookie = request.headers.get("Cookie") ?? "";
  const match = cookie.match(new RegExp(`(?:^|;\s*)${SHARD_COOKIE}=(\d+)`));
  const shard = match ? Number(match[1]) % shards : Math.floor(Math.random() * shards);

  const response = await getContainer(env.SAMPLES, `samples-${shard}`).fetch(request);

  // Keep an existing pin, and never touch a WebSocket upgrade.
  if (match || response.status === 101) {
    return response;
  }

  const pinned = new Response(response.body, response);
  pinned.headers.append(
    "Set-Cookie",
    `${SHARD_COOKIE}=${shard}; Path=${BASE}; Secure; HttpOnly; SameSite=Lax`,
  );
  return pinned;
}
