import {
  After,
  AfterAll,
  Before,
  BeforeAll,
  setDefaultTimeout,
  setWorldConstructor,
  World,
} from '@cucumber/cucumber';
import { Browser, BrowserContext, BrowserContextOptions, chromium, Page } from 'playwright';

setDefaultTimeout(30_000);

export const BASE_URL = process.env['E2E_BASE_URL'] ?? 'http://localhost:4200';

let browser: Browser;

export class AmeSensibleWorld extends World {
  context!: BrowserContext;
  page!: Page;
  /** The API does not answer. */
  apiDown = false;
  distributionPoints: { categories: string[]; [key: string]: unknown }[] = [];

  /** Opens a new browser window, replacing the current one if any. */
  async openBrowser(options: BrowserContextOptions = {}): Promise<void> {
    await this.context?.close();
    this.context = await browser.newContext({
      baseURL: BASE_URL,
      locale: 'fr-FR',
      // Brussels: the scenarios search around this position.
      geolocation: { latitude: 50.8466, longitude: 4.3528 },
      permissions: ['geolocation'],
      ...options,
    });
    this.page = await this.context.newPage();
  }
}

setWorldConstructor(AmeSensibleWorld);

BeforeAll(async () => {
  browser = await chromium.launch({ headless: process.env['E2E_HEADED'] !== 'true' });
});

Before(async function (this: AmeSensibleWorld) {
  await this.openBrowser();
});

After(async function (this: AmeSensibleWorld) {
  await this.context?.close();
});

AfterAll(async () => {
  await browser?.close();
});
