import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { APP_NAME } from '../../core/config/brand';

/** Logo (chef's hat mark) + wordmark, linking home. */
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
        <rect width="32" height="32" rx="8" />
        <path
          d="M10 13.5a4 4 0 0 1 4.1-4 5 5 0 0 1 7.8 1.4A3.6 3.6 0 0 1 22 18h-12a2.3 2.3 0 0 1 0-4.5Z"
        />
        <rect x="11" y="19.5" width="10" height="3.5" rx="1" />
      </svg>
      <span class="name">{{ name }}</span>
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
      rect:first-child {
        fill: var(--mat-sys-primary);
      }
      path,
      path ~ rect {
        fill: var(--mat-sys-on-primary);
      }
    }
    .name {
      font-family: var(--font-display);
      font-size: 1.25rem;
      font-weight: 600;
      letter-spacing: -0.01em;
    }
    .inverse {
      color: var(--mat-sys-inverse-on-surface);
    }
  `,
})
export class BrandMark {
  readonly inverse = input(false);
  protected readonly name = APP_NAME;
}
