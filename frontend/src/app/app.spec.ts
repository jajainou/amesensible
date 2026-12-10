import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { App } from './app';
import { APP_CONFIG } from './core/config/app-config';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideTranslateService(),
        {
          provide: APP_CONFIG,
          useValue: {
            keycloak: { url: 'http://idp', realm: 'r', clientId: 'c' },
            defaultPosition: { latitude: 50, longitude: 4 },
          },
        },
      ],
    }).compileComponents();
  });

  it('renders the application title and the four main sections', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.app-title')?.textContent).toContain('ÂmeSensible');
    expect(element.querySelectorAll('.tabbar a').length).toBe(4);
  });

  it('offers no login button while the identity provider is unavailable', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).querySelector('.app-tools .btn-primary')).toBeNull();
  });
});
