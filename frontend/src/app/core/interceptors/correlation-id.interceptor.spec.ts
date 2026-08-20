import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CORRELATION_ID_HEADER, correlationIdInterceptor } from './correlation-id.interceptor';

describe('correlationIdInterceptor', () => {
  let httpClient: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([correlationIdInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    httpClient = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('attaches a non-empty correlation id header to every request', () => {
    httpClient.get('/api/categories').subscribe();

    const request = httpMock.expectOne('/api/categories');
    const headerValue = request.request.headers.get(CORRELATION_ID_HEADER);

    expect(headerValue).toBeTruthy();
    request.flush([]);
  });

  it('uses a different correlation id per request', () => {
    httpClient.get('/api/categories').subscribe();
    httpClient.get('/api/categories').subscribe();

    const requests = httpMock.match('/api/categories');
    const [first, second] = requests.map((r) => r.request.headers.get(CORRELATION_ID_HEADER));

    expect(first).not.toBe(second);
    requests.forEach((r) => r.flush([]));
  });
});
