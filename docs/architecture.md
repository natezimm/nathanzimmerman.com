# Architecture

## Runtime topology

The portfolio is a React 19, TypeScript and Vite single-page application. Vite builds static assets into `dist/`, while runtime behavior is client-side except for EmailJS contact submission and one same-origin API, `/api/ask`, behind Ask my portfolio.

## Architecture diagram

```mermaid
flowchart LR
  Visitor["Visitor browser"] --> Site["nathanzimmerman.com<br/>static host"]
  Site --> App["React 19 + Vite SPA"]
  App --> Router["React Router<br/>Index, /projects/:slug, NotFound"]
  Router --> Sections["Home sections<br/>Hero, About, Experience, Projects, Contact"]
  Router --> ProjectPages["Project pages<br/>ProjectDetail, loaded on demand"]
  Sections --> Content["Portfolio content<br/>src/data/portfolioData.ts"]
  ProjectPages --> Content
  Content --> Media["Screenshots, recordings,<br/>diagrams in src/assets"]
  App --> Theme["ThemeContext<br/>localStorage, dark by default"]
  Sections --> AskSection["Ask section<br/>shown when /api/ask/meta says on"]
  AskSection --> AskApi["/api/ask<br/>.NET 11 container"]
  AskApi --> Index["index.json<br/>in the image"]
  AskApi --> Claude["Claude Haiku 5.5<br/>Anthropic API"]
  Sections --> Contact["Contact form"]
  Contact --> EmailJS["@emailjs/browser"]
  Sections & ProjectPages --> ProjectSites["Project demos<br/>calendar, knowball, rabbitears, resume"]
  Repo["Repo quality gate<br/>npm run quality"] --> Build["Vite build<br/>dist/"]
  Build --> Deploy["GitHub Actions<br/>rsync to GCP"]
  Indexer["Indexer in CI<br/>5 repos' docs"] --> Index

  classDef user fill:#f8fafc,stroke:#475569,color:#0f172a
  classDef site fill:#e0f2fe,stroke:#0369a1,color:#0c4a6e
  classDef client fill:#dcfce7,stroke:#15803d,color:#14532d
  classDef data fill:#fef3c7,stroke:#b45309,color:#78350f
  classDef delivery fill:#f3e8ff,stroke:#7e22ce,color:#581c87
  classDef external fill:#fee2e2,stroke:#b91c1c,color:#7f1d1d
  class Visitor user
  class Site,ProjectSites site
  class App,Router,Sections,ProjectPages,Theme,Contact,AskSection client
  class Content,Media,Index data
  class Repo,Build,Deploy,Indexer delivery
  class EmailJS,Claude external
  class AskApi site
```

## Source boundaries

`src/pages/` owns route-level composition: `Index` for the home page, `ProjectDetail` for the project page at `/projects/:slug`, and `NotFound`. `src/components/` owns visible sections and shared UI primitives. `src/contexts/` owns app-level theme state. `src/data/portfolioData.ts` holds the featured projects (card and project page content), the earlier projects and the experience timeline, and `src/lib/` holds reusable helpers and analytics utilities.

Each featured project has a screenshot set (`npm run images:project`), a short silent MP4 in `src/assets/video/` that plays on hover and on its project page, and its containers diagram. The diagram sources in `docs/diagrams/` are copies of each project's README diagram; `npm run diagrams` renders them to `src/assets/diagrams/` with Mermaid CLI.

## Quality gates

Run `npm run quality` from the repo root. The gate checks Prettier formatting, ESLint, TypeScript compilation, Vitest coverage thresholds, and the Playwright suite against the production build.

## Deployment flow

GitHub Actions runs the root quality gate for pull requests and pushes to `main`. Pushes to `main` upload the built `dist/` artifact, download it in the deploy job, sync it to GCP, and verify the production site responds. Every page is a prerendered file, so a direct visit to `/projects/<slug>/` needs no fallback, and nginx answers any other path with `404.html` and a 404 status (`deploy/nginx-site.conf`).

## Workspace connectivity

All five projects run on one GCP VM. Its nginx terminates HTTPS for every subdomain and serves the two static sites from folders, or forwards to each app's containers on a loopback port.

```mermaid
flowchart LR
  subgraph Repos["GitHub repositories"]
    PortfolioRepo["nathanzimmerman.com<br/>React portfolio"]
    BrickRepo["brick-breaker-resume<br/>Phaser game"]
    WheelhouseRepo["wheelhouse<br/>.NET + Angular calendar"]
    KnowBallRepo["know-ball<br/>.NET + Angular trivia"]
    RabbitRepo["rabbit-ears<br/>.NET + Angular TV"]
  end

  Actions["GitHub Actions<br/>tests on every PR and main"]
  Ghcr["GitHub Container Registry"]

  PortfolioRepo & BrickRepo & WheelhouseRepo & KnowBallRepo & RabbitRepo --> Actions
  Actions -->|"rsync dist/"| PortfolioSite & BrickSite
  Actions -->|"push images"| Ghcr
  Ghcr -->|"pull on deploy"| WheelhouseSite & KnowBallSite & AskSite

  subgraph Vm["GCP VM"]
    Nginx["nginx<br/>HTTPS for every subdomain"]
    PortfolioSite["nathanzimmerman.com<br/>static files"]
    AskSite["nathanzimmerman.com/api/ask<br/>Compose: ask API, 256 MB"]
    BrickSite["resume.nathanzimmerman.com<br/>static files"]
    WheelhouseSite["calendar.nathanzimmerman.com<br/>Compose: web, API, PostgreSQL<br/>demo, then family instances"]
    KnowBallSite["knowball.nathanzimmerman.com<br/>Compose: API, importer, PostgreSQL"]
    RabbitSite["rabbitears.nathanzimmerman.com<br/>demo container, released by hand"]
  end

  Visitor["Visitor"] --> Nginx
  Nginx --> PortfolioSite & AskSite & BrickSite & WheelhouseSite & KnowBallSite & RabbitSite

  classDef user fill:#f8fafc,stroke:#475569,color:#0f172a
  classDef site fill:#e0f2fe,stroke:#0369a1,color:#0c4a6e
  classDef server fill:#ffedd5,stroke:#c2410c,color:#7c2d12
  classDef repo fill:#eef2ff,stroke:#4338ca,color:#312e81
  classDef delivery fill:#f3e8ff,stroke:#7e22ce,color:#581c87
  class Visitor user
  class PortfolioRepo,BrickRepo,WheelhouseRepo,KnowBallRepo,RabbitRepo repo
  class PortfolioSite,BrickSite site
  class Nginx,WheelhouseSite,KnowBallSite,RabbitSite,AskSite server
  class Actions,Ghcr delivery
```

Nerdle, Sudoku and Blackjack were retired in October 2026: their demos and subdomains are gone from the VM, and the portfolio lists them under Earlier projects with links to their repositories.

## Ask my portfolio

The homepage's Ask section sends a question to `/api/ask`, a .NET 11 minimal API in its own container on the VM. The API embeds the question with a local ONNX model, searches `index.json` (built in CI from the READMEs, architecture notes, decision records and security notes of the five repositories, and baked into the image), refuses when nothing is close, and otherwise asks Claude Haiku 5.5 to answer from the top 6 passages. The server checks every citation and builds every link. A kill switch, a daily token budget, rate limits and prepaid credit cap the spend. [ADR 0001](adr/0001-ask-my-portfolio.md) has the decision and its alternatives, [`security.md`](security.md) the threat model, and `deploy/README.md` the runbook. The nightly `ask.yml` run rebuilds the index when a repository's docs have moved.

## Deferred follow-ups

Keep TypeScript strictness hardening separate from content changes. Future work can tighten `tsconfig` flags incrementally and raise the coverage thresholds toward 80%.
