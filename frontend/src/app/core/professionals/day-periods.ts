/** Parts of a free day (API enum DayPeriods). The agenda has no exact times, only these slots. */
export type DayPeriod = 'Morning' | 'Afternoon' | 'Evening';

export interface DayPeriodOption {
  value: DayPeriod;
  /** URL value (Portuguese, like the other search keys). */
  slug: string;
  label: string;
  /** Time range shown next to the label. */
  hours: string;
  icon: string;
}

export const DAY_PERIODS: readonly DayPeriodOption[] = [
  { value: 'Morning', slug: 'manha', label: 'Manhã', hours: 'até 12h', icon: 'wb_twilight' },
  { value: 'Afternoon', slug: 'tarde', label: 'Tarde', hours: '12h–18h', icon: 'light_mode' },
  { value: 'Evening', slug: 'noite', label: 'Noite', hours: 'a partir das 18h', icon: 'dark_mode' },
];

export function periodBySlug(slug: string | null): DayPeriod | null {
  return DAY_PERIODS.find((p) => p.slug === slug)?.value ?? null;
}

export function periodOption(value: DayPeriod): DayPeriodOption {
  return DAY_PERIODS.find((p) => p.value === value)!;
}

/** "Manhã e noite", "Dia todo"; empty when there is nothing to say. */
export function describePeriods(periods: readonly DayPeriod[]): string {
  if (periods.length === 0) return '';
  if (periods.length === DAY_PERIODS.length) return 'Dia todo';
  const labels = DAY_PERIODS.filter((p) => periods.includes(p.value)).map((p) => p.label);
  const text =
    labels.length > 1 ? `${labels.slice(0, -1).join(', ')} e ${labels.at(-1)}` : labels[0];
  return text.charAt(0) + text.slice(1).toLowerCase();
}
