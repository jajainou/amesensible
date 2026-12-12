import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { signal } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';
import { Home } from './home';

describe('Home', () => {
  it('opens on the help points first, gives the emergency number and the impact figures', async () => {
    TestBed.configureTestingModule({
      imports: [Home],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        { provide: AuthService, useValue: { isIntermediary: signal(false) } },
      ],
    });
    const fixture = TestBed.createComponent(Home);
    fixture.detectChanges();

    TestBed.inject(HttpTestingController).expectOne('/api/stats').flush({
      soulsHelped: 3,
      needsFulfilled: 4,
      offersDistributed: 5,
      activeDistributionPoints: 6,
    });
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect([...element.querySelectorAll('.door')].map((door) => door.getAttribute('href'))).toEqual(
      ['/distribution-points', '/souls-in-need/report', '/offers'],
    );
    expect(element.querySelector('a[href="tel:112"]')).not.toBeNull();
    expect(element.querySelector('.impact')).not.toBeNull();
  });

  it.each([
    [false, 'home.intermediary-link'],
    [true, 'intermediary.space'],
  ])('links to the intermediary page (already intermediary: %s)', (isIntermediary, label) => {
    TestBed.configureTestingModule({
      imports: [Home],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        { provide: AuthService, useValue: { isIntermediary: signal(isIntermediary) } },
      ],
    });
    const fixture = TestBed.createComponent(Home);
    fixture.detectChanges();

    const link = (fixture.nativeElement as HTMLElement).querySelector('a[href="/intermediary"]');
    expect(link?.textContent).toBe(label);
  });
});
