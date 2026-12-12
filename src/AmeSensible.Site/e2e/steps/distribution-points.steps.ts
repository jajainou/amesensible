import { Given, Then, When } from '@cucumber/cucumber';
import { AmeSensibleWorld } from '../support/world.ts';

Given(
  'the distribution point {string} serving {string} {int} meters away',
  function (this: AmeSensibleWorld, name: string, category: string, distance: number) {
    this.distributionPoints.push({
      id: this.distributionPoints.length + 1,
      name,
      type: 'SoupKitchen',
      address: 'Place du Grand Sablon, Bruxelles',
      latitude: 50.8399,
      longitude: 4.3555,
      openingHours: 'Lun-Ven 12:00-14:00',
      contact: null,
      description: null,
      categories: [category],
      isActive: true,
      managedByMe: false,
      distanceInMeters: distance,
    });
  },
);

Then(
  'I see the distribution point {string}',
  async function (this: AmeSensibleWorld, name: string) {
    await this.page.getByRole('link', { name }).waitFor();
  },
);

When('I look for {string}', async function (this: AmeSensibleWorld, need: string) {
  await this.page.getByRole('button', { name: need }).click();
});

Then(
  'I do not see the distribution point {string}',
  async function (this: AmeSensibleWorld, name: string) {
    await this.page.getByRole('link', { name }).waitFor({ state: 'detached' });
  },
);

Then(
  'I am told that no distribution point is known in this area',
  async function (this: AmeSensibleWorld) {
    await this.page.getByText("Aucun point d'aide connu dans cette zone").waitFor();
  },
);

Given('the server does not answer', function (this: AmeSensibleWorld) {
  this.apiDown = true;
});

When('the server answers again', function (this: AmeSensibleWorld) {
  this.apiDown = false;
});

When('I try again', async function (this: AmeSensibleWorld) {
  await this.page.getByRole('button', { name: 'Réessayer' }).click();
});

When(
  'I open the page of the distribution point {int}',
  async function (this: AmeSensibleWorld, id: number) {
    await this.page.goto(`/distribution-points/${id}`);
  },
);

Then('I am told that the server does not answer', async function (this: AmeSensibleWorld) {
  await this.page.locator('ams-load-error').getByText('Le serveur ne répond pas').waitFor();
  await this.page.getByText('Aucun point').waitFor({ state: 'detached' });
});

Then(
  'I am told that this distribution point does not exist',
  async function (this: AmeSensibleWorld) {
    await this.page.getByText("Ce point d'aide n'existe pas ou est fermé.").waitFor();
  },
);
