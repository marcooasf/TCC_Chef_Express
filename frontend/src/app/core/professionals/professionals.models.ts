export interface Skill {
  id: number;
  name: string;
}

/** Filters of GET /api/professionals (all optional). */
export interface ProfessionalSearchParams {
  skillId?: number | null;
  /** yyyy-MM-dd */
  date?: string | null;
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
  description: string | null;
  city: string;
  state: string;
  neighborhood: string | null;
  basePrice: number;
  skills: Skill[];
  /** yyyy-MM-dd */
  nextAvailableDate: string | null;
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
  description: string | null;
  city: string;
  state: string;
  neighborhood: string | null;
  basePrice: number;
  skills: Skill[];
  /** yyyy-MM-dd, free days from today on. */
  availableDates: string[];
  averageRating: number | null;
  reviewCount: number;
  memberSince: string;
}
