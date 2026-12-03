import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { fakeJwt, inOneHour } from '../../../testing/fake-jwt';
import { authInterceptor } from './auth.interceptor';
import { AuthService, TOKEN_STORAGE_KEY } from './auth.service';

describe('authInterceptor', () => {
  const token = fakeJwt({ exp: inOneHour() });
  let http: HttpClient;
  let httpMock: HttpTestingController;

  function setUp(signedIn: boolean): void {
    sessionStorage.clear();
    if (signedIn) {
      sessionStorage.setItem(TOKEN_STORAGE_KEY, token);
    }
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  }

  afterEach(() => httpMock.verify());

  it('should add the bearer token when signed in', () => {
    setUp(true);

    http.get('/api/leave-requests').subscribe();

    const request = httpMock.expectOne('/api/leave-requests');
    expect(request.request.headers.get('Authorization')).toBe(`Bearer ${token}`);
    request.flush([]);
  });

  it('should not add a header when signed out', () => {
    setUp(false);

    http.get('/api/leave-requests').subscribe();

    const request = httpMock.expectOne('/api/leave-requests');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush([]);
  });

  it('should sign out and go to login when the api returns 401', () => {
    setUp(true);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    http.get('/api/leave-requests').subscribe({ error: () => undefined });
    httpMock.expectOne('/api/leave-requests').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { reason: 'expired' } });
  });

  it('should leave a 401 from the login endpoint to the form', () => {
    setUp(false);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate');

    http.post('/api/auth/login', {}).subscribe({ error: () => undefined });
    httpMock.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(navigate).not.toHaveBeenCalled();
  });
});
