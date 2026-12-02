import { Params, ParamMap } from '@angular/router';
import { parseDateOnly, toDateOnly } from '../dates/date-only';
import { DAY_PERIODS, DayPeriod, periodBySlug } from './day-periods';
import { ProfessionalSearchParams } from './professionals.models';

export const PAGE_SIZE = 12;
export const RADIUS_OPTIONS = [5, 15, 30, 50, 100] as const;
export const DEFAULT_RADIUS_KM = 30;

/** Point used for "perto de mim" (rounded: we never need, or keep, an exact position). */
export interface NearPoint {
  latitude: number;
  longitude: number;
  radiusKm: number;
}

/** Search filters as the UI holds them. */
export interface SearchFilters {
  skillId: number | null;
  state: string | null;
  city: string | null;
  date: Date | null;
  period: DayPeriod | null;
  maxPrice: number | null;
  near: NearPoint | null;
  page: number;
}

export const EMPTY_FILTERS: SearchFilters = {
  skillId: null,
  state: null,
  city: null,
  date: null,
  period: null,
  maxPrice: null,
  near: null,
  page: 1,
};

/** Filters → shareable URL (Portuguese keys, empty values left out). */
export function toQueryParams(filters: Partial<SearchFilters>): Params {
  return {
    habilidade: filters.skillId ?? null,
    uf: filters.state || null,
    cidade: filters.city?.trim() || null,
    data: filters.date ? toDateOnly(filters.date) : null,
    periodo: DAY_PERIODS.find((p) => p.value === filters.period)?.slug ?? null,
    precoMax: filters.maxPrice ?? null,
    lat: filters.near?.latitude ?? null,
    lon: filters.near?.longitude ?? null,
    raio: filters.near?.radiusKm ?? null,
    pagina: filters.page && filters.page > 1 ? filters.page : null,
  };
}

/** URL → filters (invalid values are ignored, never sent to the API). */
export function fromQueryParams(params: ParamMap): SearchFilters {
  const latitude = toNumber(params.get('lat'));
  const longitude = toNumber(params.get('lon'));
  const radius = toNumber(params.get('raio'));
  const state = params.get('uf')?.toUpperCase() ?? null;

  return {
    skillId: positiveInt(params.get('habilidade')),
    state: state && /^[A-Z]{2}$/.test(state) ? state : null,
    city: params.get('cidade')?.trim() || null,
    date: parseDateOnly(params.get('data')),
    period: periodBySlug(params.get('periodo')),
    maxPrice: positive(params.get('precoMax')),
    near:
      latitude !== null && longitude !== null
        ? { latitude, longitude, radiusKm: radius && radius > 0 ? radius : DEFAULT_RADIUS_KM }
        : null,
    page: positiveInt(params.get('pagina')) ?? 1,
  };
}

export function toApiParams(filters: SearchFilters): ProfessionalSearchParams {
  return {
    skillId: filters.skillId,
    state: filters.state,
    city: filters.city,
    date: filters.date ? toDateOnly(filters.date) : null,
    period: filters.period,
    maxPrice: filters.maxPrice,
    latitude: filters.near?.latitude,
    longitude: filters.near?.longitude,
    radiusKm: filters.near?.radiusKm,
    page: filters.page,
    pageSize: PAGE_SIZE,
  };
}

function toNumber(value: string | null): number | null {
  if (value === null || value.trim() === '') return null;
  const number = Number(value);
  return Number.isFinite(number) ? number : null;
}

function positive(value: string | null): number | null {
  const number = toNumber(value);
  return number !== null && number > 0 ? number : null;
}

function positiveInt(value: string | null): number | null {
  const number = positive(value);
  return number !== null && Number.isInteger(number) ? number : null;
}
