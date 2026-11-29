import { Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router, RouterLink } from '@angular/router';
import { toApiError } from '../../../core/api/api-error';
import { applyServerErrors, fieldMessage } from '../../../core/api/form-errors';
import { homeFor, safeRedirect } from '../../../core/auth/auth.navigation';
import { AuthService } from '../../../core/auth/auth.service';
import { AuthFrame } from '../auth-frame/auth-frame';

@Component({
  selector: 'app-login',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    AuthFrame,
  ],
  templateUrl: './login.html',
  styleUrl: '../auth-form.scss',
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** Query params (bound by the router). */
  readonly redirect = input<string>();
  readonly sessao = input<string>();

  protected readonly submitting = signal(false);
  protected readonly error = signal('');
  protected readonly showPassword = signal(false);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected readonly message = fieldMessage;
  protected readonly emailMessages = {
    required: 'Informe o e-mail.',
    email: 'Informe um e-mail válido.',
  };
  protected readonly passwordMessages = { required: 'Informe a senha.' };

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set('');

    this.auth.login(this.form.getRawValue()).subscribe({
      next: (user) =>
        void this.router.navigateByUrl(safeRedirect(this.redirect()) ?? homeFor(user.role)),
      error: (err: unknown) => {
        const apiError = toApiError(err);
        if (!applyServerErrors(this.form, apiError)) this.error.set(apiError.message);
        this.submitting.set(false);
      },
    });
  }
}
