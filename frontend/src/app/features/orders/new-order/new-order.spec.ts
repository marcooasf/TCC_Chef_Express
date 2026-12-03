import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { toDateOnly } from '../../../core/dates/date-only';
import { provideBrazilianLocale } from '../../../core/locale/locale.providers';
import { ProfessionalProfile } from '../../../core/professionals/professionals.models';
import { NewOrder } from './new-order';

function dayFromToday(days: number): string {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return toDateOnly(date);
}

const day = dayFromToday(7);
const profile: ProfessionalProfile = {
  id: 'p1',
  name: 'Ana Souza',
  photoUrl: null,
  description: 'Jantares.',
  city: 'Blumenau',
  state: 'SC',
  neighborhood: null,
  basePrice: 180,
  skills: [],
  // Booking is by period: on this day only the afternoon and the evening are still free.
  availableDates: [{ date: day, periods: ['Afternoon', 'Evening'] }],
  averageRating: null,
  reviewCount: 0,
  memberSince: '2026-11-14T12:00:00Z',
  reviews: [],
};

async function setup(date = day) {
  TestBed.configureTestingModule({
    imports: [NewOrder],
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      provideBrazilianLocale(),
    ],
  });
  const fixture = TestBed.createComponent(NewOrder);
  fixture.componentRef.setInput('profissional', 'p1');
  fixture.componentRef.setInput('data', date);
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/professionals/p1').flush(profile);
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;
  return { fixture, http, element, form: fixture.componentInstance['form'] };
}

describe('New order', () => {
  it('offers only the periods still free on that day', async () => {
    const { element } = await setup();

    const periods = [...element.querySelectorAll('fieldset')][0].textContent ?? '';
    expect(periods).toContain('Tarde');
    expect(periods).toContain('Noite');
    expect(periods).not.toContain('Manhã');
  });

  it('says when the day is no longer free', async () => {
    const { element } = await setup(dayFromToday(8));

    expect(element.textContent).toContain('Esse dia não está mais livre');
    expect(element.querySelector('form')).toBeNull();
  });

  it('sends the order and opens it', async () => {
    const { fixture, http, element, form } = await setup();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    form.setValue({
      period: 'Evening',
      serviceType: 'Event',
      serviceMode: 'FullService',
      guestCount: 20,
      description: '  Jantar de aniversário  ',
    });

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    const request = http.expectOne({ method: 'POST', url: '/api/orders' });
    expect(request.request.body).toEqual({
      professionalId: 'p1',
      date: day,
      period: 'Evening',
      serviceType: 'Event',
      serviceMode: 'FullService',
      guestCount: 20,
      description: 'Jantar de aniversário',
    });
    request.flush({ id: 'o1' });
    await fixture.whenStable();

    expect(navigate).toHaveBeenCalledWith(['/pedidos', 'o1']);
  });

  it('shows the API errors', async () => {
    const { fixture, http, element, form } = await setup();
    form.setValue({
      period: 'Evening',
      serviceType: 'Event',
      serviceMode: 'CookOnly',
      guestCount: 2,
      description: 'Marmitas',
    });

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    http
      .expectOne({ method: 'POST', url: '/api/orders' })
      .flush(
        { title: 'Esse período não está mais livre. Escolha outro.', code: 'Order.PeriodNotFree' },
        { status: 409, statusText: 'Conflict' },
      );
    await fixture.whenStable();

    expect(element.textContent).toContain('Esse período não está mais livre. Escolha outro.');
  });
});
