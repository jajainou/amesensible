import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localeFr from '@angular/common/locales/fr';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { AuthService } from '../../../core/auth/auth.service';
import { GeolocationService } from '../../../core/geo/geolocation.service';
import { OfferDetail } from './offer-detail';

registerLocaleData(localeFr);

describe('OfferDetail', () => {
  const offer = (overrides: object) => ({
    id: 5,
    title: '5 kg de pâtes',
    category: 'Food',
    status: 'InStock',
    latitude: null,
    longitude: null,
    donorName: 'Alice',
    holderName: 'Restos',
    heldByMe: true,
    handovers: [{ from: 'Alice', to: 'Restos', at: '2026-12-01T09:00:00Z' }],
    ...overrides,
  });

  async function render(value: object) {
    TestBed.configureTestingModule({
      imports: [OfferDetail],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        { provide: AuthService, useValue: { isIntermediary: signal(true) } },
        { provide: GeolocationService, useValue: {} },
      ],
    });
    const fixture = TestBed.createComponent(OfferDetail);
    fixture.componentRef.setInput('id', '5');
    fixture.detectChanges();
    const backend = TestBed.inject(HttpTestingController);
    backend.expectOne('/api/offers/5').flush(value);
    const refresh = async () => {
      await fixture.whenStable();
      fixture.detectChanges();
    };
    await refresh();
    const element = fixture.nativeElement as HTMLElement;
    const button = (key: string) =>
      [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === key);
    return { fixture, element, backend, button, refresh };
  }

  it('asks an intermediary what became of a donation instead of letting it be withdrawn', async () => {
    const { element, button } = await render(offer({}));

    expect(button('offers.withdraw')).toBeUndefined();
    expect(button('offers.declare-lost')).toBeDefined();
    expect(element.textContent).toContain('offers.account-for');
    expect(button('abuse.action')).toBeDefined();
  });

  it('lets a donor withdraw its own offer, with nobody to report', async () => {
    const { button } = await render(offer({ status: 'Available', handovers: [] }));

    expect(button('offers.withdraw')).toBeDefined();
    expect(button('offers.declare-lost')).toBeUndefined();
    expect(button('abuse.action')).toBeUndefined();
  });

  it('only suggests the open help points that give out this type of donation', async () => {
    const { fixture, element, backend, button, refresh } = await render(offer({}));

    button('offers.give-at-point')!.click();
    fixture.detectChanges(); // loads the points
    backend.expectOne('/api/distribution-points/mine').flush([
      { id: 1, name: 'Soupe', isActive: true, categories: ['Food'] },
      { id: 2, name: 'Vestiaire', isActive: true, categories: ['Clothing'] },
      { id: 3, name: 'Ancien frigo', isActive: false, categories: ['Food'] },
    ]);
    await refresh();

    expect(element.textContent).toContain('Soupe');
    expect(element.textContent).not.toContain('Vestiaire');
    expect(element.textContent).not.toContain('Ancien frigo');

    button('offers.given-here')!.click();
    const request = backend.expectOne('/api/offers/5/distribute-at-point');
    expect(request.request.body).toEqual({ distributionPointId: 1 });
  });

  it('shows the charter before the first reservation, then reserves', async () => {
    const { fixture, element, backend, button, refresh } = await render(
      offer({ status: 'Available', heldByMe: false, handovers: [] }),
    );

    button('offers.reserve')!.click();
    backend.expectOne('/api/intermediaries/me').flush({ charterAcceptedAt: null });
    await refresh();
    expect(element.textContent).toContain('charter.free');

    button('charter.accept-and-reserve')!.click();
    backend.expectOne('/api/intermediaries/me/accept-charter').flush({});
    await fixture.whenStable();
    backend.expectOne('/api/offers/5/reserve');
  });

  it('confirms the handover with the code given by the intermediary', async () => {
    const { element, backend, button } = await render(
      offer({ status: 'Reserved', reservedByName: 'Restos', handovers: [] }),
    );

    element.querySelector<HTMLInputElement>('#handover-code')!.value = '012 345';
    button('offers.hand-over')!.click();

    const request = backend.expectOne('/api/offers/5/hand-over');
    expect(request.request.body).toEqual({ code: '012 345' });
  });
});
