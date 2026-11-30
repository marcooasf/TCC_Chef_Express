import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { parseDateOnly } from '../../../core/dates/date-only';
import { ProfessionalCard as Card } from '../../../core/professionals/professionals.models';
import { initials } from '../../../shared/initials/initials';

/** Search result: the whole card links to the public profile. */
@Component({
  selector: 'app-professional-card',
  imports: [RouterLink, MatIconModule, CurrencyPipe, DatePipe, DecimalPipe],
  templateUrl: './professional-card.html',
  styleUrl: './professional-card.scss',
})
export class ProfessionalCard {
  readonly professional = input.required<Card>();
  /** Date chosen in the filters (yyyy-MM-dd), carried to the profile page. */
  readonly selectedDate = input<string | null>(null);

  protected readonly initials = computed(() => initials(this.professional().name));
  protected readonly nextDate = computed(() =>
    parseDateOnly(this.professional().nextAvailableDate),
  );
  protected readonly place = computed(() => {
    const p = this.professional();
    const city = `${p.city}, ${p.state}`;
    return p.neighborhood ? `${p.neighborhood} · ${city}` : city;
  });
}
