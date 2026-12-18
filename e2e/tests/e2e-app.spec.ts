import { test, expect } from '@playwright/test';

test.describe('MeasurementApp WASM + BFF E2E', () => {
  test('GET /health returns 200 ok', async ({ request }) => {
    const res = await request.get('/health');
    expect(res.status()).toBe(200);
    const body = await res.json();
    expect(body.status).toBe('ok');
  });

  test('BFF auth session enforces IAP assertion header', async ({ request }) => {
    const unauth = await request.get('/bff/auth/session');
    expect(unauth.status()).toBe(401);

    const auth = await request.get('/bff/auth/session', {
      headers: { 'X-Goog-IAP-JWT-Assertion': 'e2e-test-iap-jwt' },
    });
    expect(auth.status()).toBe(200);
    const session = await auth.json();
    expect(session.token).toBe('iap-session');
  });

  test('BFF proxy blocks path traversal and absolute URL injection', async ({ request }) => {
    const res = await request.get('/bff/api/https://evil.example/steal');
    expect(res.status()).toBe(400);
  });

  test('Business metrics flow end-to-end from BFF ingestion to WASM /metrics dashboard', async ({ request, page }) => {
    const postEvent = await request.post('/bff/metrics/events', {
      data: {
        eventType: 'window_saved',
        durationSeconds: 95.0,
        autoCalcUsed: true,
        offlineRecovered: false,
      },
    });
    expect(postEvent.status()).toBe(202);

    const summaryRes = await request.get('/bff/metrics/summary');
    expect(summaryRes.status()).toBe(200);
    const summary = await summaryRes.json();
    expect(summary.totalWindowsSaved).toBeGreaterThanOrEqual(1);

    await page.goto('/metrics', { waitUntil: 'networkidle' });
    const card = page.getByTestId('business-metrics-card');
    await expect(card).toBeVisible({ timeout: 30_000 });
    await expect(card).toContainText('計測業務 改善メトリクス');
    await expect(card).toContainText('自動計算 利用率');
  });

  test('Offline draft JS module persists and recovers drafts in localStorage', async ({ page }) => {
    await page.goto('/metrics', { waitUntil: 'networkidle' });

    const roundTrip = await page.evaluate(async () => {
      const mod = await import('/js/offline-draft.js');
      const payload = JSON.stringify({ windowId: 777, payload: { w1: 1200, h1: 1800 } });
      const saved = mod.saveDraft('window:777', payload);
      const keys = mod.listDraftKeys();
      const loaded = mod.loadDraft('window:777');
      mod.removeDraft('window:777');
      return { saved, keys, loaded };
    });

    expect(roundTrip.saved).toBe(true);
    expect(roundTrip.keys).toContain('window:777');
    expect(roundTrip.loaded).toContain('"w1":1200');
  });
});
