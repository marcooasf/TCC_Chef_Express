import { convertToParamMap } from '@angular/router';
import { parseDateOnly, toDateOnly } from '../dates/date-only';
import {
  EMPTY_FILTERS,
  fromQueryParams,
  PAGE_SIZE,
  toApiParams,
  toQueryParams,
} from './search-filters';

describe('date-only helpers', () => {
  it('reads API days as local dates (no time-zone shift)', () => {
    const date = parseDateOnly('2026-12-06')!;
    expect([date.getFullYear(), date.getMonth(), date.getDate()]).toEqual([2026, 11, 6]);
    expect(toDateOnly(date)).toBe('2026-12-06');
  });

  it('rejects anything that is not yyyy-MM-dd', () => {
    expect(parseDateOnly('06/12/2026')).toBeNull();
    expect(parseDateOnly(undefined)).toBeNull();
  });
});

describe('search filters', () => {
  it('round-trips through the URL', () => {
    const filters = {
      skillId: 2,
      state: 'SC',
      city: 'Blumenau',
      date: new Date(2026, 11, 6),
      maxPrice: 250.5,
      near: { latitude: -26.92, longitude: -49.066, radiusKm: 15 },
      page: 2,
    };
    const params = toQueryParams(filters);
    expect(params).toEqual({
      habilidade: 2,
      uf: 'SC',
      cidade: 'Blumenau',
      data: '2026-12-06',
      precoMax: 250.5,
      lat: -26.92,
      lon: -49.066,
      raio: 15,
      pagina: 2,
    });

    const stringParams = Object.fromEntries(Object.entries(params).map(([k, v]) => [k, String(v)]));
    expect(fromQueryParams(convertToParamMap(stringParams))).toEqual(filters);
  });

  it('drops empty values and the first page from the URL', () => {
    const params = toQueryParams({ ...EMPTY_FILTERS, city: '   ' });
    expect(Object.values(params).every((v) => v === null)).toBe(true);
  });

  it('ignores invalid URL values', () => {
    const filters = fromQueryParams(
      convertToParamMap({
        habilidade: 'x',
        uf: 'santa',
        data: 'amanha',
        precoMax: '-5',
        pagina: '0',
        lat: '-26.9',
      }),
    );
    expect(filters).toEqual(EMPTY_FILTERS);
  });

  it('uses the default radius when only the point is given', () => {
    const filters = fromQueryParams(convertToParamMap({ lat: '-26.9', lon: '-49.1' }));
    expect(filters.near).toEqual({ latitude: -26.9, longitude: -49.1, radiusKm: 30 });
  });

  it('maps to the API names', () => {
    const api = toApiParams({ ...EMPTY_FILTERS, skillId: 4, date: new Date(2026, 11, 6), page: 3 });
    expect(api).toMatchObject({ skillId: 4, date: '2026-12-06', page: 3, pageSize: PAGE_SIZE });
  });
});
