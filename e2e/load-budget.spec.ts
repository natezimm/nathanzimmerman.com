import { expect, test } from '@playwright/test';

// What a first visit to the homepage may download, compressed, before the visitor does anything.
// Raise a number only on purpose, and say why in the pull request.
const BUDGET_KB = { script: 170, total: 340 };

test('the first load of the homepage stays inside its budget', async ({
  page,
}) => {
  // Ask is off here, as it loads its own chunk only when the API says it is on.
  await page.route('**/api/ask/meta', (route) =>
    route.fulfill({ status: 404, body: '' })
  );

  const kb = { script: 0, total: 0 };
  const sizes: Promise<void>[] = [];
  page.on('requestfinished', (request) => {
    // The favicon: which file is fetched, and when, is the browser's choice, not the page's.
    if (request.resourceType() === 'other') return;
    sizes.push(
      request.sizes().then(({ responseBodySize }) => {
        kb.total += responseBodySize / 1000;
        if (request.resourceType() === 'script')
          kb.script += responseBodySize / 1000;
      })
    );
  });

  await page.goto('/', { waitUntil: 'networkidle' });
  await Promise.all(sizes);

  expect(kb.script, 'the scripts were measured').toBeGreaterThan(50);
  expect.soft(kb.script, 'script KB').toBeLessThan(BUDGET_KB.script);
  expect.soft(kb.total, 'total KB').toBeLessThan(BUDGET_KB.total);
});
