import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { fakeJwt, inOneHour } from '../../../testing/fake-jwt';
import { authGuard } from './auth.guard';
import { TOKEN_STORAGE_KEY } from './auth.service';

describe('authGuard', () => {
  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideRouter([])] });
  });

  const runGuard = () =>
    TestBed.runInInjectionContext(() => authGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot));

  it('should allow a signed-in user', () => {
    sessionStorage.setItem(TOKEN_STORAGE_KEY, fakeJwt({ exp: inOneHour() }));

    expect(runGuard()).toBe(true);
  });

  it('should redirect an anonymous user to login', () => {
    const result = runGuard();

    expect(result).toBeInstanceOf(UrlTree);
    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/login');
  });
});
