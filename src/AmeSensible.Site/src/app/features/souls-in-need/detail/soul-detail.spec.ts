import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CUSTOM_ELEMENTS_SCHEMA, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { Need, SoulInNeed } from '../../../core/api/models';
import { AuthService } from '../../../core/auth/auth.service';
import { MapView } from '../../../shared/map/map-view';
import { PositionPicker } from '../../../shared/position-picker/position-picker';
import { SoulDetail } from './soul-detail';

registerLocaleData(localeFr);

const need = (overrides: Partial<Need> = {}): Need => ({
  id: 10,
  category: 'Food',
  description: null,
  isUrgent: false,
  status: 'Open',
  createdAt: '2026-12-01T09:00:00Z',
  takenChargeBy: null,
  takenChargeByMe: false,
  takenChargeUntil: null,
  fulfilledAt: null,
  fulfilledWithOfferId: null,
  ...overrides,
});

const soul = (overrides: Partial<SoulInNeed> = {}): SoulInNeed => ({
  id: 1,
  latitude: 50.847,
  longitude: 4.353,
  isExactPosition: false,
  description: 'Devant la gare',
  status: 'Active',
  reportedAt: '2026-12-01T09:00:00Z',
  lastActivityAt: '2026-12-01T09:00:00Z',
  expiresAt: '2026-12-31T09:00:00Z',
  reportedByMe: false,
  distanceInMeters: null,
  hasUrgentNeed: false,
  absenceReportsCount: 0,
  absenceReportedByMe: false,
  needs: [need()],
  ...overrides,
});

describe('SoulDetail', () => {
  let fixture: ComponentFixture<SoulDetail>;
  let backend: HttpTestingController;
  const isAdmin = signal(false);

  beforeEach(() => {
    isAdmin.set(false);
    TestBed.configureTestingModule({
      imports: [SoulDetail],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        { provide: AuthService, useValue: { isAdmin, authenticated: signal(true) } },
      ],
    });
    // The map (Leaflet) is not rendered in unit tests.
    TestBed.overrideComponent(SoulDetail, {
      remove: { imports: [MapView, PositionPicker] },
      add: { schemas: [CUSTOM_ELEMENTS_SCHEMA] },
    });
    backend = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(SoulDetail);
    fixture.componentRef.setInput('id', '1');
  });

  async function show(value: SoulInNeed): Promise<HTMLElement> {
    fixture.detectChanges();
    backend.expectOne('/api/souls-in-need/1').flush(value);
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function button(element: HTMLElement, label: string): HTMLButtonElement | undefined {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === label);
  }

  it.each([
    [404, 'souls.detail.not-found'],
    [500, 'errors.network'],
  ])('explains why the report cannot be shown (%i)', async (status, message) => {
    fixture.detectChanges();
    backend.expectOne('/api/souls-in-need/1').flush({}, { status, statusText: 'Error' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(message);
    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('common.loading');
  });

  it('flags the urgent needs', async () => {
    const element = await show(soul({ hasUrgentNeed: true, needs: [need({ isUrgent: true })] }));

    expect(element.querySelector('.tag-urgent')?.textContent).toContain('souls.need.urgent');
  });

  it('lets the helper extend their commitment, which takes charge again', async () => {
    const element = await show(
      soul({
        isExactPosition: true,
        needs: [need({ status: 'TakenCharge', takenChargeByMe: true, takenChargeUntil: '2026-12-04T09:00:00Z' })],
      }),
    );

    button(element, 'souls.need.extend')!.click();

    const request = backend.expectOne('/api/souls-in-need/1/needs/10/take-charge');
    expect(request.request.method).toBe('POST');
  });

  it('reports that the person was not found, once', async () => {
    let element = await show(soul());

    button(element, 'souls.detail.absence')!.click();
    backend
      .expectOne('/api/souls-in-need/1/report-absence')
      .flush(soul({ absenceReportsCount: 1, absenceReportedByMe: true }));
    await fixture.whenStable();
    fixture.detectChanges();
    element = fixture.nativeElement as HTMLElement;

    expect(button(element, 'souls.detail.absence')).toBeUndefined();
    expect(element.querySelector('.absence-note')).not.toBeNull();
  });

  it('only offers to move the report to those who know where the person is', async () => {
    expect(button(await show(soul({ isExactPosition: false })), 'souls.detail.move')).toBeUndefined();
  });

  it('moves the report to the new position', async () => {
    const element = await show(soul({ isExactPosition: true, reportedByMe: true }));

    button(element, 'souls.detail.move')!.click();
    fixture.detectChanges();
    const picker = element.querySelector('ams-position-picker');
    expect(picker).not.toBeNull();
    // The picker is not rendered: choose the position as it would.
    (fixture.componentInstance as unknown as { newPosition: ReturnType<typeof signal> }).newPosition.set({
      latitude: 50.85,
      longitude: 4.36,
    });
    fixture.detectChanges();
    button(element, 'common.save')!.click();

    const request = backend.expectOne('/api/souls-in-need/1/move');
    expect(request.request.body).toEqual({ latitude: 50.85, longitude: 4.36 });
  });
});
