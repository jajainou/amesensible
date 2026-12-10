import { InjectionToken } from '@angular/core';

/** Runtime configuration, served as /config.json so that one build runs in every environment. */
export interface AppConfig {
  keycloak: { url: string; realm: string; clientId: string };
  /** Map center used when the browser cannot give the user's position. */
  defaultPosition: { latitude: number; longitude: number };
}

export const APP_CONFIG = new InjectionToken<AppConfig>('APP_CONFIG');

export async function loadAppConfig(): Promise<AppConfig> {
  const response = await fetch('/config.json', { cache: 'no-cache' });
  if (!response.ok) {
    throw new Error(`Unable to load /config.json (${response.status})`);
  }
  return (await response.json()) as AppConfig;
}
