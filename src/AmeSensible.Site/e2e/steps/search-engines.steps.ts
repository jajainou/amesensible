import { Then, When } from '@cucumber/cucumber';
import { AmeSensibleWorld, BASE_URL } from '../support/world.ts';

When('I open the address {string}', async function (this: AmeSensibleWorld, address: string) {
  await this.page.goto(address);
});

When('I reload the page', async function (this: AmeSensibleWorld) {
  await this.page.reload();
});

Then('the page is titled {string}', async function (this: AmeSensibleWorld, title: string) {
  await this.page.waitForFunction((expected) => document.title === expected, title);
});

Then('the page is described by {string}', async function (this: AmeSensibleWorld, text: string) {
  await this.page
    .locator(`meta[name="description"][content="${text}"]`)
    .waitFor({ state: 'attached' });
});

Then('the search engines are asked not to list the page', async function (this: AmeSensibleWorld) {
  await this.page.locator('meta[name="robots"][content="noindex"]').waitFor({ state: 'attached' });
});

Then(
  'the reference address of the page is {string}',
  async function (this: AmeSensibleWorld, address: string) {
    const href = new URL(address, BASE_URL).toString();
    await this.page.locator(`link[rel="canonical"][href="${href}"]`).waitFor({ state: 'attached' });
  },
);
