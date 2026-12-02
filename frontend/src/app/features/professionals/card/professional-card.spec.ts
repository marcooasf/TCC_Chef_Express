import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideBrazilianLocale } from '../../../core/locale/locale.providers';
import { ProfessionalCard as Card } from '../../../core/professionals/professionals.models';
import { fitTags, ProfessionalCard } from './professional-card';

const skill = (name: string) => ({ name });

describe('card tags', () => {
  it('keeps short tags on one line', () => {
    const names = fitTags([skill('Churrasco'), skill('Jantar Executivo')]).map((s) => s.name);
    expect(names).toEqual(['Churrasco', 'Jantar Executivo']);
  });

  it('moves what does not fit to the "+N" tag', () => {
    const skills = [skill('Comida Vegetariana/Vegana'), skill('Confeitaria')];
    expect(fitTags(skills).map((s) => s.name)).toEqual(['Comida Vegetariana/Vegana']);
  });

  it('leaves room for "+N" and always shows at least one tag', () => {
    const skills = ['Churrasco', 'Comida Vegetariana/Vegana', 'Confeitaria', 'Jantar Executivo'];
    expect(fitTags(skills.map(skill)).map((s) => s.name)).toEqual(['Churrasco']);
    expect(fitTags([skill('Um nome de habilidade muito, muito comprido')])).toHaveLength(1);
  });
});

describe('Professional card', () => {
  const professional: Card = {
    id: 'r1',
    name: 'Rafael Duarte',
    photoUrl: null,
    description: null,
    city: 'Florianópolis',
    state: 'SC',
    neighborhood: null,
    basePrice: 1500,
    skills: [
      { id: 2, name: 'Churrasco' },
      { id: 5, name: 'Comida Vegetariana/Vegana' },
      { id: 3, name: 'Confeitaria' },
      { id: 4, name: 'Jantar Executivo' },
      { id: 1, name: 'Marmitas Semanais' },
    ],
    nextAvailableDate: null,
    nextAvailablePeriods: [],
    distanceKm: null,
    averageRating: null,
    reviewCount: 0,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ProfessionalCard],
      providers: [provideRouter([]), provideBrazilianLocale()],
    });
  });

  async function render(prioritySkillId: number | null) {
    const fixture = TestBed.createComponent(ProfessionalCard);
    fixture.componentRef.setInput('professional', professional);
    fixture.componentRef.setInput('prioritySkillId', prioritySkillId);
    await fixture.whenStable();
    const tags = [...(fixture.nativeElement as HTMLElement).querySelectorAll('.skills li')];
    return {
      visible: tags
        .filter((li) => !li.classList.contains('extra'))
        .map((li) => li.textContent?.trim()),
      match: tags
        .filter((li) => li.classList.contains('match'))
        .map((li) => li.textContent?.trim()),
    };
  }

  it('shows the filtered skill first, highlighted, even when it would be hidden', async () => {
    expect(await render(null)).toEqual({ visible: ['Churrasco', '+4'], match: [] });
    expect(await render(1)).toEqual({
      visible: ['Marmitas Semanais', '+4'],
      match: ['Marmitas Semanais'],
    });
  });
});
