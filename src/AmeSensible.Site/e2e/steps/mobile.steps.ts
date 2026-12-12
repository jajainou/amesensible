import { strict as assert } from 'node:assert';
import { Given, Then, When } from '@cucumber/cucumber';
import { AmeSensibleWorld } from '../support/world.ts';

Given('I use a phone', async function (this: AmeSensibleWorld) {
  await this.openBrowser({ viewport: { width: 320, height: 568 }, isMobile: true, hasTouch: true });
});

When('I open the menu', async function (this: AmeSensibleWorld) {
  await this.page.locator('.menu-toggle').tap();
});

When(
  'I choose the language {string} in the menu',
  async function (this: AmeSensibleWorld, language: string) {
    await this.page.locator('.menu-toggle').tap();
    await this.page.locator('#language').selectOption({ label: language });
    await this.page.locator('.menu-toggle').tap();
  },
);

When('I open the help points from the bottom navigation', async function (this: AmeSensibleWorld) {
  await this.page.locator('.tabbar a[href="/distribution-points"]').tap();
  await this.page.locator('#points-map').waitFor({ state: 'attached' });
});

When('I touch the address {string}', async function (this: AmeSensibleWorld, address: string) {
  // The link covers the block: force the touch at the place of the text, as a finger does.
  await this.page.getByText(address).tap({ force: true });
});

Then('the page fits the width of the screen', async function (this: AmeSensibleWorld) {
  const overflow = await this.page.evaluate(
    () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
  );
  assert.equal(overflow, 0);
});

When('I ask for the map', async function (this: AmeSensibleWorld) {
  await this.page.getByRole('button', { name: 'Voir la carte' }).tap();
});

Then('the map is {word}', async function (this: AmeSensibleWorld, state: 'visible' | 'hidden') {
  await this.page.locator('ams-map').waitFor({ state });
});

Then('the language choice is visible', async function (this: AmeSensibleWorld) {
  await this.page.locator('#language').waitFor({ state: 'visible' });
});

Then('the language choice is hidden', async function (this: AmeSensibleWorld) {
  await this.page.locator('#language').waitFor({ state: 'hidden' });
});

Then('I am on the page of the distribution point', async function (this: AmeSensibleWorld) {
  await this.page.waitForURL('**/distribution-points/1');
});
