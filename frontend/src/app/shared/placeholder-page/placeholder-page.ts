import { Component, input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';

/** Route `data` for screens that are not built yet. */
export interface PlaceholderData {
  icon: string;
  heading: string;
  description: string;
  /** Backlog task(s) that build this screen. */
  tasks: string;
}

/** Stand-in page for MVP screens still in the backlog (reads its inputs from route data). */
@Component({
  selector: 'app-placeholder-page',
  imports: [MatIconModule, MatButtonModule, RouterLink],
  template: `
    <section class="container section">
      <div class="panel card">
        <span class="icon"
          ><mat-icon>{{ icon() }}</mat-icon></span
        >
        <span class="eyebrow">Em construção · {{ tasks() }}</span>
        <h1>{{ heading() }}</h1>
        <p class="lead">{{ description() }}</p>
        <a mat-stroked-button routerLink="/">
          <mat-icon>arrow_back</mat-icon>
          Voltar ao início
        </a>
      </div>
    </section>
  `,
  styles: `
    .card {
      display: grid;
      justify-items: start;
      gap: var(--space-4);
      max-width: 720px;
      margin-inline: auto;
      padding: var(--space-7);
    }
    h1 {
      font-size: clamp(1.875rem, 1.5rem + 1.5vw, 2.5rem);
    }
    .icon {
      display: grid;
      place-items: center;
      width: 52px;
      height: 52px;
      border-radius: var(--radius-md);
      background: var(--mat-sys-primary-container);
      color: var(--mat-sys-on-primary-container);
    }
    a {
      margin-top: var(--space-3);
    }
    @media (max-width: 720px) {
      .card {
        padding: var(--space-5);
      }
    }
  `,
})
export class PlaceholderPage {
  readonly icon = input('construction');
  readonly heading = input('Em construção');
  readonly description = input('');
  readonly tasks = input('');
}
