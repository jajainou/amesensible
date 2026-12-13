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
          useValue: {
            isIntermediary: signal(false),
            isAdmin: signal(false),
            displayName: signal('dev'),
          },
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
        handovers: [],
      },
      {
        id: 6,
        title: 'Livres',
        category: 'Book',
        status: 'Available',
        heldByMe: true,
        handovers: [],
      },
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
    expect(todo[2]).toContain('activity.enter-code');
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
          useValue: {
            isIntermediary: signal(true),
            isAdmin: signal(false),
            displayName: signal('asso'),
          },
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

  it('asks an intermediary for news of an old donation, and tells the administrator what to check', async () => {
    TestBed.configureTestingModule({
      imports: [MyActivity],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        {
          provide: AuthService,
          useValue: {
            isIntermediary: signal(true),
            isAdmin: signal(true),
            displayName: signal('admin'),
          },
        },
      ],
    });
    const fixture = TestBed.createComponent(MyActivity);
    fixture.detectChanges();
    const backend = TestBed.inject(HttpTestingController);
    const received = (id: number, newsExpectedAt: string) => ({
      id,
      title: `don ${id}`,
      category: 'Food',
      status: 'InStock',
      heldByMe: true,
      receivedAt: '2020-01-01T09:00:00Z',
      newsExpectedAt,
      handovers: [{ from: 'Alice', to: 'admin', at: '2020-01-01T09:00:00Z' }],
    });
    backend.expectOne('/api/souls-in-need/mine').flush([]);
    backend
      .expectOne('/api/offers/mine')
      .flush([received(1, '2020-01-08T09:00:00Z'), received(2, '2999-01-01T09:00:00Z')]);
    backend.expectOne('/api/distribution-points/mine').flush([]);
    backend.expectOne('/api/abuse-reports?status=Pending').flush([{ id: 1 }]);
    backend.expectOne('/api/intermediary-applications?status=Pending').flush([]);
    backend.expectOne('/api/intermediaries').flush([
      { userId: 'a', alerts: ['DormantStock'], isSuspended: false },
      { userId: 'b', alerts: ['AbuseReports'], isSuspended: true },
      { userId: 'c', alerts: ['SelfReportedSouls'], isSuspended: false },
    ]);
    await fixture.whenStable();
    fixture.detectChanges();

    const todo = [
      ...(fixture.nativeElement as HTMLElement).querySelector('.items')!.querySelectorAll('a'),
    ].map((link) => link.getAttribute('href'));
    expect(todo).toEqual(['/offers/1', '/admin/abuse-reports', '/admin/intermediaries']);
  });
});
