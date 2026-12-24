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

  const loaded: Promise<{ url: string; type: string; kb: number }>[] = [];
  page.on('requestfinished', (request) => {
    // The favicon: which file is fetched, and when, is the browser's choice, not the page's.
    if (request.resourceType() === 'other') return;
    loaded.push(
      request.sizes().then(({ responseBodySize }) => ({
        url: request.url(),
        type: request.resourceType(),
        kb: responseBodySize / 1000,
      }))
    );
  });

  await page.goto('/', { waitUntil: 'networkidle' });

  // Which lazy images below the screen load at once is the browser's choice too: Chromium's headless
  // shell fetches two that full Chromium leaves for later. Only what always loads is counted.
  const lazy = await page
    .locator('img[loading="lazy"]')
    .evaluateAll((images) =>
      images.map((image) => (image as HTMLImageElement).currentSrc)
    );
  const counted = (await Promise.all(loaded)).filter(
    ({ url }) => !lazy.includes(url)
  );
  const sum = (files: typeof counted) =>
    files.reduce((total, file) => total + file.kb, 0);
  const script = sum(counted.filter(({ type }) => type === 'script'));

  expect(script, 'the scripts were measured').toBeGreaterThan(50);
  expect.soft(script, 'script KB').toBeLessThan(BUDGET_KB.script);
  expect.soft(sum(counted), 'total KB').toBeLessThan(BUDGET_KB.total);
});
