import { readFileSync } from 'node:fs';
import path from 'node:path';
import { expect, test } from '@playwright/test';

// The policy nginx sends in production, read from the file installed on the VM.
const policy = /add_header Content-Security-Policy "([^"]+)"/.exec(
  readFileSync(
    path.resolve(import.meta.dirname, '../deploy/nginx-security-headers.conf'),
    'utf8'
  )
)![1];

test.describe('Content Security Policy', () => {
  for (const url of ['/', '/projects/wheelhouse/', '/privacy/']) {
    test(`${url} runs under the production policy with no violations`, async ({
      page,
    }) => {
      // vite preview sends no headers of its own; add the live policy to every page.
      await page.route('**/*', async (route) => {
        if (route.request().resourceType() !== 'document')
          return route.continue();
        const response = await route.fetch();
        await route.fulfill({
          response,
          headers: {
            ...response.headers(),
            'content-security-policy': policy,
          },
        });
      });
      await page.addInitScript(() => {
        const seen: string[] = [];
        (window as unknown as { cspViolations: string[] }).cspViolations = seen;
        document.addEventListener('securitypolicyviolation', (event) =>
          seen.push(`${event.violatedDirective} ${event.blockedURI}`)
        );
      });

      await page.goto(url, { waitUntil: 'networkidle' });
      await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
      // The theme script ran: it is the only inline script, allowed by its hash.
      await expect(page.locator('html')).toHaveClass(/dark|light/);

      const violations = await page.evaluate(
        () => (window as unknown as { cspViolations: string[] }).cspViolations
      );
      expect(violations).toEqual([]);
    });
  }
});
