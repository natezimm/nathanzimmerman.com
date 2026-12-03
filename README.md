# Nathan Zimmerman, portfolio

My portfolio at [nathanzimmerman.com](https://nathanzimmerman.com): a React and TypeScript single-page site that features my projects with live demos, screen recordings and a page of details for each.

[![CI](https://github.com/natezimm/nathanzimmerman.com/actions/workflows/deploy.yml/badge.svg)](https://github.com/natezimm/nathanzimmerman.com/actions/workflows/deploy.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Live site](https://img.shields.io/badge/site-nathanzimmerman.com-0369a1)](https://nathanzimmerman.com)

## What's on it

- **A playable hero**: the portrait card is a small Brick Breaker game that pauses off screen and under reduced motion.
- **Featured projects**: [Wheelhouse](https://calendar.nathanzimmerman.com), [Know Ball](https://knowball.nathanzimmerman.com), [Rabbit Ears](https://rabbitears.nathanzimmerman.com) and [Brick Breaker Resume](https://resume.nathanzimmerman.com). Each card plays a short recording on hover and links to its demo, its code and a project page at `/projects/<slug>` with the problem, engineering highlights and architecture diagram.
- **Earlier projects**: Nerdle, Sudoku and Blackjack, whose demos are retired, with links to their code.
- **Ask my portfolio**: a question box that answers from the READMEs, architecture notes and decision records of my repositories, with a link to every source. It refuses rather than guesses, and its spend is capped. See [`docs/adr/0001-ask-my-portfolio.md`](docs/adr/0001-ask-my-portfolio.md).
- **Experience** as a git graph, a contact form through EmailJS, and light and dark themes.

See [`docs/architecture.md`](docs/architecture.md) for runtime boundaries, quality gates, deployment and how the five project repositories are hosted, [`docs/security.md`](docs/security.md) for the threat model and [`docs/adr/`](docs/adr/README.md) for decision records.

## Quick start

Use Node 26 LTS (see `.nvmrc`).

Typechecking uses TypeScript 7 through the `@typescript/native` npm alias. The
`typescript` dependency aliases Microsoft's TypeScript 6 compatibility package
for tools such as ESLint that still need the compiler API. Keep both aliases
when updating dependencies; `npm run typecheck` runs TypeScript 7's `tsc`.

1. `npm ci`
2. `npm run dev`
3. Open `http://localhost:8081`.

## Available scripts

- `npm run dev` – Vite development server with Fast Refresh.
- `npm run build` – Production bundle for static hosting (outputs in `dist/`), then `scripts/prerender-routes.mjs` writes each project page's own `<head>` and the sitemap (see Search and link previews).
- `npm run build:dev` – Build with the development mode configuration.
- `npm run preview` – Serve the build locally for a final sanity check.
- `npm run lint` - ESLint across the whole workspace (powered by `@eslint/js` + TypeScript).
- `npm run format` / `npm run format:check` - Prettier write/check modes using the shared repo style.
- `npm run typecheck` - TypeScript compilation with `noEmit`.
- `npm run quality` - Full gate: format check, lint, typecheck, coverage, and the Playwright suite against a production build.
- `npm run test` - Vitest suite covering shared helpers, context, and visible sections.
- `npm run test:watch` – Watch mode for the Vitest suite.
- `npm run test:coverage` – Vitest with V8 coverage and the thresholds in `vite.config.ts`.
- `npm run test:e2e` – Playwright end-to-end tests against a production preview.
- `npm run test:e2e:headed` / `npm run test:e2e:ui` – Debug Playwright in headed or UI mode.
- `npm run images:project -- <screenshot.png> <slug>` – Convert a project screenshot into the site's image set (see below).
- `npm run images:social` – Redraw the 1200 × 630 link-preview cards in `public/og-image.jpg` and `public/og/<slug>.jpg` (set `CHROMIUM_PATH` to use an installed Chromium).
- `npm run diagrams` – Render `docs/diagrams/*.mmd` to the SVGs the project pages show (set `PUPPETEER_EXECUTABLE_PATH` to use an installed Chromium).

## Project screenshots

Each project card serves AVIF and WebP at two widths through `<picture>` with a `600w, 1200w` srcset. To add or replace one, take a full-window screenshot (2880 px wide on a Retina display works well) and run:

```sh
npm run images:project -- ~/Desktop/know-ball.png know-ball
```

That writes to `src/assets/`:

| File                                                     | Size         | Use                                                     |
| -------------------------------------------------------- | ------------ | ------------------------------------------------------- |
| `project-<slug>.png`                                     | original     | Source, kept so the set can be regenerated; not bundled |
| `project-<slug>.avif`, `project-<slug>.webp`             | 1200 px wide | `1200w` srcset entry                                    |
| `project-<slug>-small.avif`, `project-<slug>-small.webp` | 600 px wide  | `600w` srcset entry                                     |

The slug is lowercase with dashes and becomes the file name, so rerunning with an existing slug replaces that project's images in place. Import the new files in `src/data/portfolioData.ts`, which both the card and the project page read. Settings live at the top of `scripts/project-images.mjs`.

## Adding a featured project

A project needs four things, all referenced from its entry in `projectEntries` in `src/data/portfolioData.ts`:

1. A screenshot set from `npm run images:project`.
2. A short silent MP4 (about 20 seconds, 1280 px wide, no audio) in `src/assets/video/`.
3. Its containers diagram: copy the Mermaid block from the project's README into `docs/diagrams/<slug>.mmd` and run `npm run diagrams`.
4. The card summary, the project page's problem, features and highlights, and its live, code and architecture links.

Then run `npm run images:social` to draw its link-preview card. The build adds its page to the sitemap.

## Search and link previews

The site is a single-page app, so without help every URL would get the home page's `<head>`, including a canonical link back to `/`. After `vite build`, `scripts/prerender-routes.mjs` copies `dist/index.html` to `dist/projects/<slug>/index.html` with that project's title, description, canonical URL and Open Graph/Twitter tags, and writes `dist/sitemap.xml` from the same project list. Project URLs end in a slash (`/projects/know-ball/`) because nginx's `try_files $uri $uri/ /index.html` serves that directory's `index.html` and redirects the slashless form to it.

The preview pictures are drawn by `npm run images:social` from each project's title, tagline and screenshot. Rerun it when one of those changes and commit the JPEGs.

## Tech stack

| Area    | Tools                                                                                    |
| ------- | ---------------------------------------------------------------------------------------- |
| App     | React 19, TypeScript 7, Vite, React Router (home and project pages)                      |
| Styling | Tailwind CSS 4 with `tailwindcss-animate`, Framer Motion, Lucide icons                   |
| UI      | A few shadcn-style primitives on Radix Slot, Sonner toasts                               |
| Contact | `@emailjs/browser`                                                                       |
| AI      | Microsoft.Extensions.AI, Claude Haiku 5.5, ONNX Runtime (bge-small), .NET 11 minimal API |
| Quality | Vitest and Testing Library, Playwright, ESLint, Prettier                                 |

## Project layout

- `src/components/` – Hero, About, Projects, Contact, Footer, and shared UI primitives (including a theme toggle).
- `src/contexts/ThemeContext.tsx` – theme persistence, system preference detection, and toggles wrapped around the app.
- `src/pages/` – `Index` for the home page, `ProjectDetail` for project pages at `/projects/:slug`, `NotFound` for everything else.
- `src/data/portfolioData.ts` – featured and earlier projects, and the experience timeline.
- `src/lib/` – utilities such as `cn()` (clsx + tailwind-merge) helpers used throughout.
- `src/assets/` – screenshots, recordings (`video/`) and rendered diagrams (`diagrams/`); `public/` is served as is.
- `docs/diagrams/` – Mermaid sources for the project page diagrams.
- `api/` – the Ask my portfolio API, indexer and tests (.NET 11); `deploy/` – its Compose file, nginx location and runbook.

## Testing & quality

- CI runs `npm run quality` on pull requests and pushes to `main` before deployment
- Coverage is enforced as part of CI to prevent regressions
- Coverage thresholds:
  - Lines >= 67%
  - Statements >= 66%
  - Functions >= 64%
  - Branches >= 64%

Tooling:

- Vitest + Testing Library for component, context, and integration tests
- Playwright for cross-viewport end-to-end smoke coverage, with `/api/ask` stubbed
- `ask.yml` runs the API tests (no key needed) and a free retrieval check on every pull request that touches the API or the docs; the paid end-to-end eval (`ask-evals.yml`) runs on demand
- ESLint for consistent TypeScript and React conventions
- Prettier for formatting

## Security

The site implements multiple layers of security:

### HTTP Security Headers (`deploy/nginx-security-headers.conf`)

The VM's nginx sends these. `public/_headers` holds the same policy in Netlify's format, which nginx ignores.

- **Content-Security-Policy (CSP)** – Restricts resource loading to trusted origins, preventing XSS and data injection attacks
- **X-Content-Type-Options: nosniff** – Prevents MIME type sniffing
- **X-Frame-Options: DENY** – Blocks clickjacking by preventing iframe embedding
- **Referrer-Policy: strict-origin-when-cross-origin** – Controls referrer information leakage
- **Permissions-Policy** – Disables access to camera, microphone, geolocation, and FLoC tracking
- **Strict-Transport-Security** – Tells browsers to use HTTPS for a year

### Contact Form Protection

- **Input sanitization** – Strips potentially dangerous HTML characters to prevent XSS
- **Length limits** – Enforces maximum lengths (name: 100, email: 254, message: 2000 chars)
- **Rate limiting** – 30-second cooldown between submissions to prevent spam
- **Environment variable isolation** – EmailJS credentials stored in env vars, not in code

### Caching Strategy

- Static assets (JS, CSS, images, fonts) cached for 1 year with content hashing
- HTML files use `must-revalidate` to ensure users always get the latest version

## Deployment

Every push to `main` runs the quality gate in GitHub Actions, then rsyncs `dist/` to the GCP VM, where nginx serves it over HTTPS, and checks that the site answers. nginx falls back to `index.html` so project page URLs load directly. See [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml).

The Ask my portfolio API ships separately: `ask.yml` builds `ghcr.io/natezimm/nathanzimmerman-ask` with the index baked in and deploys it to its own container on the VM, which nginx serves at `/api/ask`. It starts switched off; `deploy/README.md` has the setup, the kill switch and monitoring.

Each deploy also signs a provenance attestation for every file it ships, and CI keeps an SPDX SBOM of the npm packages with the run's artifacts. To check that a file on the live site came from this repository's workflow, download it and run `gh attestation verify <file> --owner natezimm`.

## License

[MIT](LICENSE)
