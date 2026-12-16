import { defineConfig, devices } from '@playwright/test';

const appBaseUrl = process.env.E2E_BASE_URL ?? 'http://127.0.0.1:5095';
const storybookBaseUrl = process.env.STORYBOOK_URL ?? 'http://127.0.0.1:5096';

export default defineConfig({
  testDir: './tests',
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  workers: 1,
  timeout: 45_000,
  reporter: [
    ['list'],
    ['html', { outputFolder: 'playwright-report', open: 'never' }],
  ],
  expect: {
    toHaveScreenshot: {
      maxDiffPixelRatio: 0.02,
      animations: 'disabled',
    },
  },
  use: {
    viewport: { width: 1280, height: 800 },
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [
    {
      name: 'e2e',
      testMatch: /e2e-.*\.spec\.ts/,
      use: {
        ...devices['Desktop Chrome'],
        baseURL: appBaseUrl,
      },
    },
    {
      name: 'vrt',
      testMatch: /vrt-.*\.spec\.ts/,
      use: {
        ...devices['Desktop Chrome'],
        baseURL: storybookBaseUrl,
      },
    },
  ],
});
