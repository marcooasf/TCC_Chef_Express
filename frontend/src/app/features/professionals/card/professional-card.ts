import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

import { RouterLink } from '@angular/router';
import { parseDateOnly } from '../../../core/dates/date-only';
import { describePeriods } from '../../../core/professionals/day-periods';
import { ProfessionalCard as Card } from '../../../core/professionals/professionals.models';
import { Avatar } from '../../../shared/avatar/avatar';

/** Search result: the whole card links to the public profile. */
@Component({
  selector: 'app-professional-card',
  imports: [RouterLink, MatIconModule, Avatar, CurrencyPipe, DatePipe, DecimalPipe],
  templateUrl: './professional-card.html',
  styleUrl: './professional-card.scss',
})
export class ProfessionalCard {
  readonly professional = input.required<Card>();
  /** Date chosen in the filters (yyyy-MM-dd), carried to the profile page. */
  readonly selectedDate = input<string | null>(null);
  /** Skill filtered in the search: its tag goes first and is highlighted. */
  readonly prioritySkillId = input<number | null>(null);

  /** Skills with the filtered one first (the API sends them by name). */
  protected readonly orderedSkills = computed(() => {
    const priority = this.prioritySkillId();
    const skills = this.professional().skills;
    return priority
      ? [...skills].sort((a, b) => +(b.id === priority) - +(a.id === priority))
      : skills;
  });
  /**
   * How many tags fit on one line. The rest stay hidden behind "+N" and show up when the card is
   * hovered or focused (they take the description's place, so the card never changes size).
   */
  protected readonly visibleCount = computed(() => fitTags(this.orderedSkills()).length);
  protected readonly hiddenCount = computed(
    () => this.orderedSkills().length - this.visibleCount(),
  );

  protected readonly nextDate = computed(() =>
    parseDateOnly(this.professional().nextAvailableDate),
  );
  protected readonly periods = computed(() =>
    describePeriods(this.professional().nextAvailablePeriods ?? []),
  );
  protected readonly place = computed(() => {
    const p = this.professional();
    const city = `${p.city}, ${p.state}`;
    return p.neighborhood ? `${p.neighborhood} · ${city}` : city;
  });
}

/**
 * Picks the tags that fit on one line of a card, by name length (uppercase label-small is about
 * 7.5px per character plus padding). At least one tag is always shown; the ellipsis in the
 * stylesheet is only the fallback for very narrow cards.
 */
export function fitTags<T extends { name: string }>(skills: readonly T[]): T[] {
  const lineBudget = 30; // characters that fit in the narrowest (~260px) tag row
  const moreTagCost = 5; // room taken by the "+N" tag
  const visible: T[] = [];
  let used = 0;
  for (const skill of skills) {
    if (visible.length > 0 && used + skill.name.length > lineBudget) break;
    visible.push(skill);
    used += skill.name.length;
  }
  // Leave room for "+N" when some are hidden.
  while (visible.length > 1 && visible.length < skills.length && used + moreTagCost > lineBudget) {
    used -= visible.pop()!.name.length;
  }
  return visible;
}
