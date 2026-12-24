# Portfolio agent guide

## Start here

**Write a contract before you change anything.** Put it in your first reply, and in `PROGRESS.md` for work that will span sessions:

- **Goal:** the outcome, in one sentence.
- **Inputs:** the files, issue or data you start from.
- **Output:** what will change: files, behavior, a pull request.
- **Constraints:** the rules below and anything the request rules out.
- **done_when:** the command whose result proves the work, such as a named test that fails now and will pass.

**Prove it; don't predict it.**

1. Write a test that fails on the current code, run it, and show the failure. For docs-only work, done_when is the check that covers the files (`npx prettier --check <files>` and `python3 scripts/check_agent_rules.py`).
2. Make the change.
3. Run the full suite: `npm run quality` (formatting, lint, typecheck, coverage and Playwright), plus `dotnet test api/PortfolioAsk.slnx` when the change touches `api/`.
4. Run `/code-review` on the diff and fix or answer its findings before marking the pull request ready.
5. Report every check you ran and its result. For anything still failing, give the expected result, the actual result and the output, and name any check you did not run.

Stop after three attempts at the same failure, or as soon as an attempt gives the same result as the one before, and report what you tried instead of trying again. Never edit, skip or loosen the test that grades a fix to make it pass; if that test is wrong, stop and say why. "Should pass now" is not done: done_when passing in this session is.

**Where things live**

- Commands: [Commands](#commands) below.
- Principles: [docs/product.md](docs/product.md) (who the site is for, what it will not do) and [docs/design.md](docs/design.md) (look, motion, tokens). Read them before changing content or a screen.
- Checking a change in a browser: the `verify` skill, [.claude/skills/verify/SKILL.md](.claude/skills/verify/SKILL.md).
- Design: [docs/architecture.md](docs/architecture.md) (diagrams; some parts are stale, so trust the code), [docs/adr/](docs/adr/) (why) and [docs/security.md](docs/security.md) (threat model for Ask my portfolio).
- Code: [Where to work](#where-to-work) below maps `src/`; [Ask my portfolio](#ask-my-portfolio-api) covers `api/`; `infra/` is Terraform.
- Tests: colocated `src/**/*.test.ts(x)` (Vitest), `e2e/` (Playwright), `api/tests/` (xUnit).
- Deploying: [deploy/README.md](deploy/README.md) and [Verification and delivery](#verification-and-delivery) below.

**Rules a check enforces.** When a rule keeps being broken, add a check (a test, a lint rule, a hook, a CI step) rather than another line of prose.

- Branch names never start with `claude`, nothing is pushed straight to `main`, and nothing is force-pushed (`--force-with-lease` on your own unmerged branch is fine). `.claude/hooks/branch_guard.py` stops those commands in Claude Code, and `agent-rules.yml` fails a pull request from such a branch.
- Docs never name a server: no IP addresses (examples use 192.0.2.0/24, 198.51.100.0/24 or 203.0.113.0/24), home folder paths, SSH user names or private instance names. `scripts/check_agent_rules.py`, run by `agent-rules.yml`, checks every tracked Markdown file, and every tracked file for the terms in the `AGENT_RULES_FORBIDDEN` repository variable. Run it before pushing.
- `.claude/settings.json` keeps Claude Code from reading `.env` files.
- Commits and pull requests carry no AI attribution: no `Co-Authored-By` or session-link lines and no "Generated with" footers. `.claude/settings.json` (`attribution`) and `.codex/config.toml` (`commit_attribution`) turn them off; Gemini CLI has no such setting, so `.gemini/settings.json` points it at this file and this rule.
- The homepage renders without hydration errors: `e2e/portfolio.spec.ts`.
- The homepage's first load stays inside its budget: `e2e/load-budget.spec.ts`.
- Animated components use Framer Motion's `m`, never `motion`, so the page loads only the features `src/App.tsx` picks: `no-restricted-imports` in `eslint.config.js`.
- `api/corpus.json` stays an allowlist of named files: `api/tests/PortfolioAsk.Tests/CorpusLoaderTests.cs`.

**`PROGRESS.md`** (git-ignored) carries long work between sessions: the contract, what is done, decisions, dead ends and the next step. Read it first if it exists, and delete it once the work merges.

## Scope and workspace

This repository is Nathan Zimmerman's public portfolio: a React/TypeScript SPA built with Vite, Tailwind, and Radix UI. It features four separately deployed sibling repositories: `../wheelhouse` (calendar.nathanzimmerman.com), `../know-ball` (knowball.), `../rabbit-ears` (rabbitears.) and `../brick-breaker-resume` (resume.). They are independent Git repositories, not npm workspaces. Read a sibling's `AGENTS.md` before changing it. Nerdle, Sudoku and Blackjack are retired: they appear only under Earlier projects with GitHub links, so do not add live links or subdomains for them.

Preserve unrelated working-tree changes. `docs/architecture.md` has broader design context, but some descriptions are stale; use current imports, scripts, and configuration to verify behavior. Update this guide when changing its documented entry points or commands.

## Where to work

- `src/App.tsx` routes `/`, `/projects/:slug` (the project page, `src/pages/ProjectDetail.tsx`, loaded lazily), `/privacy` (`src/pages/Privacy.tsx`, also lazy) and the catch-all 404. `src/pages/Index.tsx` composes the homepage and scrolls to a `#section` hash on arrival.
- `src/data/portfolioData.ts` is the one source for project content: `projectEntries` feeds both the cards in `src/components/Projects.tsx` and the project pages, and `earlierProjects` is the retired list. Each entry imports its screenshot set, an MP4 in `src/assets/video/` and a diagram SVG in `src/assets/diagrams/`; the README's "Adding a featured project" lists the steps. Experience content lives in the same file.
- `src/components/Hero.tsx` owns the hero backdrop and pointer spotlight; `HeroGame.tsx` renders the playable portrait card, and the game rules live in `src/lib/brickBreaker.ts`. The Experience git graph reads `experienceItems` and `careerOriginItems` from the data file.
- `src/components/Navigation.tsx` owns active section navigation on the homepage.
- `src/components/`: visible portfolio sections; `ui/` and `shared/` contain reusable elements.
- `src/contexts/ThemeContext.tsx`: saves `light`/`dark` under the `theme` localStorage key and defaults to dark when no valid value is saved.
- `src/lib/`: shared helpers, analytics, and skill metrics. The `@/` import alias resolves to `src/`.
- `src/index.css`, `tailwind.config.ts`, and `src/assets/`: styling and bundled imagery; `public/` contains directly served assets and `_headers`. Colors go through semantic tokens defined for both themes in `src/index.css` (`border-edge`, `border-edge-strong`, `bg-surface`, `text-brand`, `text-success`), not raw `slate-*`/`sky-*` light and dark pairs. `Card` (`.glass-card`) is the one card surface. Fonts are self-hosted from `@fontsource-variable` and the Latin files are preloaded by a plugin in `vite.config.ts`; keep text at 12 px or larger.
- `infra/`: Terraform for the GCP project every app runs in (the VM, its address and firewall, and uptime checks, alerts and SLOs for every app), run by hand; CI only runs `terraform fmt -check` and `validate`. Real project, VM, domain and email values live in its git-ignored `terraform.tfvars`, never in committed files. See `infra/README.md`.

## Commands

Run from this repository root. Node 26 LTS is specified by `.nvmrc`, `package.json`, and the Dockerfile; CI reads `.nvmrc`. Keep them aligned.

`npm run typecheck` uses TypeScript 7's `tsc`, installed through the `@typescript/native` alias. The `typescript` alias supplies Microsoft's TypeScript 6 compatibility API for ESLint. Preserve both aliases when updating dependencies.

- Install: `npm ci`.
- Develop: `npm run dev` (configured port **8081**).
- Build: `npm run build` produces `dist/`, builds `src/entry-server.tsx` for the server into `dist-ssr/`, then `scripts/prerender-routes.mjs` renders the homepage body into `dist/index.html` (which `src/main.tsx` hydrates; it deletes `dist-ssr/` when done) and writes `dist/projects/<slug>/index.html` and `dist/privacy/index.html` (per-page title, canonical and preview tags) , `dist/404.html` (noindex) and `dist/sitemap.xml`; preview with `npm run preview`. Project URLs end in `/`, which is the canonical form.
- Unit/component tests: `npm test`; target a file with `npm test -- src/components/Contact.test.tsx`.
- Static checks: `npm run lint` and `npm run typecheck`.
- Coverage: `npm run test:coverage` (Vitest/Testing Library).
- Browser tests: `npm run test:e2e`; install Chromium first with `npx playwright install chromium` if needed.
- Full CI gate: `npm run quality` runs formatting, lint, typecheck, coverage, and Playwright. Playwright normally builds and serves the production app; see the server-reuse caveat below.
- Project screenshots: `npm run images:project -- <screenshot.png> <slug>` writes the PNG source plus 1200 px and 600 px AVIF/WebP to `src/assets/`; see the README's Project screenshots section.
- Link-preview cards: `npm run images:social` redraws `public/og-image.jpg` and `public/og/<slug>.jpg` (set `CHROMIUM_PATH` to an installed Chromium if Playwright has not downloaded one). Rerun after changing a project's title, tagline or screenshot.
- Project page diagrams: `npm run diagrams` renders `docs/diagrams/*.mmd` to `src/assets/diagrams/*.svg` with Mermaid CLI (downloaded by `npx`); set `PUPPETEER_EXECUTABLE_PATH` to an installed Chromium if it cannot download one. Copy a project's README diagram into `docs/diagrams/` when it changes.
- Formatting: `npx prettier --check <files>` or `npx prettier --write <files>`. A scoped formatting check is sufficient for documentation-only edits.

## Behavior to preserve

- Check desktop/mobile layouts, keyboard controls, accessible labels, and reduced-motion behavior when changing UI or animations. Reuse Tailwind tokens and existing UI primitives.
- The homepage is prerendered and hydrated, so its first render must not read browser-only state: no `window`, `localStorage` or `matchMedia` during render. Read reduced motion with `usePrefersReducedMotion` (`src/lib/`), and style by theme with `dark:`/`[html.light_&]:` classes instead of `useTheme().theme`. `e2e/portfolio.spec.ts` fails on hydration errors.
- The hero game must stay pausable, start paused under reduced motion, and stop when scrolled out of view.
- Project recordings play on card hover only for a fine pointer without reduced motion, and the project page autoplays its recording only without reduced motion. Keep videos muted, `playsInline`, and `preload="none"` on cards.
- Contact submission uses EmailJS in `src/components/Contact.tsx`. Configuration names are `VITE_EMAILJS_SERVICE_ID`, `VITE_EMAILJS_TEMPLATE_ID`, and `VITE_EMAILJS_PUBLIC_KEY`. Browser environment variables are public; do not place secrets in them. Preserve validation and submission cooldowns, and mock external delivery in tests.
- Keep project links, resume claims, and metrics consistent across their consumers; preserve the public `/resume.pdf` link.
- Tests are colocated as `*.test.ts(x)`; `src/setupTests.ts` supplies browser mocks. `e2e/portfolio.spec.ts` covers Chromium desktop/mobile, including a card to project page round trip. Coverage thresholds live in `vite.config.ts`.

## Ask my portfolio (`api/`)

`api/` is a .NET 11 solution (`api/PortfolioAsk.slnx`, SDK pinned by `api/global.json`) for the "Ask my portfolio" box ([ADR 0001](docs/adr/0001-ask-my-portfolio.md), threat model in `docs/security.md`): `PortfolioAsk.Core` (index model, in-memory cosine search, `GitHubLinks`, and `OnnxEmbeddingGenerator`, a local bge-small model behind Microsoft.Extensions.AI's `IEmbeddingGenerator`), `PortfolioAsk.Indexer` (corpus allowlist, Markdown chunker, `build` and `check` commands) and `PortfolioAsk.Api` (minimal API: `POST /api/ask`, `GET /api/ask/meta`, `GET /api/ask/health`).

- The API answers with Claude Haiku 5.5 through the Anthropic SDK's `IChatClient` adapter (`Ask/AnthropicModel.cs`: thinking off, effort low, JSON schema output). Every call goes through `KillSwitchChatClient` (`Ask:Enabled`, off by default) and `TokenBudgetChatClient` (`Ask:DailyTokenBudget`). Per-address and global rate limits, the Origin check and a 2 KB body cap sit in front. The model returns prose and source numbers only; `AnswerValidator` builds every citation link and turns an uncited, cut-off or declined answer into a refusal. Retrieved text is data, never instructions: keep it inside `<source>` blocks (`PromptBuilder`).
- Production has no API key: `AnthropicModel.CreateClient` signs in with Workload Identity Federation when `ANTHROPIC_FEDERATION_RULE_ID` is set, getting the identity token from the VM's Google metadata server or, in GitHub Actions, the job's OIDC token (`Ask/IdentityTokens.cs`). `ANTHROPIC_API_KEY` is for local runs only, never a `VITE_` variable, never committed and never logged; the API logs outcome, score, tokens and time, never the question. Tests use `FakeChatClient`, or the real adapter with HTTP answered locally, so CI needs no key.
- Run it locally after building `api/index.json`: `Ask__Enabled=true dotnet run --project api/src/PortfolioAsk.Api` (port 5090; `appsettings.Development.json` points at the index and model). Without a key, answerable questions return 503 `unavailable`.
- The homepage section is `src/components/Ask.tsx` (with `AskAnswer.tsx` and `src/lib/askClient.ts`). It renders, and the nav shows its link, only when `GET /api/ask/meta` answers `enabled: true`; while the API is off or missing the site looks as it did. It is its own lazy chunk, so the first load does not grow. `npm run dev` proxies `/api` to port 5090. Answer text is rendered as React text (bullets, inline code and `[n]` markers only), never as HTML, and citation links must start with `https://github.com/`. `e2e/ask.spec.ts` stubs `/api/ask*`, so Playwright never reaches the model.

- `api/corpus.json` is an allowlist: only the files it names, in the five repositories, can ever be indexed. Never widen it to globs like `**`, archives or notes; `CorpusLoaderTests` guards this.
- `api/models/manifest.json` pins the embedding model by SHA-256; `api/scripts/fetch-model.sh` downloads it to `api/models/files/` (not committed). `api/scripts/fetch-corpus.sh` clones the sibling repositories into `api/corpus-repos/`, writes `api/generated/portfolio.md` from `portfolioData.ts` (`scripts/export-site-data.mjs`) and prints the indexer's `--repo` arguments.
- Tests: `dotnet test api/PortfolioAsk.slnx` (no model needed). Build and check an index: `dotnet run --project api/src/PortfolioAsk.Indexer -- build --corpus api/corpus.json --manifest api/models/manifest.json --models api/models/files --out api/index.json $(api/scripts/fetch-corpus.sh)`, then `check --index api/index.json --manifest api/models/manifest.json --models api/models/files --evals api/evals/evals.json`.
- The paid eval: `api/tests/PortfolioAsk.Evals` runs every `api/evals/evals.json` case through the real pipeline and model with `dotnet test api/tests/PortfolioAsk.Evals --filter Category=Eval`. It skips without `ANTHROPIC_FEDERATION_RULE_ID` or a local `ANTHROPIC_API_KEY`, needs a built `api/index.json` and the model files, and reads `Ask__*` settings (for example `Ask__MinScore`, `Ask__Thinking`) from the environment. Every must-refuse case must be refused by the model or the retrieval gate (an outage, the budget or the kill switch fails the run instead of counting as a refusal), the citation hit rate must be at least 90% and false refusals at most 10%. `.github/workflows/ask-evals.yml` runs it by hand, signing in through the federation rule for the `evals` environment (its IDs are environment variables, not secrets). Tune the retrieval gate and thinking from this eval, never from live traffic.
- Rules to keep: index only what `api/corpus.json` allows (never notes or interview material); no credential is ever a `VITE_` variable, in the image or in a log, and production stays keyless; keep every cap (kill switch, daily budget, `max_tokens`, rate limits, prepaid credit); retrieved text is data, never instructions. A change to any of those, a new secret or a new outside service updates `docs/security.md` and the ADRs in the same pull request. `/privacy` (`src/pages/Privacy.tsx`, prerendered by `scripts/prerender-routes.mjs`) must stay true to what the site sends.
- `.github/workflows/ask.yml` runs all of that on pull requests that touch the API, the docs, `deploy/` or the project data; the retrieval check must find an expected file in the top 6 for at least 90% of `api/evals/evals.json`'s answerable questions. It also builds `api/Dockerfile`, with the index and model baked in. On `main`, and nightly when `api/scripts/index-is-current.sh` finds that a file the index reads (a repository's `api/corpus.json` includes, or this site's project data and indexer) has changed, it pushes `ghcr.io/natezimm/nathanzimmerman-ask` and deploys `deploy/compose.yaml` to `~/portfolio-ask` on the VM (port 8095, 256 MB cap). The nginx location (`deploy/nginx-ask.conf`) and the federation IDs in the VM's `.env` are set up by hand; `deploy/README.md` has the steps and the kill switch.

## Verification and delivery

Run relevant checks for the change and use `npm run quality` for broad application changes. Report failures and checks not run.

All five repos default to Playwright port 4173, and local runs reuse a server already listening there. Stop unrelated previews and run browser suites sequentially to avoid testing the wrong app or stale build. This repo can use another port with `PLAYWRIGHT_PORT=4174 npm run test:e2e`.

`.github/workflows/deploy.yml` gates pull requests and pushes to `main`; a successful push to `main` deploys `dist/` to GCP. Every page is a prerendered file, so the VM's nginx answers other paths with `dist/404.html` and a 404 status (`deploy/nginx-site.conf`); a new route needs its own prerendered file. Old hashed files in `assets/` are kept for a week after a deploy so open tabs can still load lazy pages. The theme script in `index.html` is allowed by its hash in the CSP: editing it fails the build until the new hash is in `deploy/nginx-security-headers.conf` and `public/_headers`. Build, coverage, and browser-report directories are generated output. `.github/workflows/security.yml` runs CodeQL (TypeScript/JavaScript and the workflows), GitHub's dependency review on pull requests and an audit of shipped npm packages for high or critical advisories, on pull requests, `main` and every Monday; it is apart from the deploy, so a new advisory never holds one. Actions are pinned to commit SHAs with their version in a comment (`@<sha> # v7`); Dependabot updates both.
