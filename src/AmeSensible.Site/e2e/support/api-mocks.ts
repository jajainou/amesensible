import { Page } from 'playwright';

/** The e2e scenarios run against the Angular app only: the API and the IDP are mocked. */
export async function mockBackend(
  page: Page,
  distributionPoints: { categories: string[]; [key: string]: unknown }[] = [],
  isDown = () => false,
): Promise<void> {
  // No identity provider in e2e: the app runs anonymously.
  await page.route('**/realms/**', (route) => route.abort());
  await page.route('**/api/stats', (route) =>
    route.fulfill({
      json: {
        soulsHelped: 12,
        needsFulfilled: 20,
        offersDistributed: 8,
        activeDistributionPoints: 3,
      },
    }),
  );
  await page.route('**/api/distribution-points/nearby**', (route) => {
    if (isDown()) {
      return route.abort();
    }
    const category = new URL(route.request().url()).searchParams.get('category');
    return route.fulfill({
      json: distributionPoints.filter((p) => !category || p.categories.includes(category)),
    });
  });
  await page.route(/\/api\/distribution-points\/\d+$/, (route) => {
    const point = distributionPoints.find((p) => route.request().url().endsWith(`/${p['id']}`));
    return point ? route.fulfill({ json: point }) : route.fulfill({ status: 404, json: {} });
  });
  // Map tiles are not needed.
  await page.route('**/tile.openstreetmap.org/**', (route) => route.fulfill({ status: 204 }));
}
