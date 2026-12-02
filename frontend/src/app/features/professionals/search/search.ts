import { Component, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, combineLatest, map, of, startWith, Subject, switchMap } from 'rxjs';
import { toApiError } from '../../../core/api/api-error';
import { STATES } from '../../../core/config/states';
import { startOfToday, toDateOnly } from '../../../core/dates/date-only';
import { DAY_PERIODS, DayPeriod } from '../../../core/professionals/day-periods';
import { ProfessionalsApi } from '../../../core/professionals/professionals.api';
import {
  PagedResult,
  ProfessionalCard as Card,
} from '../../../core/professionals/professionals.models';
import {
  DEFAULT_RADIUS_KM,
  fromQueryParams,
  NearPoint,
  RADIUS_OPTIONS,
  SearchFilters,
  toApiParams,
  toQueryParams,
} from '../../../core/professionals/search-filters';
import { MoneyInput } from '../../../shared/money-input/money-input';
import { ProfessionalCard } from '../card/professional-card';

type SearchState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'done'; result: PagedResult<Card> };

/** Search screen (task 10). The URL holds the filters, so results can be shared and survive a reload. */
@Component({
  selector: 'app-search',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatSelectModule,
    MoneyInput,
    ProfessionalCard,
  ],
  templateUrl: './search.html',
  styleUrl: './search.scss',
})
export class Search {
  private readonly api = inject(ProfessionalsApi);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly states = STATES;
  protected readonly radiusOptions = RADIUS_OPTIONS;
  protected readonly periods = DAY_PERIODS;
  protected readonly today = startOfToday();
  protected readonly skeletons = Array.from({ length: 6 }, (_, i) => i);
  protected readonly skills = toSignal(this.api.skills(), { initialValue: [] });

  private readonly filters$ = this.route.queryParamMap.pipe(map(fromQueryParams));
  protected readonly filters = toSignal(this.filters$, { requireSync: true });
  private readonly retry$ = new Subject<void>();
  protected readonly state = toSignal(
    combineLatest([this.filters$, this.retry$.pipe(startWith(undefined))]).pipe(
      switchMap(([filters]) =>
        this.api.search(toApiParams(filters)).pipe(
          map((result): SearchState => ({ status: 'done', result })),
          catchError((error: unknown) =>
            of<SearchState>({ status: 'error', message: toApiError(error).message }),
          ),
          startWith<SearchState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as SearchState },
  );

  protected readonly form = inject(NonNullableFormBuilder).group({
    skillId: null as number | null,
    state: null as string | null,
    city: '',
    date: null as Date | null,
    period: null as DayPeriod | null,
    maxPrice: null as number | null,
  });
  protected readonly near = signal<NearPoint | null>(null);
  protected readonly locating = signal(false);
  protected readonly locationError = signal('');

  protected readonly selectedDate = computed(() => {
    const date = this.filters().date;
    return date ? toDateOnly(date) : null;
  });
  protected readonly hasFilters = computed(() => {
    const f = this.filters();
    return !!(f.skillId || f.state || f.city || f.date || f.period || f.maxPrice || f.near);
  });

  constructor() {
    // Keep the form in sync with the URL (back/forward buttons, shared links).
    effect(() => {
      const f = this.filters();
      this.form.reset(
        {
          skillId: f.skillId,
          state: f.state,
          city: f.city ?? '',
          date: f.date,
          period: f.period,
          maxPrice: f.maxPrice,
        },
        { emitEvent: false },
      );
      this.near.set(f.near);
    });
  }

  protected apply(): void {
    this.navigate({ ...this.form.getRawValue(), near: this.near(), page: 1 });
  }

  protected retry(): void {
    this.retry$.next();
  }

  protected clear(): void {
    this.locationError.set('');
    void this.router.navigate([], { relativeTo: this.route });
  }

  protected goToPage(page: number): void {
    this.navigate({ ...this.filters(), page });
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  protected useMyLocation(): void {
    if (!('geolocation' in navigator)) {
      this.locationError.set('Seu navegador não informa a localização. Use a cidade e a UF.');
      return;
    }
    this.locating.set(true);
    this.locationError.set('');
    navigator.geolocation.getCurrentPosition(
      ({ coords }) => {
        this.locating.set(false);
        // 3 decimals (~110 m) is plenty for "near me" and avoids sending an exact position.
        const round = (n: number) => Math.round(n * 1000) / 1000;
        this.near.set({
          latitude: round(coords.latitude),
          longitude: round(coords.longitude),
          radiusKm: this.near()?.radiusKm ?? DEFAULT_RADIUS_KM,
        });
        this.apply();
      },
      () => {
        this.locating.set(false);
        this.locationError.set(
          'Não foi possível obter sua localização. Permita o acesso no navegador ou use a cidade e a UF.',
        );
      },
      { enableHighAccuracy: false, timeout: 10000, maximumAge: 600000 },
    );
  }

  protected setRadius(radiusKm: number): void {
    const near = this.near();
    if (!near) return;
    this.near.set({ ...near, radiusKm });
    this.apply();
  }

  protected clearNear(): void {
    this.near.set(null);
    this.apply();
  }

  private navigate(filters: SearchFilters): void {
    void this.router.navigate([], { relativeTo: this.route, queryParams: toQueryParams(filters) });
  }
}
