import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { fakeJwt, inOneHour, oneHourAgo } from '../../../testing/fake-jwt';
import { AuthService, TOKEN_STORAGE_KEY } from './auth.service';

describe('AuthService', () => {
  let httpMock: HttpTestingController;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should store the token and authenticate after login', () => {
    const service = TestBed.inject(AuthService);
    const token = fakeJwt({ name: 'Alex Morgan', exp: inOneHour() });

    service.login({ email: 'alex@leavemanagement.dev', password: 'Demo123!' }).subscribe();
    const request = httpMock.expectOne({ method: 'POST', url: '/api/auth/login' });
    request.flush({ accessToken: token });

    expect(request.request.body).toEqual({ email: 'alex@leavemanagement.dev', password: 'Demo123!' });
    expect(service.isAuthenticated()).toBe(true);
    expect(service.token()).toBe(token);
    expect(service.userName()).toBe('Alex Morgan');
    expect(sessionStorage.getItem(TOKEN_STORAGE_KEY)).toBe(token);
  });

  it('should restore a valid token from session storage', () => {
    const token = fakeJwt({ exp: inOneHour() });
    sessionStorage.setItem(TOKEN_STORAGE_KEY, token);

    const service = TestBed.inject(AuthService);

    expect(service.isAuthenticated()).toBe(true);
    expect(service.token()).toBe(token);
  });

  it('should discard an expired token from session storage', () => {
    sessionStorage.setItem(TOKEN_STORAGE_KEY, fakeJwt({ exp: oneHourAgo() }));

    const service = TestBed.inject(AuthService);

    expect(service.isAuthenticated()).toBe(false);
    expect(sessionStorage.getItem(TOKEN_STORAGE_KEY)).toBeNull();
  });

  it('should clear the session on logout', () => {
    sessionStorage.setItem(TOKEN_STORAGE_KEY, fakeJwt({ exp: inOneHour() }));
    const service = TestBed.inject(AuthService);

    service.logout();

    expect(service.isAuthenticated()).toBe(false);
    expect(sessionStorage.getItem(TOKEN_STORAGE_KEY)).toBeNull();
  });

  it('should post the registration data', () => {
    const service = TestBed.inject(AuthService);
    const body = { fullName: 'New User', email: 'new@test.dev', password: 'Password1!' };
    let created: unknown;

    service.register(body).subscribe((user) => (created = user));
    const request = httpMock.expectOne({ method: 'POST', url: '/api/auth/register' });
    request.flush({ id: '1', fullName: 'New User', email: 'new@test.dev' });

    expect(request.request.body).toEqual(body);
    expect(created).toEqual({ id: '1', fullName: 'New User', email: 'new@test.dev' });
  });
});
