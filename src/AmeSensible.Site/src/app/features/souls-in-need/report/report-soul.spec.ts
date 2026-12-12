import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CUSTOM_ELEMENTS_SCHEMA, WritableSignal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { Position } from '../../../core/geo/geolocation.service';
import { PositionPicker } from '../../../shared/position-picker/position-picker';
import { ReportSoul } from './report-soul';

describe('ReportSoul', () => {
  let fixture: ComponentFixture<ReportSoul>;
  let element: HTMLElement;

  beforeEach(() => {
    vi.spyOn(window, 'scrollTo').mockImplementation(() => undefined);
    TestBed.configureTestingModule({
      imports: [ReportSoul],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
      ],
    });
    // The map (Leaflet) is not rendered in unit tests.
    TestBed.overrideComponent(ReportSoul, {
      remove: { imports: [PositionPicker] },
      add: { schemas: [CUSTOM_ELEMENTS_SCHEMA] },
    });
    fixture = TestBed.createComponent(ReportSoul);
    element = fixture.nativeElement;
    fixture.detectChanges();
  });

  afterEach(() => vi.restoreAllMocks());

  const title = () => element.querySelector('h1')?.textContent?.trim();

  async function click(label: string): Promise<void> {
    [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === label)!.click();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  it('does not continue without a position, then without a need', async () => {
    await click('common.continue');
    expect(title()).toBe('souls.report.where');
    expect(element.querySelector('.error')?.textContent).toContain('validation.position-required');

    (fixture.componentInstance as unknown as { position: WritableSignal<Position> }).position.set({
      latitude: 50,
      longitude: 4,
    });
    await click('common.continue');
    expect(title()).toBe('souls.report.needs');
    expect(element.querySelector('.error')).toBeNull();

    await click('common.continue');
    expect(element.querySelector('.error')?.textContent).toContain('validation.need-required');
  });

  it('reports the person in three steps and thanks the user', async () => {
    (fixture.componentInstance as unknown as { position: WritableSignal<Position> }).position.set({
      latitude: 50,
      longitude: 4,
    });
    await click('common.continue');
    await click('category.Blanket');
    await click('category.Food');
    element.querySelector<HTMLInputElement>('input[type=checkbox]')!.click();
    await click('common.continue');
    await click('souls.report.submit');

    const request = TestBed.inject(HttpTestingController).expectOne('/api/souls-in-need');
    expect(request.request.body).toEqual({
      latitude: 50,
      longitude: 4,
      description: null,
      needs: [
        { category: 'Blanket', description: null, isUrgent: true },
        { category: 'Food', description: null, isUrgent: false },
      ],
      confirmNew: false,
    });
    request.flush({ created: true, soulsInNeed: [{ id: 7, needs: [] }] });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(title()).toBe('souls.report.sent-title');
    expect(element.querySelector('a[href="/souls-in-need/7"]')).not.toBeNull();
  });
});
