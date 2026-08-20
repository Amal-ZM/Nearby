import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../http/api-error.model';
import { errorInterceptor } from './error.interceptor';

describe('errorInterceptor', () => {
  let httpClient: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    httpClient = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('passes through a standard ApiError body from the server unchanged', async () => {
    const serverError: ApiError = {
      type: 'about:blank',
      title: 'ValidationAppException',
      status: 400,
      detail: 'Radius must be one of the preset values.',
      errorCode: 'RADIUS_OUT_OF_RANGE',
      correlationId: 'abc-123',
    };

    const resultPromise = firstValueFrom(httpClient.get('/api/places/nearby')).catch(
      (error: ApiError) => error,
    );

    httpMock
      .expectOne('/api/places/nearby')
      .flush(serverError, { status: 400, statusText: 'Bad Request' });

    expect(await resultPromise).toEqual(serverError);
  });

  it('synthesizes an ApiError when the response body is not the standard shape', async () => {
    const resultPromise = firstValueFrom(httpClient.get('/api/places/nearby')).catch(
      (error: ApiError) => error,
    );

    httpMock.expectOne('/api/places/nearby').flush('<html>raw server error page</html>', {
      status: 500,
      statusText: 'Internal Server Error',
    });

    const error = (await resultPromise) as ApiError;
    expect(error.status).toBe(500);
    expect(error.errorCode).toBe('CLIENT_REQUEST_FAILED');
    expect(error.detail).not.toContain('<html>');
  });
});
