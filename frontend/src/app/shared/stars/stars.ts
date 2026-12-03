import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

/** Read-only rating: five stars, filled up to the rating (rounded to the nearest half). */
@Component({
  selector: 'app-stars',
  imports: [MatIconModule],
  host: { role: 'img', '[attr.aria-label]': 'label()' },
  template: `
    @for (star of stars(); track $index) {
      <mat-icon aria-hidden="true" [class.on]="star !== 'star_border'">{{ star }}</mat-icon>
    }
  `,
  styles: `
    :host {
      display: inline-flex;
      vertical-align: middle;
    }
    mat-icon {
      width: 1.1em;
      height: 1.1em;
      font-size: 1.1em;
      color: color-mix(in srgb, var(--ink) 35%, transparent);
    }
    .on {
      color: var(--brand-terracotta);
    }
  `,
})
export class Stars {
  readonly rating = input.required<number>();

  protected readonly label = computed(() => `Nota ${this.rating().toLocaleString('pt-BR')} de 5`);
  protected readonly stars = computed(() => {
    const half = Math.round(this.rating() * 2) / 2;
    return [1, 2, 3, 4, 5].map((n) =>
      half >= n ? 'star' : half >= n - 0.5 ? 'star_half' : 'star_border',
    );
  });
}
