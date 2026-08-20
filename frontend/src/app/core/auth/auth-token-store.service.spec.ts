import { TestBed } from '@angular/core/testing';
import { AuthSession, AuthTokenStore } from './auth-token-store.service';

describe('AuthTokenStore', () => {
  let store: AuthTokenStore;

  const futureSession: AuthSession = {
    accessToken: 'access-token-value',
    accessTokenExpiresAt: new Date(Date.now() + 60_000).toISOString(),
    refreshToken: 'refresh-token-value',
    userId: 'user-1',
    displayName: 'Test User',
  };

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({});
    store = TestBed.inject(AuthTokenStore);
  });

  it('starts with no session and reports not authenticated', () => {
    expect(store.getAccessToken()).toBeNull();
    expect(store.isAuthenticated()).toBe(false);
  });

  it('stores a session and exposes its access token', () => {
    store.setSession(futureSession);

    expect(store.getAccessToken()).toBe('access-token-value');
    expect(store.isAuthenticated()).toBe(true);
  });

  it('treats an expired session as not authenticated', () => {
    store.setSession({
      ...futureSession,
      accessTokenExpiresAt: new Date(Date.now() - 60_000).toISOString(),
    });

    expect(store.isAuthenticated()).toBe(false);
  });

  it('clears the session', () => {
    store.setSession(futureSession);
    store.clear();

    expect(store.getAccessToken()).toBeNull();
    expect(store.isAuthenticated()).toBe(false);
  });

  it('persists the session across instances via sessionStorage', () => {
    store.setSession(futureSession);

    const rehydrated = TestBed.inject(AuthTokenStore);
    // AuthTokenStore is providedIn: 'root', so within the same TestBed it is the same instance;
    // simulate a fresh instance to prove the storage round-trip explicitly.
    const freshInstance = new AuthTokenStore();

    expect(freshInstance.getAccessToken()).toBe('access-token-value');
    expect(rehydrated).toBe(store);
  });
});
