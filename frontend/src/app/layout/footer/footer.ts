import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { APP_NAME } from '../../core/config/brand';
import { BrandMark } from '../../shared/brand-mark/brand-mark';

@Component({
  selector: 'app-footer',
  imports: [RouterLink, BrandMark],
  template: `
    <footer class="footer">
      <div class="container inner">
        <div class="about">
          <app-brand-mark />
          <p class="muted">
            Profissionais de gastronomia para eventos e marmitas da semana, com proposta formal e
            avaliação.
          </p>
        </div>
        <nav class="links" aria-label="Rodapé">
          <a routerLink="/buscar">Buscar profissionais</a>
          <a routerLink="/cadastro" [queryParams]="{ perfil: 'profissional' }">Sou profissional</a>
          <a routerLink="/entrar">Entrar</a>
        </nav>
      </div>
      <div class="container legal">
        <span>© {{ year }} {{ name }}</span>
        <span>Projeto de TCC · Devs2Blu · Pagamentos simulados</span>
      </div>
    </footer>
  `,
  styles: `
    .footer {
      border-top: var(--hairline);
      background: var(--mat-sys-surface-container-low);
      padding-top: var(--space-7);
    }
    .inner {
      display: flex;
      justify-content: space-between;
      gap: var(--space-6);
      flex-wrap: wrap;
      padding-bottom: var(--space-6);
    }
    .about {
      display: grid;
      gap: var(--space-3);
      max-width: 380px;
      font: var(--mat-sys-body-medium);
    }
    .links {
      display: flex;
      gap: var(--space-5);
      flex-wrap: wrap;
      align-items: flex-start;
      a {
        color: var(--mat-sys-on-surface-variant);
        text-decoration: none;
        font: var(--mat-sys-label-large);
        &:hover {
          color: var(--mat-sys-primary);
        }
      }
    }
    .legal {
      display: flex;
      justify-content: space-between;
      flex-wrap: wrap;
      gap: var(--space-2);
      padding-block: var(--space-4);
      border-top: var(--hairline);
      font: var(--mat-sys-body-small);
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class Footer {
  protected readonly name = APP_NAME;
  protected readonly year = new Date().getFullYear();
}
