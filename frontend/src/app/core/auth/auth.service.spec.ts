import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthResponse } from './auth.models';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  const response = (expiresAtUtc: string): AuthResponse => ({
    accessToken: 'jwt-token',
    expiresAtUtc,
    user: { id: 'user-1', email: 'demo@expensetracker.dev' },
  });

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('stores the session after a successful login', () => {
    service.login({ email: 'demo@expensetracker.dev', password: 'Demo1234' }).subscribe();

    const request = http.expectOne('/api/auth/login');
    expect(request.request.method).toBe('POST');
    request.flush(response(new Date(Date.now() + 60_000).toISOString()));

    expect(service.isAuthenticated()).toBe(true);
    expect(service.token()).toBe('jwt-token');
    expect(service.user()?.email).toBe('demo@expensetracker.dev');
    expect(localStorage.getItem('expense-tracker.session')).toContain('jwt-token');
  });

  it('clears the session on logout', () => {
    service.login({ email: 'a@b.com', password: 'Password1' }).subscribe();
    http.expectOne('/api/auth/login').flush(response(new Date(Date.now() + 60_000).toISOString()));

    service.logout();

    expect(service.isAuthenticated()).toBe(false);
    expect(service.token()).toBeNull();
    expect(localStorage.getItem('expense-tracker.session')).toBeNull();
  });

  it('treats an expired token as logged out', () => {
    service.login({ email: 'a@b.com', password: 'Password1' }).subscribe();
    http.expectOne('/api/auth/login').flush(response(new Date(Date.now() - 1_000).toISOString()));

    expect(service.isAuthenticated()).toBe(false);
    expect(service.token()).toBeNull();
  });
});
