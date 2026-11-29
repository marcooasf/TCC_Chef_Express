import { Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found',
  imports: [MatButtonModule, RouterLink],
  template: `
    <section class="container section wrap">
      <span class="code numeric">404</span>
      <h1>Esta página não está no cardápio.</h1>
      <p class="lead">O endereço pode ter mudado ou não existe mais.</p>
      <div class="actions">
        <a mat-flat-button routerLink="/">Ir para o início</a>
        <a mat-button routerLink="/buscar">Buscar profissionais</a>
      </div>
    </section>
  `,
  styles: `
    .wrap {
      display: grid;
      justify-items: center;
      text-align: center;
      gap: var(--space-4);
    }
    .code {
      font-family: var(--font-display);
      font-size: 5rem;
      line-height: 1;
      color: var(--mat-sys-primary);
    }
    .actions {
      display: flex;
      gap: var(--space-2);
      margin-top: var(--space-3);
    }
  `,
})
export class NotFound {}
