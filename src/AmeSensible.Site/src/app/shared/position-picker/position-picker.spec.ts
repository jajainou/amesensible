import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { APP_CONFIG } from '../../core/config/app-config';
import { PositionPicker } from './position-picker';

describe('PositionPicker', () => {
  const getCurrentPosition = vi.fn();
  const found = { coords: { latitude: 50.1, longitude: 4.1 } };
  let fixture: ComponentFixture<PositionPicker>;

  const fail = (code: number) => (_: unknown, reject: (error: unknown) => void) => reject({ code });
  const succeed = (resolve: (position: unknown) => void) => resolve(found);

  async function useMyPosition(): Promise<string> {
    fixture.nativeElement.querySelector('button').click();
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
    return fixture.nativeElement.querySelector('[role=alert]')?.textContent ?? '';
  }

  beforeEach(() => {
    getCurrentPosition.mockReset();
    vi.stubGlobal(
      'ResizeObserver',
      class {
        observe = vi.fn();
        disconnect = vi.fn();
      },
    );
    vi.spyOn(console, 'warn').mockImplementation(() => undefined);
    vi.stubGlobal(
      'navigator',
      Object.assign(Object.create(navigator), { geolocation: { getCurrentPosition } }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService(),
        {
          provide: APP_CONFIG,
          useValue: { defaultPosition: { latitude: 50.8466, longitude: 4.3528 } },
        },
      ],
    });
    fixture = TestBed.createComponent(PositionPicker);
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it('picks the position of the user', async () => {
    getCurrentPosition.mockImplementation(succeed);
    expect(await useMyPosition()).toBe('');
    expect(fixture.componentInstance.position()).toEqual(found.coords);
  });

  it('never picks the default position when the user refuses, and says why', async () => {
    getCurrentPosition.mockImplementation(fail(1));
    expect(await useMyPosition()).toContain('position.failed.denied');
    expect(fixture.componentInstance.position()).toBeNull();
    expect(getCurrentPosition).toHaveBeenCalledTimes(1);
  });

  it('retries with the coarser position when the GPS does not answer', async () => {
    getCurrentPosition.mockImplementationOnce(fail(3)).mockImplementationOnce(succeed);
    expect(await useMyPosition()).toBe('');
    expect(fixture.componentInstance.position()).toEqual(found.coords);
  });
});
