import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { APP_NAME } from '../../core/config/brand';

/**
 * Logo + wordmark, linking home. The mark is split terracotta|teal ("two sides of the same coin":
 * home cooking and professional chefs) with the chef's hat across the seam.
 */
@Component({
  selector: 'app-brand-mark',
  imports: [RouterLink],
  template: `
    <a
      routerLink="/"
      class="brand"
      [class.inverse]="inverse()"
      [attr.aria-label]="name + ', página inicial'"
    >
      <svg class="mark" viewBox="0 0 32 32" aria-hidden="true">
        <rect class="teal" width="32" height="32" rx="8" />
        <path class="terracotta" d="M8 0H16V32H8A8 8 0 0 1 0 24V8A8 8 0 0 1 8 0Z" />
        <path
          class="hat"
          d="M10 13.5a4 4 0 0 1 4.1-4 5 5 0 0 1 7.8 1.4A3.6 3.6 0 0 1 22 18h-12a2.3 2.3 0 0 1 0-4.5Z"
        />
        <rect class="hat" x="11" y="19.5" width="10" height="3.5" rx="1" />
      </svg>
      <span class="name"
        >{{ first }}&nbsp;<em>{{ rest }}</em></span
      >
    </a>
  `,
  styles: `
    .brand {
      display: inline-flex;
      align-items: center;
      gap: 10px;
      text-decoration: none;
      color: var(--mat-sys-on-surface);
    }
    .mark {
      width: 32px;
      height: 32px;
      flex: none;
      .teal {
        fill: var(--brand-teal);
      }
      .terracotta {
        fill: var(--brand-terracotta);
      }
      .hat {
        fill: var(--brand-cream);
      }
    }
    .name {
      font-family: var(--font-display);
      font-size: 1.25rem;
      font-weight: 600;
      letter-spacing: -0.01em;
      em {
        font-style: italic;
        font-weight: 500;
        color: var(--brand-terracotta);
      }
    }
    .inverse {
      color: var(--brand-cream);
      em {
        color: var(--brand-ember);
      }
    }
  `,
})
export class BrandMark {
  readonly inverse = input(false);
  protected readonly name = APP_NAME;
  // Second word in italic terracotta ("Chef *Express*").
  protected readonly first = APP_NAME.split(' ')[0];
  protected readonly rest = APP_NAME.split(' ').slice(1).join(' ');
}
