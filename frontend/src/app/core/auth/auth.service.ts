import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { AuthResponse, Credentials, UserDto } from './auth.models';

const STORAGE_KEY = 'expense-tracker.session';

interface Session {
  token: string;
  expiresAtUtc: string;
  user: UserDto;
}

/**
 * Holds the authenticated session in a signal and persists it in localStorage
 * so a page refresh keeps the user logged in until the token expires.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal<Session | null>(this.restore());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.token ?? null);

  isAuthenticated(): boolean {
    const session = this.session();
    if (!session) return false;
    if (new Date(session.expiresAtUtc).getTime() <= Date.now()) {
      this.logout();
      return false;
    }
    return true;
  }

  login(credentials: Credentials): Observable<AuthResponse> {
    return this.http.post<AuthResponse>('/api/auth/login', credentials).pipe(
      tap((response) => this.store({
        token: response.accessToken,
        expiresAtUtc: response.expiresAtUtc,
        user: response.user,
      })),
    );
  }

  register(credentials: Credentials): Observable<UserDto> {
    return this.http.post<UserDto>('/api/auth/register', credentials);
  }

  logout(): void {
    this.session.set(null);
    localStorage.removeItem(STORAGE_KEY);
  }

  private store(session: Session): void {
    this.session.set(session);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  }

  private restore(): Session | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      return raw ? (JSON.parse(raw) as Session) : null;
    } catch {
      return null;
    }
  }
}
