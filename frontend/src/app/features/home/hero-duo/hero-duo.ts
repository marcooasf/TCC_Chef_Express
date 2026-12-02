import { Component, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { toQueryParams } from '../../../core/professionals/search-filters';

/** One half of the hero: the two kinds of professional the platform brings together. */
interface Side {
  key: 'home' | 'pro';
  image: string;
  imageAlt: string;
  /** Shown when the photo file is missing. */
  fallbackIcon: string;
  kicker: string;
  title: string;
  text: string;
  highlights: { icon: string; label: string }[];
  cta: string;
  /** Skill pre-selected in the search (fixed ids from SkillConfiguration). */
  skillId: number;
}

/**
 * Home hero: a home cook and a professional chef side by side, split by the brand medallion.
 * Photos live in public/images (see the README there); a missing file shows an illustrated fallback.
 */
@Component({
  selector: 'app-hero-duo',
  imports: [RouterLink, MatButtonModule, MatIconModule],
  templateUrl: './hero-duo.html',
  styleUrl: './hero-duo.scss',
})
export class HeroDuo {
  protected readonly sides: Side[] = [
    {
      key: 'home',
      image: 'images/home-cook.jpg',
      imageAlt: 'Avó preparando massa caseira na cozinha de casa',
      fallbackIcon: 'soup_kitchen',
      kicker: 'Comida de casa',
      title: 'Tempero de vó',
      text: 'Cozinheiras e cozinheiros autônomos que fazem comida de verdade: as marmitas da semana, o almoço de domingo, o bolo do aniversário.',
      highlights: [
        { icon: 'lunch_dining', label: 'Marmitas semanais' },
        { icon: 'cake', label: 'Bolos e doces caseiros' },
        { icon: 'wb_twilight', label: 'De manhã, para a semana toda' },
      ],
      cta: 'Ver cozinheiros de casa',
      skillId: 1, // Marmitas Semanais
    },
    {
      key: 'pro',
      image: 'images/pro-chef.jpg',
      imageAlt: 'Chef profissional apresentando um prato finalizado',
      fallbackIcon: 'restaurant',
      kicker: 'Alta gastronomia',
      title: 'Chef de cozinha',
      text: 'Chefs profissionais para casamentos, jantares executivos e eventos, com cardápio fechado, equipe e proposta formal.',
      highlights: [
        { icon: 'dinner_dining', label: 'Jantares executivos' },
        { icon: 'celebration', label: 'Eventos e casamentos' },
        { icon: 'dark_mode', label: 'À noite, na data do seu evento' },
      ],
      cta: 'Ver chefs profissionais',
      skillId: 4, // Jantar Executivo
    },
  ];

  /** Sides whose photo failed to load (file not added yet): they show the illustrated fallback. */
  protected readonly missingImages = signal<ReadonlySet<Side['key']>>(new Set());

  protected imageFailed(key: Side['key']): void {
    this.missingImages.update((keys) => new Set(keys).add(key));
  }

  protected sideQuery(side: Side) {
    return toQueryParams({ skillId: side.skillId });
  }
}
