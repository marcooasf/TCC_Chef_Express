import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MyProfileApi } from './my-profile.api';
import { UpdateMyProfileRequest } from './my-profile.models';

function setup() {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  return { api: TestBed.inject(MyProfileApi), http: TestBed.inject(HttpTestingController) };
}

describe('MyProfileApi', () => {
  it('saves the whole profile form with PUT', () => {
    const { api, http } = setup();
    const form: UpdateMyProfileRequest = {
      description: 'Churrasco para festas.',
      basePrice: 150,
      city: 'Blumenau',
      state: 'SC',
      neighborhood: null,
      skillIds: [2, 4],
    };
    api.update(form).subscribe();

    const request = http.expectOne('/api/professionals/me');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(form);
  });

  it('puts a day in the agenda with its periods', () => {
    const { api, http } = setup();
    api.setDay('2026-12-20', ['Morning', 'Evening']).subscribe();

    const request = http.expectOne('/api/professionals/me/available-dates/2026-12-20');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ periods: ['Morning', 'Evening'] });
  });

  it('removes a day from the agenda', () => {
    const { api, http } = setup();
    api.removeDay('2026-12-20').subscribe();

    expect(http.expectOne('/api/professionals/me/available-dates/2026-12-20').request.method).toBe(
      'DELETE',
    );
  });
});
