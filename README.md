# Nathan Zimmerman, portfolio

My portfolio at [nathanzimmerman.com](https://nathanzimmerman.com): a React and TypeScript single-page site with my projects, their live demos, screen recordings and a page of details for each.

[![CI](https://github.com/natezimm/nathanzimmerman.com/actions/workflows/deploy.yml/badge.svg)](https://github.com/natezimm/nathanzimmerman.com/actions/workflows/deploy.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Live site](https://img.shields.io/badge/site-nathanzimmerman.com-0369a1)](https://nathanzimmerman.com)

## What's on it

- **A playable hero**: the portrait card is a small Brick Breaker game that pauses off screen and under reduced motion.
- **Featured projects**: [Wheelhouse](https://calendar.nathanzimmerman.com), [Know Ball](https://knowball.nathanzimmerman.com), [Rabbit Ears](https://rabbitears.nathanzimmerman.com) and [Brick Breaker Resume](https://resume.nathanzimmerman.com). Each card plays a short recording on hover and links to its demo, its code and a project page at `/projects/<slug>` with the problem, engineering highlights and architecture diagram.
- **Earlier projects**: Nerdle, Sudoku and Blackjack, whose demos are retired, with links to their code.
- **Ask my portfolio**: a question box that answers from the READMEs, architecture notes and decision records of my repositories, with a link to every source. It refuses rather than guesses, and its spend is capped. See [`docs/adr/0001-ask-my-portfolio.md`](docs/adr/0001-ask-my-portfolio.md).
- **Experience** as a git graph, a contact form through EmailJS, and light and dark themes.

See [`docs/architecture.md`](docs/architecture.md) for runtime boundaries, quality gates, deployment and how the five project repositories are hosted, [`docs/product.md`](docs/product.md) and [`docs/design.md`](docs/design.md) for the principles behind the site, [`docs/security.md`](docs/security.md) for the threat model and [`docs/adr/`](docs/adr/README.md) for decision records.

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

- `npm run dev`: Vite development server with Fast Refresh.
- `npm run build`: Production bundle for static hosting in `dist/`, then `scripts/prerender-routes.mjs` writes each project page's own `<head>` and the sitemap (see Search and link previews).
- `npm run build:dev`: Build with the development mode configuration.
- `npm run preview`: Serve the production build locally.
- `npm run lint`: ESLint with `@eslint/js` and the TypeScript rules across the repository.
- `npm run format` and `npm run format:check`: Prettier, writing or checking.
- `npm run typecheck`: TypeScript compilation with `noEmit`.
- `npm run quality`: Full gate: format check, lint, typecheck, coverage, and the Playwright suite against a production build.
- `npm run test`: Vitest suite for the helpers, the theme context and the page sections.
- `npm run test:watch`: Watch mode for the Vitest suite.
- `npm run test:coverage`: Vitest with V8 coverage and the thresholds in `vite.config.ts`.
- `npm run test:e2e`: Playwright end-to-end tests against a production preview.
- `npm run test:e2e:headed` and `npm run test:e2e:ui`: Debug Playwright in headed or UI mode.
- `npm run images:project -- <screenshot.png> <slug>`: Convert a project screenshot into the site's image set (see below).
- `npm run images:social`: Redraw the 1200 × 630 link-preview cards in `public/og-image.jpg` and `public/og/<slug>.jpg` (set `CHROMIUM_PATH` to use an installed Chromium).
- `npm run diagrams`: Render `docs/diagrams/*.mmd` to the SVGs the project pages show (set `PUPPETEER_EXECUTABLE_PATH` to use an installed Chromium).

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

The site is a single-page app, so without help every URL would get the home page's `<head>`, including a canonical link back to `/`. After `vite build`, `scripts/prerender-routes.mjs` copies `dist/index.html` to `dist/projects/<slug>/index.html` with that project's title, description, canonical URL and Open Graph/Twitter tags, and writes `dist/sitemap.xml` from the same project list. Project URLs end in a slash (`/projects/know-ball/`) because nginx's `try_files $uri $uri/ =404` serves that directory's `index.html` and redirects the slashless form to it.

The preview pictures are drawn by `npm run images:social` from each project's title, tagline and screenshot. Rerun it when one of those changes and commit the JPEGs.

## Tech stack

| Area    | Tools                                                                                    |
| ------- | ---------------------------------------------------------------------------------------- |
| App     | React 19, TypeScript 7, Vite, React Router (home and project pages)                      |
| Styling | Tailwind CSS 4, Framer Motion, Lucide icons                                              |
| UI      | A few shadcn-style primitives on Radix Slot, Sonner toasts                               |
| Contact | `@emailjs/browser`                                                                       |
| AI      | Microsoft.Extensions.AI, Claude Haiku 5.5, ONNX Runtime (bge-small), .NET 11 minimal API |
| Quality | Vitest and Testing Library, Playwright, ESLint, Prettier                                 |

## Project layout

- `src/components/`: Hero, About, Experience, Projects, Contact, Footer, the theme toggle and shared UI components.
- `src/contexts/ThemeContext.tsx`: saves the light or dark theme and provides the toggle to the app.
- `src/pages/`: `Index` for the home page, `ProjectDetail` for project pages at `/projects/:slug`, `NotFound` for everything else.
- `src/data/portfolioData.ts`: featured and earlier projects, and the experience timeline.
- `src/lib/`: shared helpers, such as `cn()`, which combines clsx and tailwind-merge.
- `src/assets/`: screenshots, recordings (`video/`) and rendered diagrams (`diagrams/`); `public/` is served as is.
- `docs/diagrams/`: Mermaid sources for the project page diagrams.
- `api/`: the Ask my portfolio API, indexer and tests, in .NET 11.
- `deploy/`: the API's Compose file, nginx location and runbook.

## Testing and quality

- CI runs `npm run quality` on pull requests and on pushes to `main` before deployment.
- CI fails when coverage drops below these thresholds:
  - Lines >= 67%
  - Statements >= 66%
  - Functions >= 64%
  - Branches >= 64%

Tooling:

- Vitest and Testing Library for component, context and integration tests.
- Playwright for end-to-end smoke tests on desktop and mobile viewports, with `/api/ask` stubbed.
- `ask.yml` runs the API tests, which need no key, and a free retrieval check on every pull request that touches the API or the docs. The paid end-to-end eval, `ask-evals.yml`, runs on demand.
- ESLint for TypeScript and React rules.
- Prettier for formatting.

## Security

### HTTP security headers (`deploy/nginx-security-headers.conf`)

The VM's nginx sends these. `public/_headers` holds the same policy in Netlify's format, which nginx ignores.

- **Content-Security-Policy (CSP)**: Limits scripts, styles and connections to listed origins, which blocks injected scripts.
- **X-Content-Type-Options: nosniff**: Stops browsers from guessing a file's MIME type.
- **X-Frame-Options: DENY**: Stops other sites from framing the page, which blocks clickjacking.
- **Referrer-Policy: strict-origin-when-cross-origin**: Sends only the origin, not the full URL, to other sites.
- **Permissions-Policy**: Turns off the camera, microphone, geolocation and FLoC tracking.
- **Strict-Transport-Security**: Tells browsers to use HTTPS for a year.

### Contact form protection

- **Input sanitization**: Strips `<` and `>` from every field.
- **Length limits**: Name up to 100 characters, email up to 254 and message up to 2,000.
- **Rate limiting**: A 30-second cooldown between submissions.
- **Configuration**: The EmailJS IDs come from `VITE_EMAILJS_*` environment variables, not code. They are public in the browser bundle, so they hold no secret.

### Caching

- Hashed static assets, such as JavaScript, CSS, images and fonts, are cached for a year.
- HTML files use `must-revalidate`, so browsers check for a new version on every visit.

## Deployment

Every push to `main` runs the quality gate in GitHub Actions, then rsyncs `dist/` to the GCP VM, where nginx serves it over HTTPS, and checks that the site answers. Every page is a prerendered file, so project page URLs load directly, and any other path gets `404.html` with a 404 status. See [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml).

The Ask my portfolio API ships separately: `ask.yml` builds `ghcr.io/natezimm/nathanzimmerman-ask` with the index baked in and deploys it to its own container on the VM, which nginx serves at `/api/ask`. It starts switched off; `deploy/README.md` has the setup, the kill switch and monitoring.

Each deploy also signs a provenance attestation for every file it ships, and CI keeps an SPDX SBOM of the npm packages with the run's artifacts. To check that a file on the live site came from this repository's workflow, download it and run `gh attestation verify <file> --owner natezimm`.

## License

[MIT](LICENSE)
