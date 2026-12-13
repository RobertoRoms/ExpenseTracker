import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => backend.verify());

  function logIn(): void {
    auth.login({ email: 'a@b.com', password: 'Password1' }).subscribe();
    backend.expectOne('/api/auth/login').flush({
      accessToken: 'jwt-token',
      expiresAtUtc: new Date(Date.now() + 60_000).toISOString(),
      user: { id: '1', email: 'a@b.com' },
    });
  }

  it('does not add an Authorization header when logged out', () => {
    http.get('/api/expenses').subscribe();

    const request = backend.expectOne('/api/expenses');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush([]);
  });

  it('adds the bearer token when logged in', () => {
    logIn();

    http.get('/api/expenses').subscribe();

    const request = backend.expectOne('/api/expenses');
    expect(request.request.headers.get('Authorization')).toBe('Bearer jwt-token');
    request.flush([]);
  });

  it('logs out and redirects to /login when the API answers 401', () => {
    logIn();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    http.get('/api/expenses').subscribe({ error: () => undefined });
    backend.expectOne('/api/expenses').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.token()).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });
});
