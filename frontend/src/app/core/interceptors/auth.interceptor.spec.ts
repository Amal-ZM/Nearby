import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { HttpClient } from '@angular/common/http';
import { AuthTokenStore } from '../auth/auth-token-store.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let httpClient: HttpClient;
  let httpMock: HttpTestingController;
  let tokenStore: AuthTokenStore;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    httpClient = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    tokenStore = TestBed.inject(AuthTokenStore);
  });

  afterEach(() => httpMock.verify());

  it('does not add an Authorization header when there is no session', () => {
    httpClient.get('/api/places/nearby').subscribe();

    const request = httpMock.expectOne('/api/places/nearby');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
  });

  it('adds a Bearer Authorization header when a session exists', () => {
    tokenStore.setSession({
      accessToken: 'my-access-token',
      accessTokenExpiresAt: new Date(Date.now() + 60_000).toISOString(),
      refreshToken: 'my-refresh-token',
      userId: 'user-1',
      displayName: 'Test User',
    });

    httpClient.get('/api/favorites').subscribe();

    const request = httpMock.expectOne('/api/favorites');
    expect(request.request.headers.get('Authorization')).toBe('Bearer my-access-token');
    request.flush({});
  });
});
