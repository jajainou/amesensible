import { strict as assert } from 'node:assert';
import { Given, Then, When } from '@cucumber/cucumber';
import { mockBackend } from '../support/api-mocks.ts';
import { AmeSensibleWorld } from '../support/world.ts';

Given('I open the home page', async function (this: AmeSensibleWorld) {
  await mockBackend(this.page, this.distributionPoints, () => this.apiDown);
  await this.page.goto('/');
});

Then('I see the title {string}', async function (this: AmeSensibleWorld, title: string) {
  const heading = this.page.getByRole('heading', { level: 1 });
  await heading.filter({ hasText: title }).waitFor();
  assert.equal((await heading.textContent())?.trim(), title);
});

Then('I see the impact of the network', async function (this: AmeSensibleWorld) {
  await this.page.getByText('12 âmes aidées').waitFor();
});

When('I choose the language {string}', async function (this: AmeSensibleWorld, language: string) {
  await this.page.getByLabel('Langue').selectOption({ label: language });
});

When('I follow {string}', async function (this: AmeSensibleWorld, text: string) {
  await this.page.getByRole('link', { name: text }).click();
});
