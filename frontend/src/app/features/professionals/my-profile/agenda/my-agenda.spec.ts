import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { parseDateOnly, toDateOnly } from '../../../../core/dates/date-only';
import { provideBrazilianLocale } from '../../../../core/locale/locale.providers';
import { AgendaDay } from '../../../../core/professionals/my-profile.models';
import { MyAgenda } from './my-agenda';

function dayFromToday(days: number): string {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return toDateOnly(date);
}

const free: AgendaDay = { date: dayFromToday(3), periods: ['Morning'], isBooked: false };
const booked: AgendaDay = { date: dayFromToday(5), periods: ['Evening'], isBooked: true };
const url = '/api/professionals/me/available-dates';

async function setup(days: AgendaDay[]) {
  TestBed.configureTestingModule({
    imports: [MyAgenda],
    providers: [provideHttpClient(), provideHttpClientTesting(), provideBrazilianLocale()],
  });
  const fixture = TestBed.createComponent(MyAgenda);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne({ method: 'GET', url }).flush(days);
  await fixture.whenStable();

  const agenda = fixture.componentInstance;
  const element = fixture.nativeElement as HTMLElement;
  const select = async (date: string) => {
    agenda['select'](parseDateOnly(date));
    await fixture.whenStable();
  };
  const click = async (text: string) => {
    const button = [...element.querySelectorAll('button')].find((b) =>
      b.textContent?.includes(text),
    );
    button!.click();
    await fixture.whenStable();
  };
  const buttonTexts = () =>
    [...element.querySelectorAll('.actions button')].map((b) => b.textContent?.trim());
  return { fixture, http, agenda, element, select, click, buttonTexts };
}

describe('My agenda', () => {
  it('marks free and booked days', async () => {
    const { agenda } = await setup([free, booked]);

    expect(agenda['dayClass'](parseDateOnly(free.date)!, 'month')).toBe('day-free');
    expect(agenda['dayClass'](parseDateOnly(booked.date)!, 'month')).toBe('day-booked');
    expect(agenda['dayClass'](parseDateOnly(dayFromToday(4))!, 'month')).toBe('');
  });

  it('warns when there is no free day', async () => {
    const { element } = await setup([booked]);

    expect(element.textContent).toContain('Você ainda não tem dias livres.');
  });

  it('puts a new day in the agenda with the periods the professional picks', async () => {
    const { fixture, http, element, select, click } = await setup([free]);
    const day = dayFromToday(10);

    await select(day);
    const save = () =>
      [...element.querySelectorAll<HTMLButtonElement>('.actions button')].find((b) =>
        b.textContent?.includes('Salvar dia'),
      )!;
    expect(element.querySelectorAll('.mat-button-toggle-checked').length).toBe(0);
    expect(save().disabled).toBe(true);

    await click('Noite');
    await click('Manhã');
    await click('Salvar dia');

    const request = http.expectOne({ method: 'PUT', url: `${url}/${day}` });
    expect(request.request.body).toEqual({ periods: ['Morning', 'Evening'] });
    request.flush({ date: day, periods: ['Morning', 'Evening'], isBooked: false });
    await fixture.whenStable();

    expect(element.textContent).toContain('Dia salvo.');
    expect(element.textContent).toContain('Livre na agenda');
    expect(element.textContent).toContain('Tirar da agenda');
  });

  it('removes a free day', async () => {
    const { fixture, http, agenda, element, select, click } = await setup([free]);

    await select(free.date);
    await click('Tirar da agenda');
    http.expectOne({ method: 'DELETE', url: `${url}/${free.date}` }).flush(null);
    await fixture.whenStable();

    expect(agenda['days']().has(free.date)).toBe(false);
    expect(element.textContent).toContain('Dia tirado da agenda.');
  });

  it('does not offer changes on a booked day', async () => {
    const { element, select, buttonTexts } = await setup([booked]);

    await select(booked.date);

    expect(element.textContent).toContain('Dia reservado.');
    expect(buttonTexts()).toEqual([]);
  });

  it('reloads the agenda when the day was booked meanwhile', async () => {
    const { http, element, select, click } = await setup([free]);

    await select(free.date);
    await click('Tarde');
    await click('Salvar dia');
    http.expectOne({ method: 'PUT', url: `${url}/${free.date}` }).flush(
      {
        title: 'Esse dia já está reservado e não pode ser alterado nem removido.',
        code: 'Agenda.DateBooked',
      },
      { status: 409, statusText: 'Conflict' },
    );
    http.expectOne({ method: 'GET', url }).flush([{ ...free, isBooked: true }]);
    await select(free.date);

    expect(element.textContent).toContain('Dia reservado.');
  });
});
