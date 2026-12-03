import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import {
  MatCalendar,
  MatCalendarCellClassFunction,
  MatDatepickerModule,
} from '@angular/material/datepicker';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Observable } from 'rxjs';
import { toApiError } from '../../../../core/api/api-error';
import { addMonths, startOfToday, toDateOnly } from '../../../../core/dates/date-only';
import { DAY_PERIODS, DayPeriod } from '../../../../core/professionals/day-periods';
import { MyProfileApi } from '../../../../core/professionals/my-profile.api';
import { AGENDA_MONTHS_AHEAD, AgendaDay } from '../../../../core/professionals/my-profile.models';

/** Agenda of free days (task 8, story 3). Each day is saved on its own, like the API (task 7). */
@Component({
  selector: 'app-my-agenda',
  imports: [
    DatePipe,
    MatButtonModule,
    MatButtonToggleModule,
    MatDatepickerModule,
    MatIconModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './my-agenda.html',
  styleUrl: './my-agenda.scss',
})
export class MyAgenda {
  private readonly api = inject(MyProfileApi);
  private readonly calendar = viewChild(MatCalendar);

  protected readonly periods = DAY_PERIODS;
  protected readonly today = startOfToday();
  protected readonly lastDay = addMonths(this.today, AGENDA_MONTHS_AHEAD);

  /** Agenda days by date (yyyy-MM-dd), as the API returned them. */
  protected readonly days = signal(new Map<string, AgendaDay>());
  protected readonly loadError = signal('');
  protected readonly loaded = signal(false);

  protected readonly selected = signal<Date | null>(null);
  /** Periods ticked in the panel for the selected day. */
  protected readonly chosen = signal<DayPeriod[]>([]);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly done = signal('');

  /** The selected day as the API has it, or null when it is not in the agenda. */
  protected readonly selectedDay = computed(() => {
    const date = this.selected();
    return date ? (this.days().get(toDateOnly(date)) ?? null) : null;
  });

  /** Periods of the selected day already paid for (locked in the panel). */
  protected readonly selectedBooked = computed(() => this.selectedDay()?.bookedPeriods ?? []);

  /** Every offered period of the selected day is booked. */
  protected readonly selectedFullyBooked = computed(() => {
    const day = this.selectedDay();
    return !!day && freePeriods(day).length === 0;
  });

  /** The search only shows professionals with at least one free (not booked) period. */
  protected readonly hasFreeDay = computed(() =>
    [...this.days().values()].some((d) => freePeriods(d).length > 0),
  );

  /** Nothing to save when no period is ticked, or when the periods did not change. */
  protected readonly canSave = computed(() => {
    const chosen = this.chosen();
    const current = this.selectedDay()?.periods ?? [];
    return chosen.length > 0 && !sameItems(chosen, current);
  });

  protected readonly dayClass: MatCalendarCellClassFunction<Date> = (date, view) => {
    if (view !== 'month') return '';
    const day = this.days().get(toDateOnly(date));
    if (!day) return '';
    if (freePeriods(day).length === 0) return 'day-booked';
    return day.bookedPeriods.length > 0 ? 'day-free day-partly-booked' : 'day-free';
  };

  protected isBooked(period: DayPeriod): boolean {
    return this.selectedBooked().includes(period);
  }

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set('');
    this.api.agenda().subscribe({
      next: (days) => {
        this.days.set(new Map(days.map((d) => [d.date, d])));
        this.loaded.set(true);
        this.refreshCalendar();
      },
      error: (err: unknown) => this.loadError.set(toApiError(err).message),
    });
  }

  protected select(date: Date | null): void {
    this.selected.set(date);
    this.error.set('');
    this.done.set('');
    // A new day starts with nothing ticked: the professional picks the periods.
    const day = date ? this.days().get(toDateOnly(date)) : undefined;
    this.chosen.set(day ? [...day.periods] : []);
  }

  protected save(): void {
    const date = this.selected();
    if (!date || !this.canSave()) return;
    // The toggle group returns them in click order; the API and the screen use day order.
    // Booked periods always go too (their toggles are locked, but the API expects the whole list).
    const wanted = [...this.chosen(), ...this.selectedBooked()];
    const periods = DAY_PERIODS.map((p) => p.value).filter((p) => wanted.includes(p));
    this.run(this.api.setDay(toDateOnly(date), periods), (day) => {
      this.update((days) => days.set(day.date, day));
      this.chosen.set([...day.periods]);
      this.done.set('Dia salvo.');
    });
  }

  protected remove(): void {
    const date = this.selected();
    if (!date || !this.selectedDay() || this.selectedBooked().length > 0) return;
    this.run(this.api.removeDay(toDateOnly(date)), () => {
      this.update((days) => days.delete(toDateOnly(date)));
      this.chosen.set([]);
      this.done.set('Dia tirado da agenda.');
    });
  }

  /** Runs a change and shows the API's message when it fails. */
  private run<T>(request: Observable<T>, onSuccess: (value: T) => void): void {
    this.busy.set(true);
    this.error.set('');
    this.done.set('');
    request.subscribe({
      next: (value) => {
        onSuccess(value);
        this.busy.set(false);
      },
      error: (err: unknown) => {
        const apiError = toApiError(err);
        // Field errors (past date, invalid period) carry their message in fieldErrors.
        this.error.set(Object.values(apiError.fieldErrors)[0] ?? apiError.message);
        this.busy.set(false);
        // Booked while the screen was open: reload to show it as booked.
        if (apiError.code === 'Agenda.DateBooked' || apiError.code === 'Agenda.PeriodBooked')
          this.load();
      },
    });
  }

  private update(change: (days: Map<string, AgendaDay>) => void): void {
    const days = new Map(this.days());
    change(days);
    this.days.set(days);
    this.refreshCalendar();
  }

  /** The calendar only reads dateClass when it draws the month: ask it to draw again. */
  private refreshCalendar(): void {
    this.calendar()?.updateTodaysDate();
  }
}

/** Offered periods that are not booked. */
function freePeriods(day: AgendaDay): DayPeriod[] {
  return day.periods.filter((p) => !day.bookedPeriods.includes(p));
}

function sameItems(a: readonly DayPeriod[], b: readonly DayPeriod[]): boolean {
  return a.length === b.length && a.every((p) => b.includes(p));
}
