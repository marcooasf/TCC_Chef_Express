import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router, RouterLink } from '@angular/router';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { toApiError } from '../../../core/api/api-error';
import { applyServerErrors, fieldMessage } from '../../../core/api/form-errors';
import { parseDateOnly } from '../../../core/dates/date-only';
import { SERVICE_MODES, SERVICE_TYPES } from '../../../core/orders/order-labels';
import { OrdersApi } from '../../../core/orders/orders.api';
import { ServiceMode, ServiceType } from '../../../core/orders/orders.models';
import { DAY_PERIODS, DayPeriod } from '../../../core/professionals/day-periods';
import { ProfessionalsApi } from '../../../core/professionals/professionals.api';
import { ProfessionalProfile } from '../../../core/professionals/professionals.models';
import { Avatar } from '../../../shared/avatar/avatar';

/** Same limits as the API (Order). */
export const MAX_GUESTS = 500;
export const DESCRIPTION_MAX = 2000;
const NOT_BLANK = /\S/;

type ProfileState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'done'; profile: ProfessionalProfile };

/**
 * New order (task 14, story 5). Opened from the public profile with ?profissional=<profile id>&data=<yyyy-MM-dd>.
 * Only the periods still free on that day can be chosen.
 */
@Component({
  selector: 'app-new-order',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    CurrencyPipe,
    DatePipe,
    Avatar,
    MatButtonModule,
    MatButtonToggleModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './new-order.html',
  styleUrl: './new-order.scss',
})
export class NewOrder {
  private readonly orders = inject(OrdersApi);
  private readonly professionals = inject(ProfessionalsApi);
  private readonly router = inject(Router);

  /** Query params set by the public profile. */
  readonly profissional = input<string>();
  readonly data = input<string>();

  protected readonly serviceTypes = SERVICE_TYPES;
  protected readonly serviceModes = SERVICE_MODES;
  protected readonly date = computed(() => parseDateOnly(this.data()));

  protected readonly state = toSignal(
    toObservable(this.profissional).pipe(
      switchMap((id) =>
        id
          ? this.professionals.getById(id).pipe(
              map((profile): ProfileState => ({ status: 'done', profile })),
              catchError((error: unknown) =>
                of<ProfileState>({ status: 'error', message: toApiError(error).message }),
              ),
              startWith<ProfileState>({ status: 'loading' }),
            )
          : of<ProfileState>({ status: 'error', message: 'Escolha um profissional na busca.' }),
      ),
    ),
    { initialValue: { status: 'loading' } as ProfileState },
  );

  protected readonly profile = computed(() => {
    const state = this.state();
    return state.status === 'done' ? state.profile : null;
  });

  /** Periods still free on the chosen day (the public profile only lists free ones). */
  protected readonly freePeriods = computed(() => {
    const free = this.profile()?.availableDates.find((d) => d.date === this.data())?.periods ?? [];
    return DAY_PERIODS.filter((p) => free.includes(p.value));
  });

  protected readonly form = inject(NonNullableFormBuilder).group({
    period: [null as DayPeriod | null, Validators.required],
    serviceType: [null as ServiceType | null, Validators.required],
    serviceMode: [null as ServiceMode | null, Validators.required],
    guestCount: [
      null as number | null,
      [Validators.required, Validators.min(1), Validators.max(MAX_GUESTS)],
    ],
    description: [
      '',
      [Validators.required, Validators.pattern(NOT_BLANK), Validators.maxLength(DESCRIPTION_MAX)],
    ],
  });

  protected readonly submitting = signal(false);
  protected readonly error = signal('');

  protected readonly message = fieldMessage;
  protected readonly descriptionMax = DESCRIPTION_MAX;
  protected readonly messages = {
    period: { required: 'Escolha o período.' },
    serviceType: { required: 'Escolha o tipo de serviço.' },
    serviceMode: { required: 'Escolha a modalidade.' },
    guestCount: {
      required: 'Informe quantas pessoas.',
      min: `O número de pessoas deve ser de 1 a ${MAX_GUESTS}.`,
      max: `O número de pessoas deve ser de 1 a ${MAX_GUESTS}.`,
    },
    description: {
      required: 'Conte o que você precisa: o tipo de comida, restrições e detalhes do evento.',
      pattern: 'Conte o que você precisa: o tipo de comida, restrições e detalhes do evento.',
      maxlength: `A descrição deve ter no máximo ${DESCRIPTION_MAX} caracteres.`,
    },
  };

  constructor() {
    // With a single free period, it comes chosen.
    effect(() => {
      const free = this.freePeriods();
      if (free.length === 1 && !this.form.controls.period.value)
        this.form.controls.period.setValue(free[0].value);
    });
  }

  protected submit(): void {
    const profile = this.profile();
    const date = this.data();
    if (!profile || !date) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set('');

    const value = this.form.getRawValue();
    this.orders
      .create({ professionalId: profile.id, date, ...value, description: value.description.trim() })
      .subscribe({
        next: (order) => void this.router.navigate(['/pedidos', order.id]),
        error: (err: unknown) => {
          const apiError = toApiError(err);
          if (!applyServerErrors(this.form, apiError)) this.error.set(apiError.message);
          this.submitting.set(false);
        },
      });
  }
}
