import { Injectable, computed, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { LoginRequest, RegisterRequest, User } from './auth.models';

export const TOKEN_STORAGE_KEY = 'lm.accessToken';

@Injectable({ providedIn: 'root' })
export class AuthService {
  readonly token = signal<string | null>(null).asReadonly();
  readonly isAuthenticated = computed(() => false);
  readonly userName = computed<string | null>(() => null);

  login(_request: LoginRequest): Observable<void> {
    throw new Error('Not implemented');
  }

  register(_request: RegisterRequest): Observable<User> {
    throw new Error('Not implemented');
  }

  logout(): void {
    throw new Error('Not implemented');
  }
}
