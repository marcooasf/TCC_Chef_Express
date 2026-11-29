import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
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
import { UserRole } from '../../../core/auth/auth.models';
import { AuthService } from '../../../core/auth/auth.service';
import { AuthFrame } from '../auth-frame/auth-frame';

/** Same limits as the API (User.NameMaxLength, User.EmailMaxLength, AuthValidator). */
export const NAME_MAX = 120;
export const EMAIL_MAX = 254;
export const PASSWORD_MIN = 8;
export const PASSWORD_MAX = 128;
const PASSWORD_PATTERN = /^(?=.*\p{L})(?=.*\d).+$/u;

interface RoleOption {
  value: UserRole;
  icon: string;
  title: string;
  text: string;
}

@Component({
  selector: 'app-register',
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
  templateUrl: './register.html',
  styleUrls: ['../auth-form.scss', './register.scss'],
})
export class Register implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** Query params: `perfil=profissional|cliente` preselects the profile. */
  readonly perfil = input<string>();
  readonly redirect = input<string>();

  protected readonly submitting = signal(false);
  protected readonly error = signal('');
  protected readonly showPassword = signal(false);

  protected readonly roles: RoleOption[] = [
    {
      value: 'Client',
      icon: 'person_search',
      title: 'Quero contratar',
      text: 'Busque profissionais e feche pedidos.',
    },
    {
      value: 'Professional',
      icon: 'skillet',
      title: 'Sou profissional',
      text: 'Divulgue seu trabalho e sua agenda.',
    },
  ];

  protected readonly form = inject(NonNullableFormBuilder).group({
    role: 'Client' as UserRole,
    name: ['', [Validators.required, Validators.maxLength(NAME_MAX)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(EMAIL_MAX)]],
    password: [
      '',
      [
        Validators.required,
        Validators.minLength(PASSWORD_MIN),
        Validators.maxLength(PASSWORD_MAX),
        Validators.pattern(PASSWORD_PATTERN),
      ],
    ],
  });

  private readonly password = toSignal(this.form.controls.password.valueChanges, {
    initialValue: '',
  });
  protected readonly selectedRole = toSignal(this.form.controls.role.valueChanges, {
    initialValue: this.form.controls.role.value,
  });

  /** Live checklist under the password field. */
  protected readonly passwordRules = computed(() => {
    const value = this.password();
    return [
      { label: `Pelo menos ${PASSWORD_MIN} caracteres`, met: value.length >= PASSWORD_MIN },
      { label: 'Letras e números', met: /\p{L}/u.test(value) && /\d/.test(value) },
    ];
  });

  protected readonly nameMax = NAME_MAX;
  protected readonly message = fieldMessage;
  protected readonly nameMessages = {
    required: 'Informe o nome.',
    maxlength: `O nome deve ter no máximo ${NAME_MAX} caracteres.`,
  };
  protected readonly emailMessages = {
    required: 'Informe o e-mail.',
    email: 'Informe um e-mail válido.',
    maxlength: `O e-mail deve ter no máximo ${EMAIL_MAX} caracteres.`,
  };
  protected readonly passwordMessages = {
    required: 'Crie uma senha.',
    minlength: `A senha deve ter pelo menos ${PASSWORD_MIN} caracteres.`,
    maxlength: `A senha deve ter no máximo ${PASSWORD_MAX} caracteres.`,
    pattern: 'A senha deve conter letras e números.',
  };

  ngOnInit(): void {
    const preset = this.perfil()?.toLowerCase();
    if (preset === 'profissional') this.form.controls.role.setValue('Professional');
    if (preset === 'cliente') this.form.controls.role.setValue('Client');
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set('');

    const { role, name, email, password } = this.form.getRawValue();
    this.auth.register({ role, name: name.trim(), email: email.trim(), password }).subscribe({
      next: (user) =>
        void this.router.navigateByUrl(safeRedirect(this.redirect()) ?? homeFor(user.role)),
      error: (err: unknown) => {
        const apiError = toApiError(err);
        if (apiError.code === 'Auth.EmailAlreadyInUse') {
          apiError.fieldErrors['email'] = apiError.message;
        }
        if (!applyServerErrors(this.form, apiError)) this.error.set(apiError.message);
        this.submitting.set(false);
      },
    });
  }
}
