import { computed, inject, Injectable, signal } from '@angular/core';
import Keycloak from 'keycloak-js';
import { APP_CONFIG } from '../config/app-config';

export const ROLES = {
  intermediary: 'intermediary',
  admin: 'admin',
} as const;

interface TokenClaims {
  sub?: string;
  name?: string;
  preferred_username?: string;
  roles?: string[];
}

/**
 * Authentication through the IDP (Keycloak, authorization code + PKCE).
 * The app also works anonymously (an AB looking for a distribution point has no account).
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly config = inject(APP_CONFIG);
  private keycloak?: Keycloak;

  private readonly claims = signal<TokenClaims | null>(null);

  readonly available = signal(false);
  readonly authenticated = computed(() => this.claims() !== null);
  readonly userId = computed(() => this.claims()?.sub ?? null);
  readonly displayName = computed(() => this.claims()?.name ?? this.claims()?.preferred_username ?? '');
  readonly roles = computed(() => this.claims()?.roles ?? []);
  readonly isAdmin = computed(() => this.roles().includes(ROLES.admin));
  readonly isIntermediary = computed(() => this.roles().includes(ROLES.intermediary) || this.isAdmin());

  private readyPromise: Promise<void> = Promise.resolve();

  /** Resolves once the session has been checked with the IDP (never rejects). */
  ready(): Promise<void> {
    return this.readyPromise;
  }

  /** Starts the session check without blocking the application start (public pages must show at once). */
  start(): void {
    this.readyPromise = this.init();
  }

  private async init(): Promise<void> {
    const keycloak = new Keycloak(this.config.keycloak);
    keycloak.onTokenExpired = () => void this.refresh();
    keycloak.onAuthLogout = () => this.claims.set(null);
    try {
      await keycloak.init({
        onLoad: 'check-sso',
        pkceMethod: 'S256',
        silentCheckSsoRedirectUri: `${location.origin}/silent-check-sso.html`,
        checkLoginIframe: false,
        messageReceiveTimeout: 5000,
      });
      this.keycloak = keycloak;
      this.available.set(true);
      this.syncClaims();
    } catch (error) {
      // The IDP is unreachable: the public pages keep working anonymously.
      console.warn('Identity provider unavailable', error);
    }
  }

  login(redirectPath?: string, locale?: string): Promise<void> {
    return this.keycloak?.login({ redirectUri: this.absolute(redirectPath), locale }) ?? Promise.resolve();
  }

  register(locale?: string): Promise<void> {
    return this.keycloak?.register({ redirectUri: this.absolute(), locale }) ?? Promise.resolve();
  }

  logout(): Promise<void> {
    return this.keycloak?.logout({ redirectUri: location.origin }) ?? Promise.resolve();
  }

  /** A valid access token (refreshed when about to expire), or undefined when anonymous. */
  async token(): Promise<string | undefined> {
    if (!this.keycloak?.authenticated) {
      return undefined;
    }
    try {
      await this.keycloak.updateToken(30);
    } catch {
      this.claims.set(null);
      return undefined;
    }
    return this.keycloak.token;
  }

  /** Forces a token refresh, e.g. to get a role granted in the meantime. */
  async refresh(force = false): Promise<void> {
    if (!this.keycloak?.authenticated) {
      return;
    }
    try {
      await this.keycloak.updateToken(force ? -1 : 30);
      this.syncClaims();
    } catch {
      this.claims.set(null);
    }
  }

  private syncClaims(): void {
    this.claims.set(this.keycloak?.authenticated ? ((this.keycloak.tokenParsed as TokenClaims) ?? {}) : null);
  }

  private absolute(path = location.pathname + location.search): string {
    return new URL(path, location.origin).toString();
  }
}
