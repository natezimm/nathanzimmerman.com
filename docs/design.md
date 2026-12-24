# Design principles

How the site looks and behaves, and where each decision lives in the code. [`product.md`](product.md) says who it is for.

## The look

A dark, glassy page with a faint grid, soft sky, cyan and purple glows, and one developer joke per section: the hero's bricks are the stack, the career is a git graph, captions read like shell commands. Dark is the default and light is a full equal, not an afterthought.

## Principles

1. **One of each thing.** One card surface (`Card`, `.glass-card`), one button (`ui/button.tsx`), one reveal (`ScrollReveal`), one section caption (`SectionCaption`). Reuse them before adding a variant.
2. **Name a color by its job.** Use the semantic tokens below, which are set for both themes, rather than a pair of raw `slate-*` or `sky-*` classes.
3. **Motion is decoration.** Entrances run once, stay short and never hide content from someone who asked for less. Under reduced motion, content is in place, loops stop and the game starts paused.
4. **Nothing moves that the visitor can't stop.** The game has a pause button and stops off screen. Recordings are muted, and play on hover only for a mouse.
5. **Every pointer and the keyboard.** Controls are about 44 px to touch, focus is visible, links and icons have names, and a skip link comes first. Hover only adds; it never holds the only way to something.
6. **Text comes first.** The homepage is prerendered and the largest text on a phone paints without an entrance animation. Text is 12 px or larger.
7. **Phones are not a smaller desktop.** Check 320 px: one column, no sideways scrolling, and the résumé links below the game.

## Where it lives

| What                                          | Where                                                                                                        |
| --------------------------------------------- | ------------------------------------------------------------------------------------------------------------ |
| Color, shadow and radius tokens, both themes  | `src/index.css` (`:root` and `.light`), named in `tailwind.config.ts`                                        |
| Tokens to reach for                           | `border-edge`, `border-edge-strong`, `bg-surface`, `text-brand`, `text-success`, `text-muted-foreground`     |
| Fonts                                         | Outfit for headings (`font-heading`), Inter for text, self-hosted, Latin files preloaded by `vite.config.ts` |
| CSS animations and their reduced-motion rules | `src/index.css`                                                                                              |
| Scripted animation                            | Framer Motion's `m` components, with only the features `src/App.tsx` loads                                   |
| Reduced motion in a component                 | `usePrefersReducedMotion` in `src/lib/`                                                                      |
| Diagram colors                                | The `classDef` palette in `docs/architecture.md`, shared with the other repositories                         |

## Checking a change

The `verify` skill (`.claude/skills/verify/SKILL.md`) lists what to try in both themes and at both sizes. The rules a machine can hold are in `e2e/`.
