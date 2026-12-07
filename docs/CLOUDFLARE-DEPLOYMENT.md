# Blazor Toolkit Sample Browser on Cloudflare Containers

| | |
|---|---|
| **Status** | Rev 1 – ready for first deploy |
| **App** | `samples/Blazor.Toolkit.Samples` (Blazor Web App, .NET 10: Server, WebAssembly and Auto render modes) |
| **Target** | Cloudflare Container behind one Worker, at `/blazor-toolkit/` on `blazor-toolkit.<subdomain>.workers.dev` |
| **Deploys** | On every published GitHub Release (`.github/workflows/deploy-cloudflare.yml`), or by hand |
| **Access** | Public |
| **Based on** | `Cloudflare_Blazor_Migration_Guide_Revised.md` (v5) and `Kiri_Cloudflare_SampleBrowser_Guide.md`, used for the `ej2-blazor-samples` `/demos/` app |
| **Last updated** | 2026-12-07 |

> **Verify before relying on numbers:** Cloudflare instance types, limits and prices change. Re-check the [Containers](https://developers.cloudflare.com/containers/) and [Workers pricing](https://developers.cloudflare.com/workers/platform/pricing/) pages before sizing or cost sign-off.

---

## 1. Decision

The sample browser is a **Blazor Web App**, not a standalone WebAssembly app. The host prerenders every page and serves Interactive **Server** and **Auto** modes over SignalR, and the mode switcher lets visitors change between them. Static hosting (Workers Static Assets or Pages) can't run that, so:

| Option | Result |
|---|---|
| A. Static WebAssembly only | Rejected: loses Server and Auto modes and server prerendering |
| **B. Cloudflare Container** | **Chosen.** The whole app runs unchanged; the account is on Workers Paid |
| C. Host elsewhere, Cloudflare in front | Not needed |

Unlike `ej2-blazor-samples`, this repo is public and restores only from nuget.org, so **GitHub-hosted runners can build and deploy it**. No Jenkins or VPN is needed.

---

## 2. How it fits together

```text
GitHub Release published
        │
        ▼
GitHub Actions (ubuntu-latest)
  dotnet publish linux-x64 ─► deploy/cloudflare/container/app
  wrangler deploy ─► docker build ─► registry.cloudflare.com
        │
        ▼
Browser ─► https://blazor-toolkit.<subdomain>.workers.dev/blazor-toolkit/
           Worker "blazor-toolkit" ─► Container "SamplesContainer" (ASP.NET Core :8080)
```

The Worker:

- redirects `/` and `/blazor-toolkit` to `/blazor-toolkit/` (302);
- sends everything under `/blazor-toolkit/` to a container instance, pinned with the `bt_shard` cookie so a SignalR circuit stays on one instance;
- returns 404 for anything else.

---

## 3. Repository changes

### 3.1 App changes (`samples/`)

| File | Change | Why |
|---|---|---|
| `Blazor.Toolkit.Samples/Program.cs` | `UsePathBase(PathBase)` when the `PathBase` setting is present; skip `UseHttpsRedirection` in that case | Nothing in a container provides the sub-path (IIS did this with a virtual directory). Without it, Blazor fails with *"The URI is not contained by the base URI"*. HTTPS ends at Cloudflare; the container only has HTTP. |
| `Blazor.Toolkit.Samples/Components/App.razor` | `<base href>` is now `Request.PathBase + "/"` | One source for every environment: `/` for `dotnet run`, `/blazor-toolkit/` in the container. No hard-coded base (finding P6 in the migration spec) and no build-time rewrite. |
| 5 pages in `Blazor.Toolkit.Samples.Client/Pages` | Root-relative links (`href="/getting-started"`) made relative (`href="getting-started"`) | A leading `/` skips the base path and lands on the Worker's 404. |

`PathBase` is empty locally, so `dotnet run` and the Playwright tests behave as before.

### 3.2 Cloudflare project (`deploy/cloudflare/`)

```text
deploy/cloudflare/
├── container/
│   ├── Dockerfile        ← copies the published app; aspnet:10.0-noble-chiseled-extra
│   ├── .dockerignore
│   └── app/              ← publish output (git-ignored, created by CI or by hand)
├── src/index.ts          ← Worker + SamplesContainer class
├── wrangler.jsonc
├── package.json          ← wrangler, @cloudflare/containers, typescript (exact versions)
├── package-lock.json
├── tsconfig.json
└── .gitignore
```

Key settings:

| Setting | Value | Notes |
|---|---|---|
| Worker name | `blazor-toolkit` | Sets the `*.workers.dev` host |
| Base image | `mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra` | `-extra` has ICU; the samples use en, ar-AE, de-DE, fr-CH and zh-CN |
| `PathBase` | `/blazor-toolkit` | Set in the Dockerfile and passed again by the container class |
| `instance_type` | `basic` | Measured ~100 MiB (§6); raise after a load test |
| `max_instances` | `2` | Room for one extra instance during rollouts |
| `SHARDS` (Worker var) | `1` | Raise to spread visitors over more instances; keep ≤ `max_instances` |
| `sleepAfter` | `15m` | Shorter is cheaper but gives more cold starts |
| `DOTNET_gcServer` | `0` | Workstation GC, lower baseline memory |

### 3.3 Deploy workflow (`.github/workflows/deploy-cloudflare.yml`)

| Trigger | Behaviour |
|---|---|
| `release: published` | Deploys the released tag. Runs next to `release.yml` (NuGet publish); one doesn't block the other. |
| `workflow_dispatch` | Re-deploy by hand, optionally from a given tag or branch |

Steps: check secrets → `dotnet publish -r linux-x64 --self-contained false` → `npm ci` (pinned Wrangler) → type-check the Worker → `wrangler deploy` (builds the image on the runner's Docker Engine and pushes it) → smoke test that `/blazor-toolkit/` returns 200, retrying for up to 3 minutes to allow for the cold start.

The job uses the `cloudflare` GitHub environment, so it can later get required reviewers or branch rules without a workflow change. `DOCKER_CONFIG` points to a temp folder so the registry login isn't left on the runner.

The repo-wide ESLint security scan ignores the published app and generated Worker types (`eslint.config.mjs`).

---

## 4. One-time setup

### 4.1 Cloudflare API token

| Rule | Detail |
|---|---|
| Token type | **Account API token** (Manage Account → Account API Tokens). Check it with `GET /accounts/<id>/tokens/verify`; `/user/tokens/verify` fails for account tokens. |
| Permissions | **Workers Scripts: Edit**, **Containers: Edit**, **Account Settings: Read**. Add **Workers Routes: Edit** when the custom domain is added (§7). Without the first two, the first deploy fails with 403 on `/workers/scripts/<name>/secrets`. |
| Scope | This account only |
| Plan | Workers Paid (Containers aren't on the Free plan) |
| Handling | Never paste the token into chat, logs or tickets. If it's ever shown in plain text, roll it. |

### 4.2 GitHub secrets

In **Settings → Secrets and variables → Actions** (repository, or the `cloudflare` environment):

| Secret | Value |
|---|---|
| `CLOUDFLARE_API_TOKEN` | The token from §4.1 |
| `CLOUDFLARE_ACCOUNT_ID` | The organization's account ID |

### 4.3 First deploy

Run **Actions → Deploy samples to Cloudflare → Run workflow** on the release tag, or publish a release. The first deploy takes a few minutes while Cloudflare provisions the container. The run's environment link shows the URL.

---

## 5. Run and test locally

Needs the .NET 10 SDK, Node.js 20+ and a Docker-compatible engine (Kiri, Rancher Desktop with `dockerd`, or Podman; Docker Desktop isn't used, per company policy).

```powershell
dotnet publish samples/Blazor.Toolkit.Samples/Blazor.Toolkit.Samples.csproj -c Release -r linux-x64 --self-contained false -o deploy/cloudflare/container/app
```

```powershell
docker build --platform linux/amd64 -t blazor-toolkit:local deploy/cloudflare/container
```

```powershell
docker run --rm -p 8088:8080 --name bt-local blazor-toolkit:local
```

Open `http://localhost:8088/blazor-toolkit/` and check:

| Check | What to look for |
|---|---|
| Home page and navigation | Links stay under `/blazor-toolkit/` |
| Refresh on a deep link | e.g. `/blazor-toolkit/buttons/button` reloads |
| DevTools → Network | No 404s. Linux file names are case-sensitive. |
| Mode switcher | Server mode: `/blazor-toolkit/_blazor/negotiate` 200 and a WebSocket. WebAssembly mode: `_framework/*.wasm` load. |
| Localization | ar-AE renders right to left; de-DE number and date formats change |

To run the Worker and container together through the local engine: `npm run dev` in `deploy/cloudflare`.

To deploy from a PC instead of CI (rarely needed):

```powershell
$env:CLOUDFLARE_ACCOUNT_ID = "<account id>"
```

```powershell
$env:CLOUDFLARE_API_TOKEN = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR((Read-Host -AsSecureString "Cloudflare API token")))
```

```powershell
npm --prefix deploy/cloudflare run deploy
```

Afterwards, run `docker logout registry.cloudflare.com`: Wrangler stores that login unencrypted in `%USERPROFILE%\.docker\config.json`.

---

## 6. Local results (7 Dec 2026, Kiri on Windows 11, commit `767d0b0` + this change)

| Measure | Result | What it means |
|---|---|---|
| Publish output | **76 MB, 645 files** | Much smaller than `ej2-blazor-samples` (2.1 GB) |
| Docker image | **105 MB** | Fast pulls on cold start |
| Fresh container to first 200 | **~11.5 s** locally | Includes container creation and first-request JIT. Measure on Cloudflare after `sleepAfter`. |
| Memory | **~70 MiB** idle, **~100 MiB** after browsing in Auto and Server modes (one user) | `basic` is enough to start; size from a load test plus 30% |
| Routing | Home, `getting-started` and `buttons/button` 200; 125 resources, **no failed requests**; `<base href="/blazor-toolkit/">` | Path base works |
| Server mode | `/blazor-toolkit/_blazor/negotiate` 200; no console errors | SignalR works under the sub-path |
| Worker | `tsc` passes; `wrangler deploy --dry-run` reaches the image build | Config is valid |

**Not covered yet:** a real Cloudflare deploy (needs the secrets), a true cold start on Cloudflare, Cloudflare memory metrics, and many concurrent Server-mode users.

---

## 7. Custom domain (later)

Once the other app services are migrated, and the zone is in the same Cloudflare account:

1. Add a route to `wrangler.jsonc`:

   ```jsonc
   "routes": [{ "pattern": "<domain>/blazor-toolkit*", "zone_name": "<zone>" }]
   ```

2. Add **Workers Routes: Edit** to the token.
3. Optionally set `"workers_dev": false` so only the custom domain serves the app.
4. Deploy, then run the §5 checks against the custom domain.

Routing only `/blazor-toolkit*` leaves the rest of the site untouched. If the samples must live at the domain root instead, change `BASE` in `src/index.ts` and `PathBase` in the Dockerfile together.

---

## 8. Operational rules

| Topic | Rule |
|---|---|
| **Cold start vs. cost** | `sleepAfter` sets the balance. If cold starts on Cloudflare are over a few seconds, lengthen it during working hours or accept it off-peak. |
| **Restarts** | Deploys, sleep and host maintenance drop live Server-mode circuits. The app's `ReconnectModal` prompts the user to reload. |
| **Data Protection keys** | Container disk is temporary, so keys regenerate on restart. The samples have no sign-in, so only an in-flight antiforgery form post can fail; accepted. |
| **Capacity** | Raise `SHARDS` and `max_instances` together when one instance isn't enough. |
| **Secrets** | None needed today. If a sample ever needs one, store it with `wrangler secret put` and pass it through `envVars` in `SamplesContainer`; never in the Dockerfile. |
| **Tool versions** | `wrangler`, `@cloudflare/containers` and `typescript` are pinned in `deploy/cloudflare/package.json`; update them on purpose and commit the lock file. |

---

## 9. Validation checklist (after each deploy)

- [ ] `/` and `/blazor-toolkit` redirect to `/blazor-toolkit/`
- [ ] Deep links and refresh work
- [ ] No 404s or console errors
- [ ] Server mode uses a WebSocket and survives 10+ minutes of use
- [ ] WebAssembly and Auto modes load `_framework` files
- [ ] ar-AE, de-DE, fr-CH and zh-CN render correctly
- [ ] Cold start measured on Cloudflare
- [ ] Cloudflare usage reviewed after 7 and 30 days

---

## 10. Remove the deployment

```powershell
npx --prefix deploy/cloudflare wrangler delete --config deploy/cloudflare/wrangler.jsonc
```

If the container application or image remains, delete it in the dashboard (**Workers & Pages → Containers**).

---

## 11. Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| Workflow fails at "Verify Cloudflare secrets" | Secrets not set | §4.2 |
| 403 on `/workers/scripts/blazor-toolkit/secrets` | Token missing Workers Scripts or Containers Edit | §4.1 |
| `"/app": not found` during the image build | Publish step skipped | Publish into `deploy/cloudflare/container/app` first |
| *"The URI … is not contained by the base URI"* | `PathBase` not set in the container | Check the Dockerfile `ENV` and `envVars` |
| A link goes to `/<page>` and returns "Not found" | Root-relative `href="/…"` in a sample | Make it relative |
| Page without styles, or scripts 404 | File name casing differs on Linux | Fix the reference's casing |
| Dates or Arabic text look wrong | Base image without ICU | Keep the `-extra` image |
| `_blazor` falls back to long polling | WebSocket upgrade altered | The Worker must pass `/_blazor` requests through unchanged |
| Container restarts or runs out of memory | Instance too small | Raise `instance_type` |
| `failed to connect … pipe/kiri` (local) | Kiri app not running | Start Kiri, run `kiri doctor` |

---

## Revision history

| Rev | Date | Change |
|---|---|---|
| 1 | 2026-12-07 | Adapted from the `ej2-blazor-samples` migration spec (v5) and Kiri PoC guide for this repo. Option B (Container) chosen because the app needs Server and Auto modes. Changes from the source specs: GitHub Actions on release instead of Jenkins (public repo, nuget.org only); `<base href>` follows the request path base instead of being rewritten per build; base path `/blazor-toolkit/`; `basic` instance from measured memory; sticky routing with a configurable shard count; local results added (§6). |
