# Product principles

What this site is for, and what settles an argument about it. [`design.md`](design.md) covers how it looks and [`security.md`](security.md) what it protects.

## Who it is for

Mostly recruiters and engineers deciding whether to talk to Nathan. Assume they have a minute, and may be on a phone.

## What it promises

- **The work is real and can be tried.** Each featured project links to a live demo, its code and a page on how it was built.
- **What it says is true.** Job history, project claims and numbers match the résumé, the repositories and what is running today.
- **It asks for nothing.** No accounts, cookies or analytics. [`/privacy`](https://nathanzimmerman.com/privacy/) says what leaves the browser and must stay true.

## Principles

1. **Show, then tell.** A demo, recording or diagram comes before a paragraph about it. The hero is a game you can play.
2. **Few projects, kept alive.** Featured projects are the ones with a running demo. A retired one moves to Earlier projects with a link to its code, and loses its demo link.
3. **Say it once.** Project and experience content lives in `src/data/portfolioData.ts`. Cards, project pages, link previews and Ask all read it.
4. **The page works without the extras.** The homepage is readable before any script runs. Ask, recordings and the game can each be missing without breaking it.
5. **Refuse rather than guess.** Ask answers from the repositories' docs with a source, or says it can't ([ADR 0001](adr/0001-ask-my-portfolio.md)).
6. **Fast on a phone is a feature.** `e2e/load-budget.spec.ts` caps what the first visit downloads.
7. **Plain words.** Short sentences that say what was built. No buzzwords, and "project page" or "Details", never "case study".

## What it will not do

- Track visitors, or add a third-party script to measure them.
- Grow a blog, a CMS or a login.
- Let Ask chat about anything outside the docs, remember a visitor, or spend past its caps.
- Host the projects themselves. Each lives in its own repository and deploys on its own.
