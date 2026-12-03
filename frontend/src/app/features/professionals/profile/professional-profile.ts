import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCalendarCellClassFunction, MatDatepickerModule } from '@angular/material/datepicker';
import { MatIconModule } from '@angular/material/icon';
import { Title } from '@angular/platform-browser';
import { Router, RouterLink } from '@angular/router';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { ApiError, toApiError } from '../../../core/api/api-error';
import { AuthService } from '../../../core/auth/auth.service';
import { APP_NAME } from '../../../core/config/brand';
import { parseDateOnly, startOfToday, toDateOnly } from '../../../core/dates/date-only';
import { DAY_PERIODS, DayPeriod } from '../../../core/professionals/day-periods';
import { ProfessionalsApi } from '../../../core/professionals/professionals.api';
import { ProfessionalProfile as Profile } from '../../../core/professionals/professionals.models';
import { Avatar } from '../../../shared/avatar/avatar';
import { Stars } from '../../../shared/stars/stars';

type ProfileState =
  | { status: 'loading' }
  | { status: 'error'; error: ApiError }
  | { status: 'done'; profile: Profile };

/** Public profile (task 11): details, free days and the button that starts an order on a chosen day. */
@Component({
  selector: 'app-professional-profile',
  imports: [
    RouterLink,
    Avatar,
    Stars,
    MatButtonModule,
    MatIconModule,
    MatDatepickerModule,
    CurrencyPipe,
    DatePipe,
    DecimalPipe,
  ],
  templateUrl: './professional-profile.html',
  styleUrl: './professional-profile.scss',
})
export class ProfessionalProfile {
  private readonly api = inject(ProfessionalsApi);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly title = inject(Title);

  /** Route param. */
  readonly id = input.required<string>();
  /** Query param: day picked in the search (yyyy-MM-dd). */
  readonly data = input<string>();

  protected readonly today = startOfToday();
  protected readonly user = this.auth.user;

  protected readonly state = toSignal(
    toObservable(this.id).pipe(
      switchMap((id) =>
        this.api.getById(id).pipe(
          map((profile): ProfileState => ({ status: 'done', profile })),
          catchError((error: unknown) =>
            of<ProfileState>({ status: 'error', error: toApiError(error) }),
          ),
          startWith<ProfileState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as ProfileState },
  );

  protected readonly profile = computed(() => {
    const state = this.state();
    return state.status === 'done' ? state.profile : null;
  });

  protected readonly memberSince = computed(() => {
    const since = this.profile()?.memberSince;
    return since ? new Date(since) : null;
  });

  /** Free days (yyyy-MM-dd → free periods), for quick lookups from the calendar. */
  private readonly freeDays = computed(
    () =>
      new Map<string, DayPeriod[]>(
        (this.profile()?.availableDates ?? []).map((d) => [d.date, d.periods]),
      ),
  );
  protected readonly firstFreeDay = computed(() =>
    parseDateOnly(this.profile()?.availableDates[0]?.date),
  );
  protected readonly lastFreeDay = computed(() =>
    parseDateOnly(this.profile()?.availableDates.at(-1)?.date),
  );
  protected readonly selected = signal<Date | null>(null);
  /** Every period, marked free or not on the selected day. */
  protected readonly selectedPeriods = computed(() => {
    const date = this.selected();
    const free = date ? (this.freeDays().get(toDateOnly(date)) ?? []) : [];
    return DAY_PERIODS.map((p) => ({ ...p, free: free.includes(p.value) }));
  });

  protected readonly isFree = (date: Date | null): boolean =>
    !!date && this.freeDays().has(toDateOnly(date));
  protected readonly dayClass: MatCalendarCellClassFunction<Date> = (date, view) =>
    view === 'month' && this.isFree(date) ? 'day-free' : '';

  constructor() {
    effect(() => {
      const profile = this.profile();
      if (!profile) return;
      this.title.setTitle(`${profile.name} · ${APP_NAME}`);
      // Keep the day chosen in the search when the professional is free on it.
      const wanted = parseDateOnly(this.data());
      this.selected.set(wanted && this.isFree(wanted) ? wanted : null);
    });
  }

  protected select(date: Date | null): void {
    if (this.isFree(date)) this.selected.set(date);
  }

  /** Orders are tasks 12–14: this hands the professional and the day to the order screen. */
  protected requestOrder(): void {
    const profile = this.profile();
    const date = this.selected();
    if (!profile || !date) return;

    const target = this.router.createUrlTree(['/pedidos/novo'], {
      queryParams: { profissional: profile.id, data: toDateOnly(date) },
    });
    if (this.user()) {
      void this.router.navigateByUrl(target);
    } else {
      void this.router.navigate(['/entrar'], {
        queryParams: { redirect: this.router.serializeUrl(target) },
      });
    }
  }
}
