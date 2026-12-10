import { Given, Then } from '@cucumber/cucumber';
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

Then('I see the distribution point {string}', async function (this: AmeSensibleWorld, name: string) {
  await this.page.getByRole('link', { name }).waitFor();
});

Then('I am told that no distribution point is known in this area', async function (this: AmeSensibleWorld) {
  await this.page.getByText("Aucun point d'aide connu dans cette zone").waitFor();
});
