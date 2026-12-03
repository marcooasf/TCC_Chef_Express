import { DayPeriod } from './day-periods';
import { Skill } from './professionals.models';

/** GET and PUT /api/professionals/me (task 6). A new profile has no description, empty city/UF and price 0. */
export interface MyProfile {
  id: string;
  name: string;
  photoUrl: string | null;
  description: string | null;
  city: string;
  state: string;
  neighborhood: string | null;
  basePrice: number;
  skills: Skill[];
  /** False while address, price or skills are missing: the profile is not in the search yet. */
  isComplete: boolean;
  /** False when the map did not find the city: the search still works by city and UF. */
  hasLocation: boolean;
  updatedAt: string;
}

/** Body of PUT /api/professionals/me: the whole form is always sent. */
export interface UpdateMyProfileRequest {
  description: string;
  basePrice: number | null;
  city: string;
  state: string | null;
  neighborhood: string | null;
  skillIds: number[];
}

/** A day of the professional's agenda (task 7). */
export interface AgendaDay {
  /** yyyy-MM-dd */
  date: string;
  /** Periods offered, booked ones included, in day order (Morning, Afternoon, Evening). */
  periods: DayPeriod[];
  /** Periods already paid for: shown locked, they cannot be taken out. The rest of the day stays free. */
  bookedPeriods: DayPeriod[];
}

/** Same rules as the API (ProfessionalProfile, MyProfileValidator and MyAgendaValidator). */
export const DESCRIPTION_MAX = 2000;
export const BASE_PRICE_MAX = 10_000;
export const CITY_MAX = 100;
export const NEIGHBORHOOD_MAX = 100;
export const AGENDA_MONTHS_AHEAD = 6;
