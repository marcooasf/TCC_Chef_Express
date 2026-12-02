import { formatDate } from '@angular/common';
import { Component, inject, LOCALE_ID } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { SKILLS } from '../../core/config/skills';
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
  private readonly locale = inject(LOCALE_ID);

  protected readonly skills = SKILLS;
  protected readonly today = new Date();

  protected readonly search = inject(NonNullableFormBuilder).group({
    skill: '',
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
    const { skill, city, date, maxPrice } = this.search.getRawValue();
    void this.router.navigate(['/buscar'], {
      queryParams: {
        habilidade: skill || null,
        cidade: city.trim() || null,
        data: date ? formatDate(date, 'yyyy-MM-dd', this.locale) : null,
        precoMax: maxPrice ?? null,
      },
    });
  }
}
