# Deploying Ask my portfolio

The static site deploys as before: `deploy.yml` copies `dist/` to `/var/www/nathanzimmerman.com`. The
Ask my portfolio API is one extra container on the same VM, following Know Ball's
[ADR 0006](https://github.com/natezimm/know-ball/blob/main/docs/adr/0006-one-image-pulled-by-the-vm.md):
`.github/workflows/ask.yml` builds the index and an image in CI, pushes it to GHCR as
`ghcr.io/natezimm/nathanzimmerman-ask`, and the VM pulls it. The host's nginx forwards
`https://nathanzimmerman.com/api/ask` to the container on `127.0.0.1:8095`, so the API is same-origin
and needs no CORS.

| File                                 | On the VM                                   | What it is                                                                                                     |
| ------------------------------------ | ------------------------------------------- | -------------------------------------------------------------------------------------------------------------- |
| `deploy/compose.yaml`                | `~/portfolio-ask/compose.yaml`              | The container, with a 256 MB memory cap, read-only filesystem and no privileges. CI copies it on every deploy. |
| (none)                               | `~/portfolio-ask/.env`                      | The federation IDs and the kill switch. Created by the first deploy, edited by hand, never committed.          |
| `deploy/nginx-ask.conf`              | inside the nathanzimmerman.com server block | The `location` that forwards `/api/ask`. Installed once by hand.                                               |
| `deploy/nginx-security-headers.conf` | inside the nathanzimmerman.com server block | The site's security headers (CSP, HSTS and the rest). nginx ignores `public/_headers`. Installed once by hand. |

## What runs when

- **Every push to `main`** that touches the API, its docs or the project data rebuilds the index,
  pushes a new image and deploys it.
- **Every night at 09:17 UTC** the workflow compares the commits the live index was built from
  (`/api/ask/meta`) with the head of each repository, and rebuilds and redeploys only if one moved.
  So a change to a sibling's docs reaches the site within a day, with no PR and no manual step. If
  the run fails, GitHub emails you like any failed workflow, and the old index keeps serving.
- **Run workflow** on the Actions tab does a full rebuild and deploy at any time.

The deploy uses the same `GCP_HOST`, `GCP_USER`, `GCP_SSH_KEY` and `GCP_KNOWN_HOSTS` secrets as the
site's deploy. It logs in to GHCR with the job's own short-lived token, kept in
`~/.docker-portfolio-ask` so it never collides with another app's deploy.

## One-time setup

1. **Merge to `main`.** The first deploy creates `~/portfolio-ask/.env` with `ASK_ENABLED=false` and
   an empty key, starts the container and checks `http://127.0.0.1:8095/api/ask/health` on the VM.
   Nothing calls Anthropic while the switch is off.
2. **Install the nginx location.** Paste `deploy/nginx-ask.conf` into the HTTPS `server` block for
   `nathanzimmerman.com` (in `/etc/nginx/sites-available/`), above `location /`, then:

   ```sh
   sudo nginx -t && sudo systemctl reload nginx
   curl -f https://nathanzimmerman.com/api/ask/health
   ```

   Until this is done the deploy passes with a warning that the public endpoint does not answer.

   In the same server block, paste `deploy/nginx-security-headers.conf` at the top level (outside any
   `location`). If a `location` there has an `add_header` of its own, paste the lines into it too,
   because nginx drops the server's headers for that location. Reload, then check:

   ```sh
   sudo nginx -t && sudo systemctl reload nginx
   curl -sI https://nathanzimmerman.com/ | grep -iE '^(content-security|strict-transport|x-frame|x-content|referrer|permissions)'
   ```

   Six headers should come back. Before this the site sent none of them.

3. **Sign in without a key, when launching.** There is no Anthropic API key anywhere. The VM's
   Google service account proves who the API is, and the eval job's GitHub token proves who it is;
   Anthropic trades each for an access token that lasts ten minutes ([Workload Identity
   Federation](https://platform.claude.com/docs/en/manage-claude/workload-identity-federation)).
   A leaked `.env` holds only IDs, which nobody can use without a token Google or GitHub signed.

   **a. Anthropic workspace.** In the Claude Console, create a workspace for this, load $10 of prepaid
   credit and turn auto-reload off. The credit stays the hard ceiling on spend whatever goes wrong.

   **b. A Google service account for the VM.** It needs no IAM roles: its only job is to be a name
   Google will vouch for. Attaching it means stopping the VM for about a minute, so every app on it
   blinks. First check what is attached now, in case something on the VM relies on it:

   ```sh
   gcloud compute instances describe <vm> --zone <zone> --format='value(serviceAccounts)'
   gcloud iam service-accounts create portfolio-ask --display-name "Ask my portfolio (no roles)"
   gcloud compute instances stop <vm> --zone <zone>
   gcloud compute instances set-service-account <vm> --zone <zone> \
     --service-account portfolio-ask@<project>.iam.gserviceaccount.com --scopes cloud-platform
   gcloud compute instances start <vm> --zone <zone>
   gcloud iam service-accounts describe portfolio-ask@<project>.iam.gserviceaccount.com \
     --format='value(uniqueId)'      # the sub claim for the rule below
   ```

   **c. Federation for the VM.** Console → Settings → Workload identity → **Connect workload** →
   **Google Cloud**. Issuer `https://accounts.google.com` (discovery). Rule: audience
   `https://api.anthropic.com`, claims `sub` = the unique ID above and `email` =
   `portfolio-ask@<project>.iam.gserviceaccount.com`, the workspace from step a, scope
   `workspace:developer`, token lifetime 600 seconds.

   **d. Federation for the eval.** **Connect workload** → **GitHub Actions**. Issuer
   `https://token.actions.githubusercontent.com` (discovery). Rule: subject prefix
   `repo:natezimm/nathanzimmerman.com:environment:evals`, audience `https://api.anthropic.com`, claim
   `repository_owner` = `natezimm`, the same workspace, scope `workspace:developer`, 600 seconds. Then
   in GitHub → Settings → Environments → `evals`: add yourself as a required reviewer, and add the
   variables (not secrets) `ANTHROPIC_FEDERATION_RULE_ID` (this rule's `fdrl_…`),
   `ANTHROPIC_ORGANIZATION_ID`, `ANTHROPIC_SERVICE_ACCOUNT_ID` and `ANTHROPIC_WORKSPACE_ID`.

   **e. The VM's settings.** Fill in the IDs from step c, then check the sign-in before switching on:

   ```sh
   cd ~/portfolio-ask
   chmod 600 .env
   nano .env            # the four ANTHROPIC_* IDs from step c; keep ASK_ENABLED=false for now
   docker compose up -d
   curl -s -H 'Metadata-Flavor: Google' \
     http://169.254.169.254/computeMetadata/v1/instance/service-accounts/default/email
   ```

   The last line should print `portfolio-ask@<project>.iam.gserviceaccount.com`. To launch, set
   `ASK_ENABLED=true`, run `docker compose up -d` again and ask one question on the site. If it says
   Ask is unavailable, `docker compose logs --tail 20 ask` shows the error, and the Console's Workload
   identity → History tab says which check failed.

   Any container on this VM can ask the metadata server for the same identity, so the rule trusts
   the VM as a whole; the prepaid credit and the API's own budget bound what that could cost.

## Pausing it

Set `ASK_ENABLED=false` in `~/portfolio-ask/.env` and run `docker compose up -d` (a few seconds).
Every model call is refused, `/api/ask/meta` reports `enabled: false`, and the section shows that
Ask is paused. `docker compose stop` has the same visible effect. To cut spending off entirely,
disable the federation rule in the Claude Console: no new token is issued, and the last one runs out
within ten minutes.

## Checking on it

```sh
cd ~/portfolio-ask
docker compose ps
docker compose logs --tail 50 ask     # one line per question: outcome, score, tokens, time; never the question
docker stats --no-stream portfolio-ask-ask-1
```

## Memory

Measured locally with this image under the same 256 MB cap, read-only filesystem and dropped
capabilities, with Anthropic replaced by a local stub: 98 MB right after start, 121 MB after 51
questions. The siblings' containers on the VM add up to about 600 MB, so this takes the VM to about
720 MB of 2 GB. If the container ever hits the cap, Docker restarts only it, and the section shows
the paused state meanwhile.
