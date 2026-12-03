import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import {
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { RouterLink } from '@angular/router';
import { catchError, fromEvent, interval, Observable, of } from 'rxjs';
import { toApiError } from '../../../core/api/api-error';
import { applyServerErrors, fieldMessage } from '../../../core/api/form-errors';
import { AuthService } from '../../../core/auth/auth.service';
import { parseDateOnly } from '../../../core/dates/date-only';
import { feeFor, serviceModeLabel, serviceTypeLabel } from '../../../core/orders/order-labels';
import { OrdersApi } from '../../../core/orders/orders.api';
import { Order, OrderAction, OrderMessage } from '../../../core/orders/orders.models';
import { periodOption } from '../../../core/professionals/day-periods';
import { MoneyInput } from '../../../shared/money-input/money-input';
import { Avatar } from '../../../shared/avatar/avatar';
import { StatusChip } from '../status-chip/status-chip';
import { Stars } from '../../../shared/stars/stars';

/** The order and the conversation are fetched again every 15 s while the screen is open (no WebSocket). */
export const POLL_MS = 15_000;
/** Same limits as the API (Order, OrderProposal, OrderMessage). */
const TEXT_MAX = 2000;
const REASON_MAX = 500;
const NOT_BLANK = /\S/;

/** 4 or 4.5, not 4.3 (same as the API). */
function halfHours(control: AbstractControl<number | null>): ValidationErrors | null {
  const value = control.value;
  return value == null || Number.isInteger(value * 2) ? null : { halfHours: true };
}

type CloseKind = 'Decline' | 'Cancel';

/**
 * The order screen (task 14): details, proposal, conversation and the buttons the logged-in user can use now
 * (the API's "actions"). Each side sees only their own fee. Paying (simulated) is task 15.
 */
@Component({
  selector: 'app-order-detail',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    CurrencyPipe,
    DatePipe,
    DecimalPipe,
    Avatar,
    MoneyInput,
    StatusChip,
    Stars,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './order-detail.html',
  styleUrl: './order-detail.scss',
})
export class OrderDetail {
  private readonly api = inject(OrdersApi);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  /** Route param. */
  readonly id = input.required<string>();

  protected readonly order = signal<Order | null>(null);
  protected readonly messages = signal<OrderMessage[]>([]);
  protected readonly loadError = signal('');
  protected readonly notFound = signal(false);

  protected readonly busy = signal(false);
  protected readonly actionError = signal('');
  protected readonly confirming = signal<CloseKind | null>(null);
  /** Task 16: the client's rating (1 to 5) and comment, before sending. */
  protected readonly rating = signal(0);
  protected readonly reviewComment = new FormControl('', {
    nonNullable: true,
    validators: Validators.maxLength(1000),
  });
  /** The client opened the payment confirmation (task 15). */
  protected readonly confirmingPayment = signal(false);
  protected readonly reason = new FormControl('', {
    nonNullable: true,
    validators: Validators.maxLength(REASON_MAX),
  });

  /** My side of the fee, for the proposal preview (the professional's, when a professional opens it). */
  protected readonly fee = toSignal(this.api.serviceFee().pipe(catchError(() => of(null))), {
    initialValue: null,
  });

  protected readonly proposalForm = inject(NonNullableFormBuilder).group({
    hours: [
      null as number | null,
      [Validators.required, Validators.min(0.5), Validators.max(24), halfHours],
    ],
    ingredients: [
      '',
      [Validators.required, Validators.pattern(NOT_BLANK), Validators.maxLength(TEXT_MAX)],
    ],
    hourlyRate: [null as number | null, Validators.required],
    ingredientsCost: [null as number | null],
  });
  private readonly proposalValue = toSignal(this.proposalForm.valueChanges, {
    initialValue: this.proposalForm.getRawValue(),
  });

  /** "Leva tudo": the professional buys the ingredients, so their cost goes into the price. */
  protected readonly bringsIngredients = computed(
    () => this.order()?.serviceMode === 'FullService',
  );

  /**
   * Live preview while the professional types: hours × hourly rate (+ ingredients) = price, the fee and what they
   * receive. Same math as the API (OrderProposal.PriceFor).
   */
  protected readonly preview = computed(() => {
    const { hours, hourlyRate, ingredientsCost } = this.proposalValue();
    const fee = this.fee();
    if (!hours || !hourlyRate || !fee) return null;
    const labor = Math.round(hours * hourlyRate * 100) / 100;
    const ingredients = this.bringsIngredients() ? (ingredientsCost ?? 0) : 0;
    const price = Math.round((labor + ingredients) * 100) / 100;
    const value = feeFor(price, fee);
    return {
      hours,
      hourlyRate,
      labor,
      ingredients,
      price,
      fee: value,
      net: price - value,
      tooLow: price <= fee.minimum,
      minimum: fee.minimum,
    };
  });

  protected readonly messageText = new FormControl('', {
    nonNullable: true,
    validators: Validators.maxLength(TEXT_MAX),
  });
  protected readonly sending = signal(false);
  protected readonly messageError = signal('');

  protected readonly me = computed(() => this.auth.user()?.id ?? '');
  protected readonly isClient = computed(() => this.order()?.viewerRole === 'Client');
  protected readonly day = computed(() => parseDateOnly(this.order()?.date));
  /** The last proposal: the one waiting for an answer, or the accepted one. */
  protected readonly current = computed(() => this.order()?.proposals.at(-1) ?? null);
  protected readonly previous = computed(
    () => this.order()?.proposals.slice(0, -1).reverse() ?? [],
  );
  /** The other person: the professional for the client, and the client for the professional. */
  protected readonly counterpart = computed(() => {
    const order = this.order();
    if (!order) return null;
    return order.viewerRole === 'Client'
      ? { name: order.professional.name, photoUrl: order.professional.photoUrl }
      : { name: order.client.name, photoUrl: null };
  });

  protected readonly message = fieldMessage;
  protected readonly proposalMessages = {
    hours: {
      required: 'Informe as horas de trabalho.',
      min: 'As horas devem ser de 0,5 a 24, em meias horas (por exemplo, 4 ou 4,5).',
      max: 'As horas devem ser de 0,5 a 24, em meias horas (por exemplo, 4 ou 4,5).',
      halfHours: 'As horas devem ser de 0,5 a 24, em meias horas (por exemplo, 4 ou 4,5).',
    },
    ingredients: {
      required: 'Conte o que está incluído (ingredientes e utensílios).',
      pattern: 'Conte o que está incluído (ingredientes e utensílios).',
      maxlength: `O texto deve ter no máximo ${TEXT_MAX} caracteres.`,
    },
    hourlyRate: { required: 'Informe o valor da hora.' },
  };
  protected readonly textMax = TEXT_MAX;
  protected readonly typeLabel = serviceTypeLabel;
  protected readonly modeLabel = serviceModeLabel;
  protected readonly periodLabel = (o: Order) => periodOption(o.period).label;

  constructor() {
    effect(() => {
      const id = this.id();
      untracked(() => this.load(id));
    });

    // The proposal form starts from the profile's hourly rate (the professional can adjust it).
    effect(() => {
      const rate = this.order()?.professional.hourlyRate;
      const control = this.proposalForm.controls.hourlyRate;
      if (rate && control.value == null) untracked(() => control.setValue(rate));
    });

    // Polling: no WebSocket in the MVP. Skipped while the tab is hidden; refreshed when it shows again.
    interval(POLL_MS)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        if (!document.hidden) this.refresh();
      });
    fromEvent(document, 'visibilitychange')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        if (!document.hidden) this.refresh();
      });
  }

  protected can(action: OrderAction): boolean {
    return this.order()?.actions.includes(action) ?? false;
  }

  protected authorName(message: OrderMessage): string {
    const order = this.order();
    if (!order) return '';
    return message.authorId === order.client.id ? order.client.name : order.professional.name;
  }

  protected load(id = this.id()): void {
    this.loadError.set('');
    this.notFound.set(false);
    this.api.get(id).subscribe({
      next: (order) => this.order.set(order),
      error: (err: unknown) => {
        const apiError = toApiError(err);
        if (apiError.status === 404) this.notFound.set(true);
        else this.loadError.set(apiError.message);
      },
    });
    this.loadMessages(id);
  }

  /** Quiet reload: keeps what is on the screen when it fails. */
  protected refresh(): void {
    if (!this.order()) return;
    const id = this.id();
    this.api.get(id).subscribe({ next: (order) => this.order.set(order), error: () => undefined });
    this.loadMessages(id);
  }

  protected acceptProposal(): void {
    this.run(this.api.acceptProposal(this.id()));
  }

  protected rejectProposal(): void {
    this.run(this.api.rejectProposal(this.id()));
  }

  protected sendProposal(): void {
    if (this.proposalForm.invalid || this.preview()?.tooLow) {
      this.proposalForm.markAllAsTouched();
      return;
    }
    const value = this.proposalForm.getRawValue();
    const request = {
      ...value,
      ingredients: value.ingredients.trim(),
      ingredientsCost: this.bringsIngredients() ? (value.ingredientsCost ?? 0) : null,
    };
    this.run(
      this.api.sendProposal(this.id(), request),
      () => this.proposalForm.reset(),
      (apiError) => applyServerErrors(this.proposalForm, apiError),
    );
  }

  /** Task 15: simulated payment. Books the order's period; a 409 means it is no longer free (or already paid). */
  protected pay(): void {
    this.run(this.api.pay(this.id()), () => this.confirmingPayment.set(false));
  }

  protected markDelivered(): void {
    this.run(this.api.markDelivered(this.id()));
  }

  protected complete(): void {
    this.run(this.api.complete(this.id()));
  }

  protected sendReview(): void {
    if (this.rating() < 1 || this.reviewComment.invalid) return;
    const comment = this.reviewComment.value.trim() || null;
    this.run(this.api.review(this.id(), this.rating(), comment), () => this.reviewComment.reset());
  }

  protected confirmClose(kind: CloseKind): void {
    this.reason.reset();
    this.actionError.set('');
    this.confirming.set(kind);
  }

  protected closeOrder(): void {
    const kind = this.confirming();
    if (!kind || this.reason.invalid) return;
    const reason = this.reason.value.trim() || null;
    const request =
      kind === 'Decline' ? this.api.decline(this.id(), reason) : this.api.cancel(this.id(), reason);
    this.run(request, () => this.confirming.set(null));
  }

  protected sendMessage(): void {
    const text = this.messageText.value.trim();
    if (!text || this.messageText.invalid || this.sending()) return;
    this.sending.set(true);
    this.messageError.set('');
    this.api.sendMessage(this.id(), text).subscribe({
      next: (message) => {
        this.messages.update((list) => [...list, message]);
        this.messageText.reset();
        this.sending.set(false);
      },
      error: (err: unknown) => {
        const apiError = toApiError(err);
        this.messageError.set(apiError.fieldErrors['text'] ?? apiError.message);
        this.sending.set(false);
        if (apiError.status === 409) this.refresh();
      },
    });
  }

  /** Runs an action on the order; the answer is the updated order. A 409 means it changed meanwhile: reload. */
  private run(
    request: Observable<Order>,
    onSuccess?: () => void,
    onFieldErrors?: (error: ReturnType<typeof toApiError>) => boolean,
  ): void {
    this.busy.set(true);
    this.actionError.set('');
    request.subscribe({
      next: (order) => {
        this.order.set(order);
        this.busy.set(false);
        onSuccess?.();
      },
      error: (err: unknown) => {
        const apiError = toApiError(err);
        if (!onFieldErrors?.(apiError)) this.actionError.set(apiError.message);
        this.busy.set(false);
        if (apiError.status === 409) this.refresh();
      },
    });
  }

  private loadMessages(id: string): void {
    this.api
      .messages(id)
      .subscribe({ next: (list) => this.messages.set(list), error: () => undefined });
  }
}
