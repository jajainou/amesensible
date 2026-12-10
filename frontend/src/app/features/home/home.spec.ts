import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { Home } from './home';

describe('Home', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [Home],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideTranslateService()],
    });
  });

  it('shows the chain of solidarity and the impact figures', async () => {
    const fixture = TestBed.createComponent(Home);
    fixture.detectChanges();

    TestBed.inject(HttpTestingController)
      .expectOne('/api/stats')
      .flush({ soulsHelped: 3, needsFulfilled: 4, offersDistributed: 5, activeDistributionPoints: 6 });
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelectorAll('.chain-node').length).toBe(3);
    expect(element.querySelector('.impact')).not.toBeNull();
  });
});
