import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { toApiError } from '../../../core/api/api-error';
import { applyServerErrors, fieldMessage } from '../../../core/api/form-errors';
import { STATES } from '../../../core/config/states';
import { MyProfileApi } from '../../../core/professionals/my-profile.api';
import {
  BASE_PRICE_MAX,
  CITY_MAX,
  DESCRIPTION_MAX,
  MyProfile as Profile,
  NEIGHBORHOOD_MAX,
} from '../../../core/professionals/my-profile.models';
import { ProfessionalsApi } from '../../../core/professionals/professionals.api';
import { formatMoney, MoneyInput } from '../../../shared/money-input/money-input';
import { MyAgenda } from './agenda/my-agenda';

/** Same as the API: blank (only spaces) counts as empty. */
const NOT_BLANK = /\S/;

/** "Meu perfil e agenda" (task 8): the professional edits the profile and the agenda of free days. */
@Component({
  selector: 'app-my-profile',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatChipsModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MoneyInput,
    MyAgenda,
  ],
  templateUrl: './my-profile.html',
  styleUrl: './my-profile.scss',
})
export class MyProfile {
  private readonly api = inject(MyProfileApi);

  protected readonly states = STATES;
  protected readonly skills = toSignal(inject(ProfessionalsApi).skills(), { initialValue: [] });

  /** Last version saved in the API: the warnings follow it, not what is being typed. */
  protected readonly profile = signal<Profile | null>(null);
  protected readonly loadError = signal('');
  protected readonly saving = signal(false);
  protected readonly error = signal('');
  protected readonly saved = signal(false);

  /** Same rules as the API (MyProfileValidator), to warn before sending. */
  protected readonly form = inject(NonNullableFormBuilder).group({
    description: [
      '',
      [Validators.required, Validators.pattern(NOT_BLANK), Validators.maxLength(DESCRIPTION_MAX)],
    ],
    basePrice: [
      null as number | null,
      [Validators.required, Validators.min(0.01), Validators.max(BASE_PRICE_MAX)],
    ],
    city: [
      '',
      [Validators.required, Validators.pattern(NOT_BLANK), Validators.maxLength(CITY_MAX)],
    ],
    state: [null as string | null, Validators.required],
    neighborhood: ['', Validators.maxLength(NEIGHBORHOOD_MAX)],
    skillIds: [[] as number[], Validators.required],
  });

  protected readonly message = fieldMessage;
  protected readonly descriptionMax = DESCRIPTION_MAX;
  protected readonly descriptionMessages = {
    required: 'Conte um pouco sobre você e o seu trabalho.',
    pattern: 'Conte um pouco sobre você e o seu trabalho.',
    maxlength: `A descrição deve ter no máximo ${DESCRIPTION_MAX} caracteres.`,
  };
  protected readonly priceMessages = {
    required: 'Informe o valor da hora.',
    min: 'O valor da hora deve ser maior que zero.',
    max: `O valor da hora deve ser no máximo R$ ${formatMoney(BASE_PRICE_MAX)}.`,
  };
  protected readonly cityMessages = {
    required: 'Informe a cidade onde você atende.',
    pattern: 'Informe a cidade onde você atende.',
    maxlength: `A cidade deve ter no máximo ${CITY_MAX} caracteres.`,
  };
  protected readonly stateMessages = { required: 'Escolha a UF.' };
  protected readonly neighborhoodMessages = {
    maxlength: `O bairro deve ter no máximo ${NEIGHBORHOOD_MAX} caracteres.`,
  };
  protected readonly skillMessages = { required: 'Escolha pelo menos uma especialidade.' };

  /** What is still missing for the profile to show up in the search (story 2). */
  protected readonly missing = computed(() => {
    const p = this.profile();
    if (!p || p.isComplete) return '';
    const items: string[] = [];
    if (!p.city || !p.state) items.push('cidade e UF');
    if (p.basePrice <= 0) items.push('valor da hora');
    if (p.skills.length === 0) items.push('pelo menos uma especialidade');
    return joinWithAnd(items);
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set('');
    this.api.get().subscribe({
      next: (profile) => this.show(profile),
      error: (err: unknown) => this.loadError.set(toApiError(err).message),
    });
  }

  protected submit(): void {
    this.saved.set(false);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.error.set('');

    const value = this.form.getRawValue();
    this.api
      .update({
        description: value.description.trim(),
        basePrice: value.basePrice,
        city: value.city.trim(),
        state: value.state,
        neighborhood: value.neighborhood.trim() || null,
        skillIds: value.skillIds,
      })
      .subscribe({
        next: (profile) => {
          this.show(profile);
          this.saving.set(false);
          this.saved.set(true);
        },
        error: (err: unknown) => {
          const apiError = toApiError(err);
          if (!applyServerErrors(this.form, apiError)) this.error.set(apiError.message);
          this.saving.set(false);
        },
      });
  }

  /** A new profile comes with price 0 and an empty UF: the form shows them empty. */
  private show(profile: Profile): void {
    this.profile.set(profile);
    this.form.reset({
      description: profile.description ?? '',
      basePrice: profile.basePrice > 0 ? profile.basePrice : null,
      city: profile.city,
      state: profile.state || null,
      neighborhood: profile.neighborhood ?? '',
      skillIds: profile.skills.map((s) => s.id),
    });
  }
}

/** ["a", "b", "c"] becomes "a, b e c". */
function joinWithAnd(items: string[]): string {
  return items.length > 1 ? `${items.slice(0, -1).join(', ')} e ${items.at(-1)}` : (items[0] ?? '');
}
