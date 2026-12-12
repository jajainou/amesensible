import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { errorInterceptor } from './error.interceptor';
import { NotificationService } from './notification.service';

describe('errorInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let notifications: NotificationService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
        provideTranslateService(),
      ],
    });
    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', {
      errors: { offer: { 'not-available': "Ce don n'est plus disponible." } },
    });
    translate.use('fr');
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    notifications = TestBed.inject(NotificationService);
  });

  it('translates the business error code returned by the API', () => {
    http.post('/api/offers/1/reserve', {}).subscribe({ error: () => undefined });
    backend
      .expectOne('/api/offers/1/reserve')
      .flush({ code: 'offer.not-available' }, { status: 422, statusText: 'Unprocessable Entity' });

    expect(notifications.notifications()[0]).toMatchObject({
      kind: 'error',
      message: 'errors.offer.not-available',
    });
  });

  it('never shows the raw key of a code without translation', () => {
    http.post('/api/offers', {}).subscribe({ error: () => undefined });
    backend
      .expectOne('/api/offers')
      .flush({ code: 'offer.brand-new-rule' }, { status: 422, statusText: 'Unprocessable Entity' });

    expect(notifications.notifications()[0].message).toBe('errors.unexpected');
  });

  it('falls back on a message per HTTP status', () => {
    http.get('/api/offers/1').subscribe({ error: () => undefined });
    backend.expectOne('/api/offers/1').flush(null, { status: 404, statusText: 'Not Found' });

    expect(notifications.notifications()[0].message).toBe('errors.not-found');
  });

  it('ignores the requests that are not API calls', () => {
    http.get('/i18n/fr.json').subscribe({ error: () => undefined });
    backend.expectOne('/i18n/fr.json').flush(null, { status: 500, statusText: 'Error' });

    expect(notifications.notifications()).toHaveLength(0);
  });
});
