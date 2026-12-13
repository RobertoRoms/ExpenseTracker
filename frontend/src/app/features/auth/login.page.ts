import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { switchMap } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { errorMessage } from '../../core/http/error-message';

type Mode = 'login' | 'register';

export const DEMO_CREDENTIALS = { email: 'demo@expensetracker.dev', password: 'Demo1234' } as const;

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule],
  templateUrl: './login.page.html',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly mode = signal<Mode>('login');
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly demo = DEMO_CREDENTIALS;

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });

  protected switchMode(mode: Mode): void {
    this.mode.set(mode);
    this.error.set(null);
  }

  protected useDemoAccount(): void {
    this.switchMode('login');
    this.form.setValue({ ...DEMO_CREDENTIALS });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const credentials = this.form.getRawValue();
    // Registering logs the new user in right away.
    const request$ =
      this.mode() === 'login'
        ? this.auth.login(credentials)
        : this.auth.register(credentials).pipe(switchMap(() => this.auth.login(credentials)));

    this.busy.set(true);
    this.error.set(null);
    request$.subscribe({
      next: () => void this.router.navigate(['/expenses']),
      error: (err: unknown) => {
        this.error.set(errorMessage(err));
        this.busy.set(false);
      },
    });
  }

  protected showError(control: 'email' | 'password', error: string): boolean {
    const field = this.form.controls[control];
    return field.touched && field.hasError(error);
  }
}
