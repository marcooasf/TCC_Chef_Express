import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

/** Split layout shared by login and sign-up: message on the left, form on the right. */
@Component({
  selector: 'app-auth-frame',
  imports: [MatIconModule],
  template: `
    <div class="frame">
      <aside class="aside" aria-hidden="true">
        <div class="aside-inner">
          <span class="eyebrow">{{ eyebrow() }}</span>
          <p class="quote">{{ quote() }}</p>
          <ul>
            <li><mat-icon>verified</mat-icon>Proposta formal antes de qualquer pagamento</li>
            <li>
              <mat-icon>event_available</mat-icon>Data reservada assim que o pagamento é confirmado
            </li>
            <li><mat-icon>star</mat-icon>Reputação construída com avaliações reais</li>
          </ul>
        </div>
      </aside>
      <section class="content">
        <div class="content-inner">
          <ng-content />
        </div>
      </section>
    </div>
  `,
  styles: `
    .frame {
      display: grid;
      grid-template-columns: minmax(0, 5fr) minmax(0, 7fr);
      min-height: calc(100vh - var(--header-height));
    }
    .aside {
      position: relative;
      display: flex;
      align-items: flex-end;
      padding: var(--space-8) var(--space-7);
      background: var(--mat-sys-inverse-surface);
      color: var(--mat-sys-inverse-on-surface);
      overflow: hidden;
      &::before {
        content: '';
        position: absolute;
        inset: 0;
        background:
          radial-gradient(
            circle at 20% 15%,
            color-mix(in srgb, var(--mat-sys-inverse-primary) 35%, transparent),
            transparent 55%
          ),
          repeating-linear-gradient(90deg, rgb(255 255 255 / 0.04) 0 1px, transparent 1px 32px);
      }
    }
    .aside-inner {
      position: relative;
      display: grid;
      gap: var(--space-5);
      max-width: 420px;
    }
    .eyebrow {
      color: var(--mat-sys-inverse-primary);
    }
    .quote {
      font-family: var(--font-display);
      font-size: 2rem;
      line-height: 1.2;
      letter-spacing: -0.01em;
    }
    ul {
      display: grid;
      gap: var(--space-3);
      margin: 0;
      padding: var(--space-5) 0 0;
      list-style: none;
      border-top: 1px solid rgb(255 255 255 / 0.15);
    }
    li {
      display: flex;
      align-items: center;
      gap: var(--space-3);
      opacity: 0.85;
      font: var(--mat-sys-body-medium);
    }
    li mat-icon {
      color: var(--mat-sys-inverse-primary);
      flex: none;
    }
    .content {
      display: flex;
      justify-content: center;
      align-items: center;
      padding: var(--space-7) var(--space-5);
    }
    .content-inner {
      width: 100%;
      max-width: 440px;
    }
    @media (max-width: 900px) {
      .frame {
        grid-template-columns: 1fr;
      }
      .aside {
        display: none;
      }
      .content {
        align-items: flex-start;
        padding-top: var(--space-6);
      }
    }
  `,
})
export class AuthFrame {
  readonly eyebrow = input('');
  readonly quote = input('');
}
