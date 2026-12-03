import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, map, tap } from 'rxjs';
import { AuthResponse, LoginRequest, RegisterRequest, User } from './auth.models';
import { decodeJwtPayload, isExpired } from './jwt';

export const TOKEN_STORAGE_KEY = 'lm.accessToken';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  // Source of truth. sessionStorage only lets the session survive a page reload (ADR-004).
  private readonly _token = signal<string | null>(readStoredToken());

  readonly token = this._token.asReadonly();
  readonly isAuthenticated = computed(() => this._token() !== null);
  readonly userName = computed(() => {
    const token = this._token();
    if (token === null) {
      return null;
    }
    const payload = decodeJwtPayload(token);
    return payload?.name ?? payload?.email ?? null;
  });

  login(request: LoginRequest): Observable<void> {
    return this.http.post<AuthResponse>('/api/auth/login', request).pipe(
      tap((response) => this.storeToken(response.accessToken)),
      map(() => undefined),
    );
  }

  register(request: RegisterRequest): Observable<User> {
    return this.http.post<User>('/api/auth/register', request);
  }

  logout(): void {
    sessionStorage.removeItem(TOKEN_STORAGE_KEY);
    this._token.set(null);
  }

  private storeToken(token: string): void {
    sessionStorage.setItem(TOKEN_STORAGE_KEY, token);
    this._token.set(token);
  }
}

function readStoredToken(): string | null {
  const token = sessionStorage.getItem(TOKEN_STORAGE_KEY);
  if (token === null) {
    return null;
  }
  if (isExpired(token)) {
    sessionStorage.removeItem(TOKEN_STORAGE_KEY);
    return null;
  }
  return token;
}
