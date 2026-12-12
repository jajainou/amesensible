import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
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
});
