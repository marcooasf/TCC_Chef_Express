import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideBrazilianLocale } from '../../../core/locale/locale.providers';
import { MyProfile as Profile } from '../../../core/professionals/my-profile.models';
import { Skill } from '../../../core/professionals/professionals.models';
import { MyProfile } from './my-profile';

const skills: Skill[] = [
  { id: 2, name: 'Churrasco' },
  { id: 4, name: 'Jantar Executivo' },
];

const newProfile: Profile = {
  id: 'p1',
  name: 'Ana Souza',
  photoUrl: null,
  description: null,
  city: '',
  state: '',
  neighborhood: null,
  basePrice: 0,
  skills: [],
  isComplete: false,
  hasLocation: false,
  updatedAt: '2026-12-03T12:00:00Z',
};

const completeProfile: Profile = {
  ...newProfile,
  description: 'Churrasco para festas.',
  city: 'Blumenau',
  state: 'SC',
  basePrice: 150,
  skills: [skills[0]],
  isComplete: true,
  hasLocation: true,
};

async function setup(profile: Profile) {
  TestBed.configureTestingModule({
    imports: [MyProfile],
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      provideBrazilianLocale(),
    ],
  });
  const fixture = TestBed.createComponent(MyProfile);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne('/api/skills').flush(skills);
  http.expectOne({ method: 'GET', url: '/api/professionals/me' }).flush(profile);
  await fixture.whenStable();
  http.expectOne('/api/professionals/me/available-dates').flush([]);
  await fixture.whenStable();

  const element = fixture.nativeElement as HTMLElement;
  const submit = async () => {
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  };
  return { fixture, http, element, form: fixture.componentInstance['form'], submit };
}

describe('My profile', () => {
  beforeEach(() => localStorage.clear());

  it('shows what is missing on a new profile', async () => {
    const { element } = await setup(newProfile);

    expect(element.textContent).toContain(
      'Falta preencher: cidade e UF, valor da hora e pelo menos uma especialidade.',
    );
    const price = element.querySelector<HTMLInputElement>('input[formControlName="basePrice"]');
    expect(price!.value).toBe('');
  });

  it('does not send an invalid form', async () => {
    const { element, http, submit } = await setup(newProfile);

    await submit();

    expect(element.textContent).toContain('Conte um pouco sobre você e o seu trabalho.');
    expect(element.textContent).toContain('Informe a cidade onde você atende.');
    expect(element.textContent).toContain('Escolha pelo menos uma especialidade.');
    http.expectNone({ method: 'PUT', url: '/api/professionals/me' });
  });

  it('shows the API field errors under each field', async () => {
    const { fixture, element, http, form, submit } = await setup(completeProfile);
    form.controls.city.setValue('Cidade Que Não Existe');

    await submit();
    http
      .expectOne({ method: 'PUT', url: '/api/professionals/me' })
      .flush(
        { title: 'Um ou mais campos são inválidos.', errors: { city: ['Cidade inválida.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();

    expect(element.querySelector('mat-error')?.textContent).toContain('Cidade inválida.');
  });

  it('saves the profile and updates the warnings', async () => {
    const { fixture, element, http, form, submit } = await setup(newProfile);
    form.setValue({
      description: '  Churrasco para festas.  ',
      basePrice: 150,
      city: ' Blumenau ',
      state: 'SC',
      neighborhood: '   ',
      skillIds: [2],
    });

    await submit();
    const request = http.expectOne({ method: 'PUT', url: '/api/professionals/me' });
    expect(request.request.body).toEqual({
      description: 'Churrasco para festas.',
      basePrice: 150,
      city: 'Blumenau',
      state: 'SC',
      neighborhood: null,
      skillIds: [2],
    });
    request.flush(completeProfile);
    await fixture.whenStable();

    expect(element.textContent).not.toContain('ainda não aparece na busca');
    expect(element.textContent).toContain('Perfil salvo.');
    expect(element.textContent).toContain('Ver como os clientes veem');
  });

  it('warns when the map did not find the city', async () => {
    const { element } = await setup({ ...completeProfile, hasLocation: false });

    expect(element.textContent).toContain('Não encontramos Blumenau, SC no mapa.');
  });
});
