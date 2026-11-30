import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { startOfToday } from '../../core/dates/date-only';
import { ProfessionalsApi } from '../../core/professionals/professionals.api';
import { toQueryParams } from '../../core/professionals/search-filters';
import { MoneyInput } from '../../shared/money-input/money-input';

interface Step {
  icon: string;
  title: string;
  text: string;
}

@Component({
  selector: 'app-home',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MoneyInput,
  ],
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home {
  private readonly router = inject(Router);

  /** From the API; empty (only "any skill") if it is offline. */
  protected readonly skills = toSignal(inject(ProfessionalsApi).skills(), { initialValue: [] });
  protected readonly today = startOfToday();

  protected readonly search = inject(NonNullableFormBuilder).group({
    skillId: null as number | null,
    city: '',
    date: null as Date | null,
    maxPrice: null as number | null,
  });

  protected readonly steps: Step[] = [
    {
      icon: 'manage_search',
      title: 'Busque',
      text: 'Filtre por habilidade, data livre, cidade e preço. Só aparece quem está disponível no dia.',
    },
    {
      icon: 'forum',
      title: 'Converse',
      text: 'Combine os detalhes no chat do pedido. O profissional envia uma proposta de valor formal.',
    },
    {
      icon: 'event_available',
      title: 'Confirme',
      text: 'Veja o valor e a taxa da plataforma antes de pagar. Ao confirmar, a data fica reservada.',
    },
    {
      icon: 'star',
      title: 'Avalie',
      text: 'Depois do serviço, dê sua nota de 1 a 5 e um comentário que fica no perfil do profissional.',
    },
  ];

  protected submitSearch(): void {
    const { skillId, city, date, maxPrice } = this.search.getRawValue();
    void this.router.navigate(['/buscar'], {
      queryParams: toQueryParams({ skillId, city, date, maxPrice }),
    });
  }
}
