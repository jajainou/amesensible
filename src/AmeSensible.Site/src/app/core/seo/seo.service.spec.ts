import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Route, Routes, TitleStrategy } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import en from '../../../../public/i18n/en.json';
import fr from '../../../../public/i18n/fr.json';
import { routes } from '../../app.routes';
import { DISTRIBUTION_POINTS_ROUTES } from '../../features/distribution-points/distribution-points.routes';
import { OFFERS_ROUTES } from '../../features/offers/offers.routes';
import { SOULS_IN_NEED_ROUTES } from '../../features/souls-in-need/souls-in-need.routes';
import { LanguageService } from '../i18n/language.service';
import { SeoService } from './seo.service';

@Component({ template: '' })
class Blank {}

const description = () =>
  document.head.querySelector<HTMLMetaElement>('meta[name="description"]')?.content;
const robots = () => document.head.querySelector<HTMLMetaElement>('meta[name="robots"]')?.content;
const link = (selector: string) =>
  document.head
    .querySelector<HTMLLinkElement>(`link${selector}`)
    ?.href.replace(location.origin, '');

describe('SeoService', () => {
  let harness: RouterTestingHarness;
  let seo: SeoService;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: '', title: 'home.title', component: Blank },
          {
            path: 'points',
            title: 'seo.points-title',
            data: { description: 'seo.points' },
            component: Blank,
          },
        ]),
        provideTranslateService(),
        { provide: TitleStrategy, useExisting: SeoService },
      ],
    });
    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', fr);
    translate.setTranslation('en', en);
    await TestBed.inject(LanguageService).use('fr');
    seo = TestBed.inject(SeoService);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => localStorage.clear());

  async function open(url: string): Promise<void> {
    await harness.navigateByUrl(url);
    TestBed.tick();
  }

  it('gives each page its title and description, in the current language', async () => {
    await open('/points');
    expect(document.title).toBe(`${fr.seo['points-title']} – ÂmeSensible`);
    expect(description()).toBe(fr.seo.points);

    await TestBed.inject(LanguageService).use('en');
    TestBed.tick();
    expect(document.title).toBe(`${en.seo['points-title']} – ÂmeSensible`);
    expect(description()).toBe(en.seo.points);

    await open('/');
    expect(description()).toBe(en.seo.home);
  });

  it('gives one address per language, without the other parameters', async () => {
    await open('/points?utm_source=x');
    expect(link('[rel="canonical"]')).toBe('/points');
    expect(link('[hreflang="x-default"]')).toBe('/points');
    expect(link('[hreflang="nl"]')).toBe('/points?lang=nl');

    await open('/points?lang=en&utm_source=x');
    expect(link('[rel="canonical"]')).toBe('/points?lang=en');

    await open('/points?lang=unknown');
    expect(link('[rel="canonical"]')).toBe('/points');
    expect(document.head.querySelectorAll('link[rel="canonical"]').length).toBe(1);
  });

  it('keeps the description of a content until the next page', async () => {
    await open('/points?lang=fr');
    seo.describe({ title: 'Resto du Sablon', description: 'Sablon' });
    await open('/points');
    expect(document.title).toBe('Resto du Sablon – ÂmeSensible');

    await open('/');
    expect(document.title).toBe(`${fr.home.title} – ÂmeSensible`);
  });

  it('does not let a missing content be indexed', async () => {
    await open('/points');
    expect(robots()).toBeUndefined();
    seo.setMissing(true);
    TestBed.tick();
    expect(robots()).toBe('noindex');

    await open('/');
    expect(robots()).toBeUndefined();
  });
});

describe('routes', () => {
  const all: Routes = [
    ...routes,
    ...SOULS_IN_NEED_ROUTES,
    ...OFFERS_ROUTES,
    ...DISTRIBUTION_POINTS_ROUTES,
  ].filter((route: Route) => route.loadComponent);

  it.each(all)('$path has existing texts', (route) => {
    const keys = [route.title, route.data?.['description'] ?? 'seo.home'] as string[];
    for (const key of keys) {
      const text = key
        .split('.')
        .reduce<unknown>((node, k) => (node as Record<string, unknown>)?.[k], fr);
      expect(typeof text, key).toBe('string');
    }
  });
});
