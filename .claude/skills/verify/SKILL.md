---
name: verify
description: 'Check a change to the portfolio site by running the production build in a browser and trying to break it. Use before shipping any change to what the site does or how it looks, but not for docs or tests alone.'
user-invocable: true
---

Run everything from the repository root, on the Node version in `.nvmrc`.

1. Build: `npm run build`
2. Start it in the background: `npm run preview -- --host 127.0.0.1 --port 4174 --strictPort`. It is up when `curl -fs http://127.0.0.1:4174/` answers.
3. Open the pages your change touches in a real browser, at 1280 × 900 and at phone size, and try to break the change:
   - both themes, and a reload in light
   - reduced motion: the hero game starts paused and nothing fades or loops
   - the keyboard alone: skip link, menu, theme toggle, the game's pause button
   - 320 px wide: nothing scrolls sideways
   - a direct visit to `/projects/wheelhouse/`, a reload there, Back to the homepage, and `/no-such-page`
   - the contact form empty, with a bad email and with very long text. Never send a real message: block `api.emailjs.com`
   - Ask, if you touched it: hidden while `/api/ask/meta` fails, and shown when you stub it as `e2e/ask.spec.ts` does
   - the console: no errors, above all no hydration errors. A failed `/api/ask/meta` is expected, as preview has no API
4. Look at the screenshots yourself, then stop the server you started.
5. Say what you ran and what it showed. If it didn't build or start, give the error.

A change under `api/` is not covered here: run its tests and index check from `AGENTS.md`.
