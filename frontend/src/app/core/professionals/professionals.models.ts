import { DayPeriod } from './day-periods';

export interface Skill {
  id: number;
  name: string;
}

/** Filters of GET /api/professionals (all optional). */
export interface ProfessionalSearchParams {
  skillId?: number | null;
  /** yyyy-MM-dd */
  date?: string | null;
  period?: DayPeriod | null;
  maxPrice?: number | null;
  state?: string | null;
  city?: string | null;
  latitude?: number | null;
  longitude?: number | null;
  radiusKm?: number | null;
  page?: number | null;
  pageSize?: number | null;
}

export interface ProfessionalCard {
  id: string;
  name: string;
  /** Site-relative path or https URL; null shows the initials. */
  photoUrl: string | null;
  description: string | null;
  city: string;
  state: string;
  neighborhood: string | null;
  basePrice: number;
  skills: Skill[];
  /** yyyy-MM-dd */
  nextAvailableDate: string | null;
  /** Free periods on nextAvailableDate, in day order. */
  nextAvailablePeriods: DayPeriod[];
  distanceKm: number | null;
  averageRating: number | null;
  reviewCount: number;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface ProfessionalProfile {
  id: string;
  name: string;
  photoUrl: string | null;
  description: string | null;
  city: string;
  state: string;
  neighborhood: string | null;
  basePrice: number;
  skills: Skill[];
  /** Free days from today on, in date order. */
  availableDates: AvailableDay[];
  averageRating: number | null;
  reviewCount: number;
  memberSince: string;
  /** Latest reviews (task 16), newest first; only the client's first name. */
  reviews: PublicReview[];
}

export interface PublicReview {
  rating: number;
  comment: string | null;
  clientFirstName: string;
  createdAt: string;
}

export interface AvailableDay {
  /** yyyy-MM-dd */
  date: string;
  periods: DayPeriod[];
}
