import { test, expect } from '@playwright/test';

const stories = [
  { name: 'offline-draft-banner-offline', storyId: 'common-offlinedraftbanner--offlinemode' },
  { name: 'offline-draft-banner-pending', storyId: 'common-offlinedraftbanner--pendingdraftsreadytosync' },
  { name: 'business-metrics-card-improved', storyId: 'common-businessmetricscard--improvedperformance' },
  { name: 'loading-overlay-loading', storyId: 'common-loadingoverlay--loading' },
  { name: 'sticky-action-footer', storyId: 'common-stickyactionfooter--default' },
];

test.describe('Blazing Story Visual Regression Testing (VRT)', () => {
  test('Storybook shell loads with component catalog', async ({ page }) => {
    await page.goto('/', { waitUntil: 'networkidle' });
    await expect(page.locator('#app')).toBeVisible({ timeout: 30_000 });
    await page.waitForTimeout(1500);
    await expect(page).toHaveScreenshot('storybook-shell.png', { fullPage: false });
  });

  for (const story of stories) {
    test(`Visual snapshot: ${story.name}`, async ({ page }) => {
      await page.goto(`/iframe.html?id=${story.storyId}&viewMode=story`, { waitUntil: 'networkidle' });
      await page.waitForSelector('#app', { state: 'visible', timeout: 30_000 });
      await page.waitForTimeout(1200);
      await expect(page).toHaveScreenshot(`${story.name}.png`, { fullPage: false });
    });
  }
});
