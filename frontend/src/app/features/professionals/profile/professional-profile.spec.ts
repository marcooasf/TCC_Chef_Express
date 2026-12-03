import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { toDateOnly } from '../../../core/dates/date-only';
import { provideBrazilianLocale } from '../../../core/locale/locale.providers';
import { ProfessionalProfile as Profile } from '../../../core/professionals/professionals.models';
import { ProfessionalProfile } from './professional-profile';

function dayFromToday(days: number): string {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return toDateOnly(date);
}

const profile: Profile = {
  id: 'a3',
  name: 'Ana Souza',
  photoUrl: '/images/chefs/ana-souza.jpg',
  description: 'Marmitas fitness.',
  city: 'Blumenau',
  state: 'SC',
  neighborhood: 'Centro',
  basePrice: 180,
  skills: [{ id: 1, name: 'Marmitas Semanais' }],
  availableDates: [
    { date: dayFromToday(3), periods: ['Morning'] },
    { date: dayFromToday(7), periods: ['Evening'] },
  ],
  averageRating: null,
  reviewCount: 0,
  memberSince: '2026-11-14T12:00:00Z',
  reviews: [
    {
      rating: 5,
      comment: 'Marmitas ótimas!',
      clientFirstName: 'Carla',
      createdAt: '2026-12-02T12:00:00Z',
    },
  ],
};

describe('Professional profile', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [ProfessionalProfile],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideBrazilianLocale(),
      ],
    });
  });

  it('shows the free periods of the day chosen in the search', async () => {
    const fixture = TestBed.createComponent(ProfessionalProfile);
    fixture.componentRef.setInput('id', 'a3');
    fixture.componentRef.setInput('data', dayFromToday(7));
    fixture.detectChanges();

    TestBed.inject(HttpTestingController).expectOne('/api/professionals/a3').flush(profile);
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Ana Souza');
    // Task 17: latest reviews, with the client's first name only.
    expect(element.textContent).toContain('Marmitas ótimas!');
    expect(element.querySelector('.reviews app-stars')?.getAttribute('aria-label')).toBe(
      'Nota 5 de 5',
    );
    const periods = [...element.querySelectorAll('.periods li')].map((li) => ({
      label: li.querySelector('strong')?.textContent?.trim(),
      status: li.querySelector('small')?.textContent?.trim(),
      free: li.classList.contains('free'),
    }));
    expect(periods).toEqual([
      { label: 'Manhã', status: 'ocupado', free: false },
      { label: 'Tarde', status: 'ocupado', free: false },
      { label: 'Noite', status: 'a partir das 18h', free: true },
    ]);
  });
});
