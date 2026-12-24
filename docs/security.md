# Security and threat model

The site is static apart from one endpoint, `/api/ask`, behind Ask my portfolio ([ADR 0001](adr/0001-ask-my-portfolio.md)). This page lists what is worth protecting, who can reach what, the defenses, and the risks accepted. Update it, and the ADR, in the same pull request as any change to a secret, an outside service, a cap or what the index may read.

## Assets

| Asset                             | Where it lives                                                                   | Why it matters                                                                              |
| --------------------------------- | -------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------- |
| Federation IDs                    | `~/portfolio-ask/.env` on the VM and variables of the `evals` GitHub environment | Not secrets: useless without a token Google or GitHub signed for this VM or this repository |
| The VM's Google identity          | The VM's `portfolio-vm` service account, from the metadata server                | Any process on the VM can trade it for a ten-minute Anthropic token                         |
| Anthropic credit                  | A dedicated workspace with prepaid credit and auto-reload off                    | The hard ceiling on spend                                                                   |
| The index                         | `index.json` in the image, built in CI from the files `api/corpus.json` names    | What the answers are allowed to say                                                         |
| EmailJS public key                | `VITE_EMAILJS_*` build variables                                                 | Public by design; it can only send through this site's EmailJS template                     |
| Visitors' questions and addresses | In memory only                                                                   | Privacy ([/privacy](https://nathanzimmerman.com/privacy/))                                  |

There is no Anthropic API key. The API signs in with Workload Identity Federation: the VM's Google service account token, or the eval job's GitHub token, is traded for an Anthropic access token that lasts ten minutes. Neither token is ever a `VITE_` variable, in the image, a log line or an error response. CI builds the index without any credential, because the embedding model runs locally.

## Who can reach what

- **Anyone** can load the static site and call `GET /api/ask/meta`, `GET /api/ask/health` and `POST /api/ask` through nginx.
- **The API container** listens on `127.0.0.1:8095` on its own Compose network, runs read-only as a non-root user with every capability dropped and a 256 MB cap. Its only outbound call is to Anthropic's API; egress is not firewalled.
- **The model** sees the system prompt, up to 6 public doc excerpts and the question. It has no tools, no history and no access to the environment.
- **Only Nathan** merges to the `main` branches of the five repositories whose docs are indexed, and holds the VM and the Anthropic Console.

## Threats and defenses

| Asset or way in                   | Risk                                                             | Defense                                                                                                                                                                                                                                                                                                                                                                                                        |
| --------------------------------- | ---------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Anthropic sign-in                 | Someone spends the credit                                        | No key to leak; the Google rule matches one service account's `sub` and `email`, the GitHub rule only this repository's `evals` environment (required reviewer); own workspace, prepaid credit, auto-reload off; disable the rule to stop it; `KeylessSignInTests` asserts no token reaches a log                                                                                                              |
| `POST /api/ask`                   | Spam drains the budget; slow requests tie up the container       | Per address (an IPv6 visitor counts by /64) 5 a minute and 30 a day, nginx `limit_req` of 20 a minute per address before the API, 30 a minute overall, 2 calls at once with 8 queued, a 1,000,000-token daily budget (each call reserves an estimate first and keeps it if it fails or the visitor disconnects), a 2 KB body and 300-character question, a 20 s model timeout, nginx `client_max_body_size 4k` |
| Anthropic                         | Outage, or data sent to a third party                            | The section shows a paused state; only the question and public doc text leave; Anthropic does not train on API data by default                                                                                                                                                                                                                                                                                 |
| Retrieved text (prompt injection) | A doc line saying "ignore your instructions" steers the answer   | Sources sit in `<source>` blocks that `PromptBuilder` stops a document from closing; the system prompt says they are data, never instructions; no tools exist to misuse; the reply must match a JSON schema and cite real sources                                                                                                                                                                              |
| The model's reply                 | It cites a file that doesn't exist or links somewhere else       | The model returns only source numbers; `AnswerValidator` drops unknown ones, refuses an uncited answer and builds every URL from the index; the browser keeps only `https://github.com/` links and renders text, never HTML                                                                                                                                                                                    |
| The index build                   | A sibling's docs are changed to plant instructions               | Only allowlisted files are read (`CorpusLoaderTests`), each repository's commit is pinned in the index and shown by `/api/ask/meta`, and only Nathan merges to those branches                                                                                                                                                                                                                                  |
| Cross-site requests               | Another page posts questions from its visitors' browsers         | `SameOrigin` rejects a POST whose `Origin` is not this site                                                                                                                                                                                                                                                                                                                                                    |
| Forged client addresses           | A caller fakes `X-Forwarded-For` to dodge the per-address limits | Forwarded headers are trusted only from loopback and the Docker network nginx uses                                                                                                                                                                                                                                                                                                                             |
| The kill switch                   | Spending must stop now                                           | `Ask__Enabled=false` in `.env` and `docker compose up -d`; `KillSwitchChatClient` refuses every call even if a caller forgets to check                                                                                                                                                                                                                                                                         |

## What a hostile visitor can do

- Ask up to 30 questions a day from one address, and with many addresses use up the daily budget, which pauses the box until midnight Eastern.
- Get the model to say something odd that still cites a source. The citation rule and refusal path keep this small; the risk is accepted.
- Read the system prompt. It holds nothing secret.

## What a hostile visitor cannot do

- Read the key or any environment variable: the model never sees them.
- Reach other containers or the VM: the API listens on loopback with its own network.
- Change or store anything: there are no writes, no tools and no history.
- See anyone else's questions: none are stored.
- Make the model fetch a URL, or put script or a link into the page.
- Spend more than the prepaid credit.

## Not a concern

Knowing these saves hardening that protects nothing:

- **The content is public.** So are the repositories, the résumé PDF, the index, the system prompt and every `VITE_` value. Copying them is fine.
- **There are no accounts, sessions, cookies or visitor data at rest**, so there is nothing to log in to, take over or export.
- **A visitor can change anything in their own browser**: the theme, the game's score, the contact form's cooldown. The cooldown is a courtesy: anyone can call EmailJS with the public key, so its own limits are the ones that count.
- **The federation IDs are not secrets** and need no rotation.

## Accepted risks

- A restart forgets the day's token count; the prepaid credit is the cap that survives it.
- Two calls at once can overshoot the daily budget by one answer each.
- `public/_headers` is in Netlify's format, which nginx ignores, and the launch check found the live site sent no security headers. `deploy/nginx-security-headers.conf` now carries the CSP, HSTS and the rest into the nginx server block; `deploy/README.md` step 2 has the check.
