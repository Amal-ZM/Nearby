import { Injectable, signal } from '@angular/core';

export interface AuthSession {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  userId: string;
  displayName: string;
}

const STORAGE_KEY = 'nearby.auth.session';

/**
 * Holds the current auth session (plan.md §6, §13). This is the Foundational skeleton only —
 * the silent-refresh-on-401 flow that actually calls POST /auth/refresh is wired in T028 (US1),
 * once the auth feature and its API client exist.
 */
@Injectable({ providedIn: 'root' })
export class AuthTokenStore {
  private readonly session = signal<AuthSession | null>(this.readFromStorage());

  readonly currentSession = this.session.asReadonly();

  isAuthenticated(): boolean {
    const current = this.session();
    if (!current) {
      return false;
    }
    return new Date(current.accessTokenExpiresAt).getTime() > Date.now();
  }

  getAccessToken(): string | null {
    return this.session()?.accessToken ?? null;
  }

  setSession(session: AuthSession): void {
    this.session.set(session);
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  }

  clear(): void {
    this.session.set(null);
    sessionStorage.removeItem(STORAGE_KEY);
  }

  private readFromStorage(): AuthSession | null {
    const raw = sessionStorage.getItem(STORAGE_KEY);
    if (!raw) {
      return null;
    }

    try {
      return JSON.parse(raw) as AuthSession;
    } catch {
      return null;
    }
  }
}
