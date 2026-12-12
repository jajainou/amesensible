import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localeFr from '@angular/common/locales/fr';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { AuthService } from '../../core/auth/auth.service';
import { MyActivity } from './my-activity';

registerLocaleData(localeFr);

describe('MyActivity', () => {
  const need = (id: number, overrides: object) => ({
    id,
    category: 'Food',
    status: 'Open',
    takenChargeByMe: false,
    ...overrides,
  });
  const soul = (id: number, needs: object[]) => ({
    id,
    status: 'Active',
    description: `soul ${id}`,
    lastActivityAt: '2026-12-01T09:00:00Z',
    needs,
  });

  it('shows what waits for me first, the closest deadline on top', async () => {
    TestBed.configureTestingModule({
      imports: [MyActivity],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        {
          provide: AuthService,
          useValue: { isIntermediary: signal(false), displayName: signal('dev') },
        },
      ],
    });
    const fixture = TestBed.createComponent(MyActivity);
    fixture.detectChanges();
    const backend = TestBed.inject(HttpTestingController);
    backend.expectOne('/api/souls-in-need/mine').flush([
      soul(1, [
        need(10, {
          status: 'TakenCharge',
          takenChargeByMe: true,
          takenChargeUntil: '2026-12-15T09:00:00Z',
        }),
      ]),
      soul(2, [
        need(20, {
          status: 'TakenCharge',
          takenChargeByMe: true,
          takenChargeUntil: '2026-12-14T09:00:00Z',
        }),
        need(21, { status: 'TakenCharge', takenChargeUntil: '2026-12-13T09:00:00Z' }),
        need(22, { status: 'Fulfilled', takenChargeByMe: true }),
      ]),
    ]);
    backend.expectOne('/api/offers/mine').flush([
      {
        id: 5,
        title: 'Manteau',
        category: 'Clothing',
        status: 'Reserved',
        heldByMe: true,
        reservedByName: 'Asso',
      },
      { id: 6, title: 'Livres', category: 'Book', status: 'Available', heldByMe: true },
    ]);
    await fixture.whenStable();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    const todo = [...element.querySelector('.items')!.querySelectorAll('.item')].map(
      (item) => item.textContent,
    );
    expect(element.querySelector('h1')?.textContent).toContain('activity.todo.other');
    expect(todo.length).toBe(3);
    expect(todo[0]).toContain('soul 2');
    expect(todo[1]).toContain('soul 1');
    expect(todo[2]).toContain('offers.hand-over');
    expect(element.querySelector('.thanks')?.textContent).toContain('activity.impact.one');
  });

  it('lets an intermediary who already has help points declare another one', async () => {
    TestBed.configureTestingModule({
      imports: [MyActivity],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        {
          provide: AuthService,
          useValue: { isIntermediary: signal(true), displayName: signal('asso') },
        },
      ],
    });
    const fixture = TestBed.createComponent(MyActivity);
    fixture.detectChanges();
    const backend = TestBed.inject(HttpTestingController);
    backend.expectOne('/api/souls-in-need/mine').flush([]);
    backend.expectOne('/api/offers/mine').flush([]);
    backend
      .expectOne('/api/distribution-points/mine')
      .flush([{ id: 7, name: 'Resto du Sablon', isActive: true }]);
    await fixture.whenStable();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Resto du Sablon');
    expect(element.querySelectorAll('a[href="/distribution-points/new"]').length).toBe(1);
  });
});
