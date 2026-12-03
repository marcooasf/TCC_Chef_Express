import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { catchError, map, of, startWith, Subject, switchMap } from 'rxjs';
import { toApiError } from '../../../core/api/api-error';
import { AuthService } from '../../../core/auth/auth.service';
import { parseDateOnly } from '../../../core/dates/date-only';
import { isEnded, serviceTypeLabel } from '../../../core/orders/order-labels';
import { OrdersApi } from '../../../core/orders/orders.api';
import { OrderSummary } from '../../../core/orders/orders.models';
import { periodOption } from '../../../core/professionals/day-periods';
import { Avatar } from '../../../shared/avatar/avatar';
import { StatusChip } from '../status-chip/status-chip';

type ListState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'done'; orders: OrderSummary[] };

/** "Meus pedidos" (task 14): the orders of the logged-in client or professional, split in two tabs. */
@Component({
  selector: 'app-my-orders',
  imports: [
    DatePipe,
    RouterLink,
    Avatar,
    StatusChip,
    MatButtonModule,
    MatButtonToggleModule,
    MatIconModule,
  ],
  templateUrl: './my-orders.html',
  styleUrl: './my-orders.scss',
})
export class MyOrders {
  private readonly api = inject(OrdersApi);
  private readonly auth = inject(AuthService);

  protected readonly isProfessional = computed(() => this.auth.user()?.role === 'Professional');
  private readonly retry$ = new Subject<void>();
  protected readonly state = toSignal(
    this.retry$.pipe(
      startWith(undefined),
      switchMap(() =>
        this.api.list().pipe(
          map((orders): ListState => ({ status: 'done', orders })),
          catchError((error: unknown) =>
            of<ListState>({ status: 'error', message: toApiError(error).message }),
          ),
          startWith<ListState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as ListState },
  );

  protected readonly tab = signal<'open' | 'ended'>('open');

  private readonly all = computed(() => {
    const state = this.state();
    return state.status === 'done' ? state.orders : [];
  });
  protected readonly open = computed(() =>
    this.all().filter((o) => !isEnded(o.status, o.isExpired)),
  );
  protected readonly ended = computed(() =>
    this.all().filter((o) => isEnded(o.status, o.isExpired)),
  );
  protected readonly shown = computed(() => (this.tab() === 'open' ? this.open() : this.ended()));

  protected readonly typeLabel = serviceTypeLabel;
  protected readonly periodLabel = (o: OrderSummary) => periodOption(o.period).label;
  protected readonly day = (o: OrderSummary) => parseDateOnly(o.date);

  protected retry(): void {
    this.retry$.next();
  }
}
